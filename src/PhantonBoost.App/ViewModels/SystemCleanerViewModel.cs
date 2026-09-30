using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Cleaning;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Tweaks.Cleaning;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma faxina na lista, com o que a varredura encontrou.</summary>
public sealed partial class CleanerItemViewModel(ICleaner cleaner) : ObservableObject
{
    public ICleaner Cleaner { get; } = cleaner;

    public string Name => Cleaner.Name;

    public string Description => Cleaner.Description;

    public string? Warning => Cleaner.Warning;

    public bool HasWarning => Cleaner.Warning is not null;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isScanning = true;

    [ObservableProperty]
    private long _bytes;

    [ObservableProperty]
    private int _files;

    /// <summary>Quanto esta faxina liberou na ultima vez que rodou nesta sessao.</summary>
    [ObservableProperty]
    private string? _lastResult;

    public bool HasLastResult => LastResult is not null;

    /// <summary>Nada a apagar: o item continua visivel, mas nao ha o que selecionar.</summary>
    public bool IsEmpty => !IsScanning && Files == 0;

    public string SizeLabel => IsScanning ? "verificando..." : ByteText.Format(Bytes);

    public string FilesLabel => Files == 1 ? "1 arquivo" : $"{Files} arquivos";

    public void Update(CleanScan scan)
    {
        Bytes = scan.Bytes;
        Files = scan.Files;
        IsScanning = false;

        // Nada para apagar nao pode continuar marcado: a soma da barra de baixo mentiria.
        if (IsEmpty)
        {
            IsSelected = false;
        }
    }

    partial void OnBytesChanged(long value) => OnPropertyChanged(nameof(SizeLabel));

    partial void OnFilesChanged(int value)
    {
        OnPropertyChanged(nameof(FilesLabel));
        OnPropertyChanged(nameof(IsEmpty));
    }

    partial void OnIsScanningChanged(bool value)
    {
        OnPropertyChanged(nameof(SizeLabel));
        OnPropertyChanged(nameof(IsEmpty));
    }

    partial void OnLastResultChanged(string? value) => OnPropertyChanged(nameof(HasLastResult));
}

/// <summary>
/// Sub-aba Limpeza: libera espaco em disco apagando arquivos temporarios.
/// <para>
/// Esta e a unica parte do painel que <b>nao</b> tem volta. Todo o resto grava o estado
/// anterior e pode ser desfeito pela aba Historico; arquivo apagado nao volta de snapshot.
/// Por isso a tela sempre varre antes, mostra quanto e cada item, e pede confirmacao
/// explicita - o usuario decide com o numero na frente, nao no escuro.
/// </para>
/// </summary>
public sealed partial class SystemCleanerViewModel : ObservableObject, INavigablePage
{
    private readonly IReadOnlyList<ICleaner> _faxinas = CleanerCatalog.Build();

    public SystemCleanerViewModel()
    {
        foreach (var faxina in _faxinas)
        {
            var item = new CleanerItemViewModel(faxina);
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(CleanerItemViewModel.IsSelected)
                    or nameof(CleanerItemViewModel.Bytes))
                {
                    AtualizarTotais();
                }
            };

