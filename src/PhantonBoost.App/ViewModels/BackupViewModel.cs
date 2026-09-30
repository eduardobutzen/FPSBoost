using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.ViewModels;

/// <summary>Um ponto de restauracao na lista.</summary>
public sealed partial class RestorePointItemViewModel(RestorePointInfo point) : ObservableObject
{
    public RestorePointInfo Point { get; } = point;

    public string Name => Point.Description;

    public string Kind => Point.Kind;

    /// <summary>Pontos criados pelo painel recebem destaque; os do Windows ficam neutros.</summary>
    public bool FromPanel => Point.FromPanel;

    public string CreatedLabel =>
        Point.CreatedAt == DateTime.MinValue
            ? "data desconhecida"
            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(
                Point.CreatedAt.ToString("ddd, d 'de' MMM 'de' yyyy, HH:mm", CultureInfo.CurrentCulture));

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// Aba Backup: os pontos de restauracao do Windows, listados, criados, apagados e usados
/// de dentro do painel.
/// <para>
/// Nao e um backup proprio do PhantonBoost, e nem deveria ser. O Windows ja tem um
/// mecanismo que cobre registro, drivers e arquivos de sistema de uma vez so, e refazer
/// isso por conta significaria manter uma copia paralela do estado da maquina - mais
/// coisa para dar errado, menos confiavel que o original.
/// </para>
/// <para>
/// Restaurar um ponto <b>reinicia a maquina</b> e desfaz mudancas de sistema feitas
/// depois dele, inclusive as de outros programas. E a acao mais consequente do painel
/// inteiro, e por isso e a unica que pede confirmacao duas vezes.
/// </para>
/// </summary>
public sealed partial class BackupViewModel : ObservableObject, INavigablePage
{
    private readonly List<RestorePointItemViewModel> _todos = [];

    public ObservableCollection<RestorePointItemViewModel> Items { get; } = [];

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string? _notice;

    public bool HasNotice => Notice is not null;

    public bool CanDelete => !IsBusy && _todos.Any(i => i.IsSelected);

    public bool AllSelected => _todos.Count > 0 && _todos.All(i => i.IsSelected);

    public Task LoadAsync() => RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        BusyMessage = "Lendo os pontos de restauracao...";

        try
        {
            // Sai da thread da interface: a consulta WMI passa pelo servico de copias de
            // sombra e nao tem tempo garantido.
            var pontos = await Task.Run(SystemRestorePoint.List);

            _todos.Clear();

            foreach (var ponto in pontos)
            {
                var item = new RestorePointItemViewModel(ponto);
                item.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(RestorePointItemViewModel.IsSelected))
                    {
                        AtualizarResumo();
                    }
                };

                _todos.Add(item);
            }

            Filtrar();

            Notice = _todos.Count == 0
                ? "Nenhum ponto de restauracao existe nesta maquina. Crie um antes de mexer em "
                  + "configuracoes pesadas - e a rede de seguranca que cobre o que o painel nao alcanca."
                : null;
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao listar os pontos de restauracao.", ex);
            Notice = $"Nao foi possivel ler os pontos de restauracao: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateAsync()
    {
        IsBusy = true;

        // O Windows costuma levar dezenas de segundos aqui, e sem aviso a tela parece travada.
        BusyMessage = "Criando o ponto de restauracao. O Windows leva algum tempo nisto...";

        try
        {
            var nome = $"PhantonBoost - {DateTime.Now:dd/MM/yyyy HH:mm}";
            var resultado = await Task.Run(() => SystemRestorePoint.Create(nome));

            Notice = resultado.Created ? null : resultado.Note;
        }
        finally
        {
            IsBusy = false;
        }

        await RefreshAsync();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        var escolhidos = _todos.Where(i => i.IsSelected).ToList();

        if (escolhidos.Count == 0)
        {
            return;
        }

        var mensagem = string.Join("\n", escolhidos.Select(i => $"- {i.Name} ({i.CreatedLabel})"))
                       + "\n\nApagar um ponto nao mexe no sistema, so joga fora a possibilidade de "
                       + "voltar para aquele momento.";

        if (!ConfirmDialog.Show(
                Application.Current.MainWindow,
                escolhidos.Count == 1 ? "Apagar ponto de restauracao" : $"Apagar {escolhidos.Count} pontos",
                mensagem,
                confirmText: "Apagar"))
        {
            return;
        }

        IsBusy = true;
        BusyMessage = "Apagando...";

        try
        {
            var falharam = 0;

            foreach (var item in escolhidos)
            {
                if (!await Task.Run(() => SystemRestorePoint.Delete(item.Point.Sequence)))
                {
                    falharam++;
                }
            }

            Notice = falharam == 0 ? null : $"{falharam} ponto(s) nao puderam ser apagados. Veja o log.";
        }
        finally
        {
            IsBusy = false;
        }

        await RefreshAsync();
    }

