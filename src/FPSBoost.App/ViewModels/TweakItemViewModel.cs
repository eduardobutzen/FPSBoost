using CommunityToolkit.Mvvm.ComponentModel;
using FPSBoost.Core.Engine;
using FPSBoost.Core.Tweaks;

namespace FPSBoost.App.ViewModels;

/// <summary>Uma otimizacao na lista, com o estado em que foi encontrada na maquina.</summary>
public sealed partial class TweakItemViewModel(TweakStatus status) : ObservableObject
{
    public ITweak Tweak { get; } = status.Tweak;

    public TweakStatus Status { get; private set; } = status;

    [ObservableProperty]
    private bool _isSelected;

    public string Name => Tweak.Name;

    public string Description => Tweak.Description;

    public string ExpectedGain => Tweak.ExpectedGain;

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

    public bool IsApplied => Status.State == TweakState.Applied;

    /// <summary>Marcavel apenas quando ha algo a fazer: compativel e ainda nao aplicada.</summary>
    public bool CanSelect => IsAvailable && Status.State is not (TweakState.Applied or TweakState.NotSupported);

    public string StateLabel => !IsAvailable ? "INDISPONIVEL" : Status.State switch
    {
        TweakState.Applied => "ATIVA",
        TweakState.NotApplied => "INATIVA",
        TweakState.Partial => "PARCIAL",
        TweakState.NotSupported => "INDISPONIVEL",
        _ => "?"
    };

    /// <summary>Chave do pincel do tema usada para colorir o selo de estado.</summary>
    public string StateBrushKey => !IsAvailable ? "TextSecondaryBrush" : Status.State switch
    {
        TweakState.Applied => "AccentBrush",
        TweakState.Partial => "WarningBrush",
        _ => "TextSecondaryBrush"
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
        OnPropertyChanged(nameof(IsApplied));
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(StateLabel));
        OnPropertyChanged(nameof(StateBrushKey));
    }
}