            Items.Add(item);
        }
    }

    public ObservableCollection<CleanerItemViewModel> Items { get; } = [];

    [ObservableProperty]
    private bool _isCleaning;

    [ObservableProperty]
    private string _lastRunLabel = "Nunca";

    [ObservableProperty]
    private string _selectionLabel = "Nada selecionado";

    [ObservableProperty]
    private string? _resultMessage;

    public bool HasResult => ResultMessage is not null;

    public bool CanClean => !IsCleaning && Items.Any(i => i is { IsSelected: true, Files: > 0 });

    public async Task LoadAsync()
    {
        AtualizarUltimaLimpeza();
        await ScanAsync();
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        foreach (var item in Items)
        {
            item.IsScanning = true;
        }

        // Em paralelo: as seis varreduras batem em pastas diferentes e juntas levam pouco
        // mais que a mais lenta delas.
        await Task.WhenAll(Items.Select(async item =>
        {
            try
            {
                item.Update(await item.Cleaner.ScanAsync());
            }
            catch (Exception ex)
            {
                AppLog.Error($"Falha ao varrer {item.Cleaner.Id}.", ex);
                item.Update(CleanScan.Empty);
            }
        }));

        AtualizarTotais();
    }

    [RelayCommand]
    private void ToggleAll()
    {
        // So faz sentido marcar o que tem conteudo; o resto ficaria marcado sem efeito.
        var comConteudo = Items.Where(i => i.Files > 0).ToList();
        var marcarTudo = comConteudo.Any(i => !i.IsSelected);

        foreach (var item in comConteudo)
        {
            item.IsSelected = marcarTudo;
        }
    }

    [RelayCommand(CanExecute = nameof(CanClean))]
    private async Task CleanAsync()
    {
        var escolhidos = Items.Where(i => i is { IsSelected: true, Files: > 0 }).ToList();

        if (escolhidos.Count == 0 || !Confirmar(escolhidos))
        {
            return;
        }

        IsCleaning = true;
        ResultMessage = null;

        try
        {
            long liberados = 0;
            var apagados = 0;
            var pulados = 0;

            // Uma de cada vez, nao em paralelo: apagar milhares de arquivos ao mesmo
            // tempo satura o disco e deixa a maquina inteira travada enquanto roda.
            foreach (var item in escolhidos)
            {
                try
                {
                    var resultado = await item.Cleaner.CleanAsync();

                    liberados += resultado.BytesFreed;
                    apagados += resultado.FilesDeleted;
                    pulados += resultado.Skipped;

                    item.LastResult = resultado.Skipped > 0
                        ? $"{ByteText.Format(resultado.BytesFreed)} liberados, "
                          + $"{resultado.Skipped} em uso"
                        : $"{ByteText.Format(resultado.BytesFreed)} liberados";

                    AppLog.Info($"Limpeza {item.Cleaner.Id}: {resultado.FilesDeleted} arquivo(s), "
                                + $"{resultado.BytesFreed} byte(s), {resultado.Skipped} pulado(s).");
                }
                catch (Exception ex)
                {
                    AppLog.Error($"Falha ao limpar {item.Cleaner.Id}.", ex);
                    item.LastResult = "Falhou";
                }

                item.IsSelected = false;
            }

            var registro = new CleaningRun(DateTimeOffset.Now, liberados, apagados);
            CleaningLog.Save(registro);
            AtualizarUltimaLimpeza();

            ResultMessage = Resumo(liberados, apagados, pulados);
        }
        finally
        {
            IsCleaning = false;
        }

        // Revarre para a lista mostrar o que sobrou, e nao o que havia antes.
        await ScanAsync();
    }

    private static string Resumo(long liberados, int apagados, int pulados)
    {
        var texto = $"{ByteText.Format(liberados)} liberados em {apagados} arquivo(s).";

        return pulados > 0
            ? texto + $" {pulados} estavam em uso e ficaram para a proxima."
            : texto;
    }

    private static bool Confirmar(IReadOnlyList<CleanerItemViewModel> escolhidos)
    {
        var total = escolhidos.Sum(i => i.Bytes);

        var linhas = escolhidos.Select(i =>
            i.HasWarning ? $"- {i.Name} ({ByteText.Format(i.Bytes)})\n  {i.Warning}"
                         : $"- {i.Name} ({ByteText.Format(i.Bytes)})");

        var mensagem = string.Join("\n\n", linhas)
                       + $"\n\nAo todo: {ByteText.Format(total)}."
                       + "\n\nApagar arquivo nao tem volta. Diferente das otimizacoes, isto nao "
                       + "aparece na aba Historico e nao pode ser desfeito.";

        return ConfirmDialog.Show(
            Application.Current.MainWindow,
            escolhidos.Count == 1 ? "Confirmar limpeza" : $"Confirmar limpeza de {escolhidos.Count} itens",
            mensagem,
            confirmText: "Limpar agora");
    }

    private void AtualizarUltimaLimpeza()
    {
        if (CleaningLog.Last() is not { } ultima)
        {
            LastRunLabel = "Nunca";
            return;
        }

        LastRunLabel = $"{ultima.When:dd/MM/yyyy 'as' HH:mm} "
                       + $"({ByteText.Format(ultima.BytesFreed)})";
    }

    private void AtualizarTotais()
    {
        var escolhidos = Items.Where(i => i is { IsSelected: true, Files: > 0 }).ToList();

        SelectionLabel = escolhidos.Count == 0
            ? "Nada selecionado"
            : $"{escolhidos.Count} de {Items.Count(i => i.Files > 0)} - "
              + $"{ByteText.Format(escolhidos.Sum(i => i.Bytes))} a liberar";

        OnPropertyChanged(nameof(CanClean));
        CleanCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsCleaningChanged(bool value)
    {
        OnPropertyChanged(nameof(CanClean));
        CleanCommand.NotifyCanExecuteChanged();
    }

    partial void OnResultMessageChanged(string? value) => OnPropertyChanged(nameof(HasResult));
}
