using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.Bench;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma medicao na lista de historico.</summary>
public sealed class BenchmarkRunViewModel(BenchmarkRun run)
{
    public BenchmarkRun Run { get; } = run;

    public string PhaseLabel => Run.Phase == BenchmarkPhase.Before ? "ANTES" : "DEPOIS";

    public string When => Run.CapturedAt.ToString("dd/MM/yyyy 'as' HH:mm");

    public string Target => Run.ProcessName;

    public string Summary =>
        $"{Run.Metrics.AverageFps:0.0} FPS medio  -  {Run.Metrics.OnePercentLowFps:0.0} de 1% low  -  "
        + $"{Run.Metrics.FrameCount} quadros em {Run.Metrics.DurationSeconds:0} s";
}

/// <summary>
/// Tela de medicao. E o que sustenta o preco do produto: em vez de pedir confianca, o
/// painel mostra o numero de antes, o numero de depois e a diferenca - inclusive quando
/// a diferenca for ruim.
/// </summary>
public sealed partial class BenchmarkViewModel(BenchmarkService service) : ObservableObject, INavigablePage
{
    private static readonly TimeSpan CaptureDuration = TimeSpan.FromSeconds(60);

    public ObservableCollection<BenchmarkRunViewModel> Runs { get; } = [];

    [ObservableProperty]
    private bool _isCapturing;

    [ObservableProperty]
    private string _countdown = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _hasComparison;

    [ObservableProperty]
    private string _comparisonTitle = string.Empty;

    [ObservableProperty]
    private string _beforeLine = string.Empty;

    [ObservableProperty]
    private string _afterLine = string.Empty;

    [ObservableProperty]
    private string _gainLine = string.Empty;

    /// <summary>Verde quando melhorou, vermelho quando piorou. O painel nao maquia resultado.</summary>
    [ObservableProperty]
    private string _gainBrushKey = "AccentBrush";

    public bool CanCapture => !IsCapturing;

    [RelayCommand]
    public Task LoadAsync()
    {
        Runs.Clear();

        foreach (var run in service.LoadAll())
        {
            Runs.Add(new BenchmarkRunViewModel(run));
        }

        UpdateComparison();

        if (!BenchmarkService.IsSupported)
        {
            StatusMessage = "A medicao precisa que o painel esteja em modo administrador.";
        }
        else if (Runs.Count == 0)
        {
            StatusMessage = "Abra o jogo, entre numa partida e clique em Medir agora. "
                            + "Meca antes de otimizar para ter com o que comparar depois.";
        }
        else
        {
            StatusMessage = $"{Runs.Count} medicao(oes) guardada(s).";
        }

        return Task.CompletedTask;
    }

    [RelayCommand(CanExecute = nameof(CanCapture))]
    private Task CaptureBeforeAsync() => CaptureAsync(BenchmarkPhase.Before);

    [RelayCommand(CanExecute = nameof(CanCapture))]
    private Task CaptureAfterAsync() => CaptureAsync(BenchmarkPhase.After);

    private async Task CaptureAsync(BenchmarkPhase phase)
    {
        IsCapturing = true;
        CaptureBeforeCommand.NotifyCanExecuteChanged();
        CaptureAfterCommand.NotifyCanExecuteChanged();

        try
        {
            // A captura dura mais que a medicao: os primeiros segundos sao o alt-tab de
            // volta ao jogo e vao para o lixo. Dizer "aquecendo" em vez de ja contar os
            // sessenta evita a impressao de que o cronometro travou.
            var progress = new Progress<TimeSpan>(left =>
            {
                var restante = Math.Max(0, (int)left.TotalSeconds);

                Countdown = restante > CaptureDuration.TotalSeconds
                    ? "aquecendo..."
                    : $"{restante} s";
            });

            var run = await service.RunAsync(phase, CaptureDuration, progress);

            await LoadAsync();

            StatusMessage = run is null
                ? "Nenhum quadro foi capturado. Deixe o jogo em primeiro plano e numa partida "
                  + "durante a medicao - menu parado quase nao apresenta quadros."
                : $"Medicao concluida em {run.ProcessName}: {run.Metrics.AverageFps:0.0} FPS medio, "
                  + $"{run.Metrics.OnePercentLowFps:0.0} de 1% low.";
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha na medicao.", ex);
            StatusMessage = $"A medicao falhou: {ex.Message}";
        }
        finally
        {
            IsCapturing = false;
            Countdown = string.Empty;
            CaptureBeforeCommand.NotifyCanExecuteChanged();
            CaptureAfterCommand.NotifyCanExecuteChanged();
        }
    }

    private void UpdateComparison()
    {
        if (service.LatestComparison() is not { } comparison)
        {
            HasComparison = false;
            return;
        }

        HasComparison = true;
        ComparisonTitle = $"Antes e depois em {comparison.After.ProcessName}";

        BeforeLine = $"{comparison.Before.Metrics.AverageFps:0.0} FPS medio  -  "
                     + $"{comparison.Before.Metrics.OnePercentLowFps:0.0} de 1% low";

        AfterLine = $"{comparison.After.Metrics.AverageFps:0.0} FPS medio  -  "
                    + $"{comparison.After.Metrics.OnePercentLowFps:0.0} de 1% low";

        var average = comparison.AverageFpsGainPercent;
        var low = comparison.OnePercentLowGainPercent;

        GainLine = $"{Signed(average)} de FPS medio e {Signed(low)} no 1% low";
        GainBrushKey = average >= 0 ? "AccentBrush" : "CriticalBrush";
    }

    private static string Signed(double percent) => $"{(percent >= 0 ? "+" : string.Empty)}{percent:0.0}%";
}
