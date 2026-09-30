using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Tweaks;
using PhantonBoost.Games;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma otimizacao de um jogo, na lista do cartao.</summary>
public sealed partial class GameTweakViewModel(TweakStatus status) : ObservableObject
{
    public TweakStatus Status { get; private set; } = status;

    public ITweak Tweak => Status.Tweak;

    /// <summary>O prefixo com o nome do jogo e redundante dentro do cartao dele.</summary>
    public string Name => Tweak.Name.Contains(": ", StringComparison.Ordinal)
        ? Tweak.Name[(Tweak.Name.IndexOf(": ", StringComparison.Ordinal) + 2)..]
        : Tweak.Name;

    public string Description => Tweak.Description;

    public string ExpectedGain => Tweak.ExpectedGain;

    public bool IsApplied => Status.State == TweakState.Applied;

    public bool IsSupported => Status.State != TweakState.NotSupported;

    public string StateLabel => Status.State switch
    {
        TweakState.Applied => "aplicado",
        TweakState.Partial => "parcial",
        TweakState.NotApplied => "disponivel",
        // O motivo real da incompatibilidade vale mais que um rotulo generico: e o que
        // explica por que aquela linha esta apagada.
        TweakState.NotSupported => Status.Compat.Reason ?? "nao disponivel",
        _ => "desconhecido"
    };

    public void Update(TweakStatus novo)
    {
        Status = novo;

        OnPropertyChanged(nameof(IsApplied));
        OnPropertyChanged(nameof(IsSupported));
        OnPropertyChanged(nameof(StateLabel));
    }
}

/// <summary>Um jogo e tudo que o painel sabe fazer por ele.</summary>
public sealed partial class GameCardViewModel(GameTag tag, string name, BitmapImage? logo) : ObservableObject
{
    public GameTag Tag { get; } = tag;

    public string Name { get; } = name;

    public BitmapImage? Logo { get; } = logo;

    public bool HasLogo => Logo is not null;

    public ObservableCollection<GameTweakViewModel> Tweaks { get; } = [];

    /// <summary>Se o jogo esta instalado. Sem ele, nao ha arquivo de configuracao para editar.</summary>
    [ObservableProperty]
    private bool _isInstalled;

    /// <summary>Caminho do que sera editado. Fica a vista: o usuario merece saber onde o painel mexe.</summary>
    [ObservableProperty]
    private string? _configPath;

    /// <summary>Jogo aberto agora. Editar config com o jogo rodando e desfeito ao fechar.</summary>
    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _summary = string.Empty;

    public bool CanApply => IsInstalled && !IsRunning && Tweaks.Any(t => t is { IsSupported: true, IsApplied: false });

    public string StatusLabel => !IsInstalled ? "nao encontrado" : IsRunning ? "aberto agora" : "instalado";

    public void Refresh()
    {
        var aplicados = Tweaks.Count(t => t.IsApplied);
        var possiveis = Tweaks.Count(t => t.IsSupported);

        Summary = !IsInstalled
            ? "Instale o jogo para o painel poder ajusta-lo."
            : IsRunning
                ? "Feche o jogo antes de aplicar: ele reescreve a configuracao ao sair."
                : possiveis == 0
                    ? "Nada a fazer por este jogo nesta maquina."
                    : $"{aplicados} de {possiveis} otimizacoes aplicadas.";

        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(StatusLabel));
    }

    partial void OnIsInstalledChanged(bool value) => Refresh();

    partial void OnIsRunningChanged(bool value) => Refresh();
}

/// <summary>
/// Aba Jogos: o mesmo catalogo da aba de Otimizacoes, mas organizado pelo que interessa a
/// quem vai jogar - um cartao por jogo, com o que o painel sabe fazer por ele.
/// <para>
/// A aba de Otimizacoes lista tudo em sequencia, o que serve para quem quer revisar item
/// a item. Aqui a pergunta e outra: "o que da para melhorar no CS2?". Sao as mesmas
/// otimizacoes e o mesmo motor - nada e aplicado por um caminho paralelo, senao o
/// historico e a reversao nao cobririam o que foi feito daqui.
/// </para>
/// </summary>
public sealed partial class GamesViewModel(AppServices services) : ObservableObject, INavigablePage
{
    private readonly AppServices _services = services;

    public ObservableCollection<GameCardViewModel> Games { get; } = [];

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isApplying;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private string? _resultMessage;

    public bool HasResult => ResultMessage is not null;

