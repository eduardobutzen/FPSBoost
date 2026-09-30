using CommunityToolkit.Mvvm.ComponentModel;
using PhantonBoost.App.Services;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Tweaks;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma otimizacao na lista, com o estado em que foi encontrada na maquina.</summary>
public sealed partial class TweakItemViewModel(TweakStatus status) : ObservableObject
{
    public ITweak Tweak { get; } = status.Tweak;

    public TweakStatus Status { get; private set; } = status;

    [ObservableProperty]
    private bool _isSelected;

    /// <summary>Linha aberta mostrando explicacao e ganho esperado.</summary>
    [ObservableProperty]
    private bool _isExpanded;

    public string Name => Tweak.Name;

    public string Description => Tweak.Description;

    public string ExpectedGain => Tweak.ExpectedGain;

    /// <summary>Aviso de contrapartida, quando existe. Aparece ao abrir a linha.</summary>
    public string? ConsentWarning => Tweak.ConsentWarning;

    public bool HasConsentWarning => !string.IsNullOrWhiteSpace(ConsentWarning);

    public string CategoryLabel => Tweak.Category switch
    {
        TweakCategory.Power => "Energia",
        TweakCategory.System => "Windows",
        TweakCategory.Gpu => "Placa de video",
        TweakCategory.Display => "Monitor",
        TweakCategory.Network => "Rede",
        TweakCategory.Startup => "Inicializacao",
        TweakCategory.Storage => "Armazenamento",
        TweakCategory.Game => "Jogo",
        _ => "Outros"
    };

    /// <summary>
    /// Glifo da categoria, escrito como escape em vez do caractere solto: a fonte de icones
    /// usa area privada do Unicode, que no editor aparece como quadradinho e ninguem
    /// consegue revisar.
    /// </summary>
    public string Glyph => Tweak.Category switch
    {
        TweakCategory.Power => "\uE945",       // raio
        TweakCategory.Gpu => "\uE950",         // processador
        TweakCategory.Display => "\uE7F4",     // monitor
        TweakCategory.Network => "\uE774",     // globo
        TweakCategory.Storage => "\uEDA2",     // disco
        TweakCategory.Startup => "\uE768",      // play
        TweakCategory.Input => "\uE765",        // teclado
        TweakCategory.Privacy => "\uE72E",      // cadeado
        TweakCategory.Interface => "\uE790",    // paleta
        TweakCategory.Game => "\uE7FC",         // controle
        _ => "\uE713"                           // engrenagem
    };

    /// <summary>
    /// Etiquetas de jogo da linha. Trazem o logotipo quando o arquivo esta presente e
    /// caem para o nome em texto quando nao esta. Ajuste geral nao recebe etiqueta: o
    /// cabecalho do grupo ja diz que vale para todos os jogos.
    /// </summary>
    public IReadOnlyList<GameBadge> GameBadges => GameIcons.For(Tweak.Games);

    public string GroupLabel => Tweak.Games switch
    {
        GameTag.Cs2 => "Counter-Strike 2",
        GameTag.Fortnite => "Fortnite",
        GameTag.GtaV => "GTA V",
        GameTag.General => "Geral - vale para todos os jogos",
        _ => "Outras"
    };

    /// <summary>Ordena os grupos: jogos primeiro, ajustes gerais depois.</summary>
    public int GroupOrder => Tweak.Games switch
    {
        GameTag.Cs2 => 0,
        GameTag.Fortnite => 1,
        GameTag.GtaV => 2,
        _ => 3
    };

    public string RiskLabel => Tweak.Risk switch
    {
        RiskLevel.Safe => "SEGURO",
        RiskLevel.Advanced => "AVANCADO",
        _ => "EXPERIMENTAL"
    };

    public bool IsAdvanced => Tweak.Risk != RiskLevel.Safe;

    public bool RequiresReboot => Tweak.RequiresReboot;

    public bool IsAvailable => Status.IsAvailable;

    public string? UnavailableReason => Status.Compat.Reason;

    public bool HasUnavailableReason => !IsAvailable && !string.IsNullOrWhiteSpace(UnavailableReason);

    public bool IsApplied => Status.State == TweakState.Applied;

    /// <summary>Marcavel apenas quando ha algo a fazer: compativel e ainda nao aplicada.</summary>
    public bool CanSelect => IsAvailable && Status.State is not (TweakState.Applied or TweakState.NotSupported);

    /// <summary>
    /// Posicao do interruptor. Otimizacao ja ativa aparece ligada e travada: desligar ali
    /// sugeriria que reverte na hora, e a reversao mora no Historico, onde esta guardado
    /// o estado anterior de cada valor.
    /// </summary>
    public bool IsToggled
    {
        get => IsApplied || IsSelected;
        set
        {
            if (CanSelect)
            {
                IsSelected = value;
            }
        }
    }

    public string StateLabel => !IsAvailable ? "Indisponivel" : Status.State switch
    {
        TweakState.Applied => "Ativa",
        TweakState.NotApplied => IsSelected ? "Sera ativada" : "Inativa",
        TweakState.Partial => IsSelected ? "Sera completada" : "Parcial",
        TweakState.NotSupported => "Indisponivel",
        _ => "?"
    };

    /// <summary>Chave do pincel do tema usada para colorir o estado.</summary>
    public string StateBrushKey => !IsAvailable ? "TextSecondaryBrush" : Status.State switch
    {
        TweakState.Applied => "SuccessBrush",
        TweakState.Partial => "WarningBrush",
        _ => IsSelected ? "AccentBrush" : "TextSecondaryBrush"
    };

    public void Update(TweakStatus status)
    {
        Status = status;

        if (!CanSelect)
        {
            IsSelected = false;
        }

        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(IsAvailable));
        OnPropertyChanged(nameof(UnavailableReason));
        OnPropertyChanged(nameof(HasUnavailableReason));
        OnPropertyChanged(nameof(IsApplied));
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(IsToggled));
        OnPropertyChanged(nameof(StateLabel));
        OnPropertyChanged(nameof(StateBrushKey));
    }

    /// <summary>O estado escrito na linha acompanha o interruptor na hora, sem esperar aplicar.</summary>
    partial void OnIsSelectedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsToggled));
        OnPropertyChanged(nameof(StateLabel));
        OnPropertyChanged(nameof(StateBrushKey));
    }
}
