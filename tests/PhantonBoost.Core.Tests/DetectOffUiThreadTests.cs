using System.Diagnostics;
using PhantonBoost.Core.Engine;
using PhantonBoost.Core.Tweaks;
using Xunit;

namespace PhantonBoost.Core.Tests;

/// <summary>
/// A aba de Otimizacoes chamava DetectAllAsync e congelava por um segundo e meio antes de
/// abrir. A causa: quase toda otimizacao devolve Task.FromResult, entao o trabalho ja
/// aconteceu quando a Task nasce e nao existe ponto de espera real - a leitura inteira
/// corria na thread de quem chamou, que e a da interface.
/// <para>
/// O teste guarda essa promessa: a chamada tem de devolver de imediato e o trabalho tem de
/// acontecer em outra thread. Um catalogo com otimizacoes lentas de proposito reproduz a
/// condicao sem depender do hardware da maquina.
/// </para>
/// </summary>
public sealed class DetectOffUiThreadTests
{
    [Fact]
    public async Task DetectAllAsync_devolve_na_hora_mesmo_com_otimizacoes_lentas()
    {
        var engine = Motor(out _);

        var relogio = Stopwatch.StartNew();
        var tarefa = engine.DetectAllAsync();
        var prendeu = relogio.ElapsedMilliseconds;

        await tarefa;

        Assert.True(prendeu < 100,
            $"A chamada segurou quem chamou por {prendeu} ms; deveria devolver de imediato.");
        Assert.True(relogio.ElapsedMilliseconds >= 200,
            "O catalogo falso precisa mesmo demorar, senao o teste nao prova nada.");
    }

    [Fact]
    public async Task DetectAllAsync_nao_trabalha_na_thread_de_quem_chamou()
    {
        var engine = Motor(out var lentas);

        var minhaThread = Environment.CurrentManagedThreadId;
        await engine.DetectAllAsync();

        Assert.All(lentas, t => Assert.NotEqual(minhaThread, t.ThreadQueLeu));
    }

    private static TweakEngine Motor(out List<TweakLenta> lentas)
    {
        lentas = [new TweakLenta("lenta.um"), new TweakLenta("lenta.dois")];

        return new TweakEngine(
            lentas.Cast<ITweak>().ToList(),
            new SnapshotStore(Path.Combine(Path.GetTempPath(), "fpsboost-tests", Guid.NewGuid().ToString("N"))));
    }

    /// <summary>
    /// Imita o formato das otimizacoes reais: gasta tempo antes de devolver e usa
    /// Task.FromResult, sem nenhum await de verdade.
    /// </summary>
    private sealed class TweakLenta(string id) : ITweak
    {
        public int ThreadQueLeu { get; private set; }

        public string Id { get; } = id;
        public string Name => "Otimizacao lenta";
        public string Description => "Existe so para o teste de responsividade.";
        public TweakCategory Category => TweakCategory.System;
        public RiskLevel Risk => RiskLevel.Safe;
        public string ExpectedGain => "Nenhum; e um teste.";
        public bool RequiresReboot => false;

        public Task<CompatResult> IsCompatibleAsync(CancellationToken ct = default)
        {
            Thread.Sleep(100);
            return Task.FromResult(CompatResult.Ok);
        }

        public Task<TweakState> DetectAsync(CancellationToken ct = default)
        {
            Thread.Sleep(100);
            ThreadQueLeu = Environment.CurrentManagedThreadId;
            return Task.FromResult(TweakState.NotApplied);
        }

        public Task<TweakSnapshot> ApplyAsync(CancellationToken ct = default) =>
            throw new NotSupportedException("O teste so le.");

        public Task RevertAsync(TweakSnapshot snapshot, CancellationToken ct = default) =>
            throw new NotSupportedException("O teste so le.");
    }
}