    [RelayCommand]
    private void ToggleAll()
    {
        var marcar = !AllSelected;

        foreach (var item in _todos)
        {
            item.IsSelected = marcar;
        }
    }

    /// <summary>
    /// Volta o sistema para um ponto. Pede confirmacao duas vezes de proposito: a
    /// primeira explica o que sera desfeito, a segunda confirma o reinicio - e entre uma
    /// e outra o Windows ja deixou a operacao agendada.
    /// </summary>
    [RelayCommand]
    private void Use(RestorePointItemViewModel? item)
    {
        if (item is null || IsBusy)
        {
            return;
        }

        var aviso = $"O Windows vai voltar as configuracoes de sistema para como estavam em "
                    + $"{item.CreatedLabel}.\n\n"
                    + "Isto desfaz alteracoes de sistema feitas depois daquele momento, inclusive as "
                    + "de outros programas e instalacoes de driver. Seus arquivos pessoais nao sao "
                    + "tocados.\n\n"
                    + "O computador precisa reiniciar para concluir.";

        if (!ConfirmDialog.Show(Application.Current.MainWindow, $"Restaurar: {item.Name}", aviso,
                confirmText: "Restaurar"))
        {
            return;
        }

        var resultado = SystemRestorePoint.Restore(item.Point.Sequence);

        if (!resultado.Created)
        {
            Notice = resultado.Note;
            return;
        }

        // A partir daqui a restauracao ja esta agendada; recusar o reinicio apenas adia.
        var reiniciar = ConfirmDialog.Show(
            Application.Current.MainWindow,
            "Reiniciar agora?",
            "A restauracao esta agendada e so acontece durante o reinicio.\n\n"
            + "Se preferir reiniciar depois, feche seus programas primeiro: a restauracao vai "
            + "acontecer no proximo boot de qualquer forma.",
            confirmText: "Reiniciar agora");

        if (reiniciar)
        {
            Reiniciar();
        }
        else
        {
            Notice = "A restauracao esta agendada e sera concluida no proximo reinicio do Windows.";
        }
    }

    private static void Reiniciar()
    {
        try
        {
            // Quinze segundos para o usuario salvar o que estiver aberto; o shutdown do
            // Windows ja avisa na tela e aceita "shutdown /a" para abortar.
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 15 /c \"PhantonBoost: restaurando o sistema\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
        catch (Exception ex)
        {
            AppLog.Error("Nao foi possivel pedir o reinicio.", ex);
        }
    }

    private void Filtrar()
    {
        var busca = SearchText.Trim();

        var visiveis = busca.Length == 0
            ? _todos
            : [.. _todos.Where(i => i.Name.Contains(busca, StringComparison.CurrentCultureIgnoreCase)
                                    || i.Kind.Contains(busca, StringComparison.CurrentCultureIgnoreCase))];

        Items.Clear();

        foreach (var item in visiveis)
        {
            Items.Add(item);
        }

        AtualizarResumo();
    }

    private void AtualizarResumo()
    {
        var marcados = _todos.Count(i => i.IsSelected);

        Summary = _todos.Count == 0
            ? "Nenhum ponto de restauracao."
            : marcados == 0
                ? $"{_todos.Count} ponto(s) de restauracao."
                : $"{marcados} de {_todos.Count} selecionado(s).";

        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(AllSelected));
        DeleteCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value) => Filtrar();

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanDelete));
        DeleteCommand.NotifyCanExecuteChanged();
    }

    partial void OnNoticeChanged(string? value) => OnPropertyChanged(nameof(HasNotice));
}