    public async Task LoadAsync()
    {
        IsLoading = true;

        try
        {
            var (_, engine) = await _services.EnsureReadyAsync();
            var estados = await engine.DetectAllAsync();

            if (Games.Count == 0)
            {
                Montar();
            }

            var presenca = await Task.Run(Detectar);

            foreach (var cartao in Games)
            {
                Atualizar(cartao, estados, presenca);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao carregar a aba de jogos.", ex);
            ResultMessage = $"Nao foi possivel ler o estado dos jogos: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    /// <summary>
    /// Aplica tudo que falta para um jogo, numa unica sessao - assim o Historico reverte
    /// o jogo inteiro de uma vez, em vez de item por item.
    /// </summary>
    [RelayCommand]
    private async Task ApplyAsync(GameCardViewModel? cartao)
    {
        if (cartao is null || IsApplying || !cartao.CanApply)
        {
            return;
        }

        var pendentes = cartao.Tweaks
            .Where(t => t is { IsSupported: true, IsApplied: false })
            .Select(t => t.Tweak)
            .ToList();

        if (pendentes.Count == 0 || !Confirmar(cartao, pendentes))
        {
            return;
        }

        IsApplying = true;
        BusyMessage = $"Ajustando {cartao.Name}...";
        ResultMessage = null;

        try
        {
            var (_, engine) = await _services.EnsureReadyAsync();

            // Sem ponto de restauracao: nenhuma destas mexe no sistema, so em arquivo de
            // configuracao do proprio jogo, do qual o painel ja guarda copia antes de
            // escrever.
            var relatorio = await engine.ApplyAsync(pendentes, $"Jogos - {cartao.Name}", createRestorePoint: false);

            var alterados = relatorio.Session.ChangedValueCount;

            ResultMessage = alterados == 0
                ? $"Nada mudou em {cartao.Name}: o jogo ja estava como o painel deixaria."
                : $"{cartao.Name} ajustado. Da para desfazer tudo na aba Historico.";
        }
        catch (Exception ex)
        {
            AppLog.Error($"Falha ao ajustar {cartao.Name}.", ex);
            ResultMessage = $"Nao foi possivel ajustar {cartao.Name}: {ex.Message}";
        }
        finally
        {
            IsApplying = false;
        }

        await LoadAsync();
    }

    private static bool Confirmar(GameCardViewModel cartao, IReadOnlyList<ITweak> pendentes)
    {
        var linhas = pendentes.Select(t => $"- {t.Name}\n  {t.ExpectedGain}");

        var mensagem = string.Join("\n\n", linhas)
                       + "\n\nO painel guarda uma copia do arquivo de configuracao antes de "
                       + "escrever, e tudo isto pode ser desfeito na aba Historico.";

        return ConfirmDialog.Show(
            Application.Current.MainWindow,
            $"Ajustar {cartao.Name}",
            mensagem,
            confirmText: "Ajustar");
    }

    private void Montar()
    {
        foreach (var (tag, nome) in new[]
                 {
                     (GameTag.Cs2, "Counter-Strike 2"),
                     (GameTag.Fortnite, "Fortnite"),
                     (GameTag.GtaV, "GTA V Enhanced")
                 })
        {
            Games.Add(new GameCardViewModel(tag, nome, GameIcons.For(tag).FirstOrDefault()?.Icon));
        }
    }

    private static void Atualizar(
        GameCardViewModel cartao,
        IReadOnlyList<TweakStatus> estados,
        IReadOnlyDictionary<GameTag, (bool Instalado, string? Caminho, bool Aberto)> presenca)
    {
        // Comparacao exata, nao por bit: uma otimizacao marcada como General vale para os
        // tres jogos e apareceria repetida nos tres cartoes, poluindo todos eles. Essas
        // moram na aba de Otimizacoes.
        var doJogo = estados.Where(e => e.Tweak.Games == cartao.Tag).ToList();

        if (cartao.Tweaks.Count == 0)
        {
            foreach (var estado in doJogo)
            {
                cartao.Tweaks.Add(new GameTweakViewModel(estado));
            }
        }
        else
        {
            foreach (var estado in doJogo)
            {
                cartao.Tweaks.FirstOrDefault(t => t.Tweak.Id == estado.Tweak.Id)?.Update(estado);
            }
        }

        if (presenca.TryGetValue(cartao.Tag, out var dados))
        {
            cartao.ConfigPath = dados.Caminho;
            cartao.IsInstalled = dados.Instalado;
            cartao.IsRunning = dados.Aberto;
        }

        cartao.Refresh();
    }

    /// <summary>
    /// Onde cada jogo mora e se esta aberto. Vai para fora da thread da interface porque
    /// mexe em disco e varre a lista de processos.
    /// </summary>
    private static Dictionary<GameTag, (bool Instalado, string? Caminho, bool Aberto)> Detectar()
    {
        var cs2Config = GameLocator.Cs2ConfigFolder();
        var fortnite = GameLocator.FortniteSettingsPath();
        var gtaV = GameLocator.GtaVSettingsPaths().FirstOrDefault();

        return new Dictionary<GameTag, (bool, string?, bool)>
        {
            [GameTag.Cs2] = (
                GameLocator.Cs2InstallPath() is not null,
                cs2Config,
                Rodando("cs2")),

            [GameTag.Fortnite] = (
                GameLocator.IsFortnitePresent(),
                File.Exists(fortnite) ? fortnite : null,
                Rodando("FortniteClient-Win64-Shipping", "FortniteLauncher")),

            [GameTag.GtaV] = (
                GameLocator.IsGtaVPresent(),
                gtaV,
                Rodando("GTA5", "GTA5_Enhanced", "PlayGTAV"))
        };
    }

    private static bool Rodando(params string[] processos)
    {
        try
        {
            return Core.Actions.GameConfigFile.IsProcessRunning(processos);
        }
        catch (Exception)
        {
            // Nao conseguir olhar a lista de processos nao pode impedir a tela de abrir;
            // no pior caso o proprio tweak recusa na hora de aplicar.
            return false;
        }
    }

    partial void OnResultMessageChanged(string? value) => OnPropertyChanged(nameof(HasResult));
}
