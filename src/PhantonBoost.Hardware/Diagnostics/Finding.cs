namespace PhantonBoost.Hardware.Diagnostics;

public enum FindingSeverity
{
    /// <summary>Informativo. Nao custa FPS.</summary>
    Info,

    /// <summary>Custa desempenho, mas o jogo roda.</summary>
    Warning,

    /// <summary>Esta custando muito FPS agora. Vai para o topo da lista.</summary>
    Critical
}

/// <summary>
/// Um problema de desempenho encontrado na maquina. Alguns o painel resolve com um clique
/// (<see cref="FixableInApp"/>); outros, como XMP, so o usuario pode resolver na BIOS -
/// e dizer isso com honestidade vale mais do que fingir que o app conserta tudo.
/// </summary>
/// <param name="Id">Identificador estavel. Ex.: "hw.xmp-disabled".</param>
/// <param name="Title">Frase curta para o card. Ex.: "Memoria RAM abaixo da velocidade nominal".</param>
/// <param name="Detail">Explicacao com os numeros reais lidos da maquina.</param>
/// <param name="ActionHint">O que fazer a respeito, em portugues claro.</param>
/// <param name="FixableInApp">Se existe uma otimizacao no painel que resolve isso.</param>
public sealed record Finding(
    string Id,
    FindingSeverity Severity,
    string Title,
    string Detail,
    string ActionHint,
    bool FixableInApp);
