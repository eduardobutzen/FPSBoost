namespace PhantonBoost.Core.Tweaks;

/// <summary>
/// O que a otimizacao mexe. Serve para o usuario filtrar por assunto, entao as divisoes
/// existem para dar listas de tamanho util: uma categoria com quarenta itens nao filtra
/// nada. Por isso Privacidade, Entrada e Interface sairam de dentro de <see cref="System"/>
/// quando o catalogo cresceu.
/// </summary>
public enum TweakCategory
{
    /// <summary>Plano de energia, suspensao de dispositivos, hibernacao.</summary>
    Power,

    /// <summary>Nucleo do Windows: agendamento, prioridade, resposta do sistema.</summary>
    System,

    /// <summary>Driver e comportamento da placa de video.</summary>
    Gpu,

    /// <summary>Taxa de atualizacao e modo de exibicao.</summary>
    Display,

    /// <summary>Pilha de rede e latencia.</summary>
    Network,

    /// <summary>O que sobe junto com o Windows.</summary>
    Startup,

    /// <summary>Sistema de arquivos e disco.</summary>
    Storage,

    /// <summary>Mouse e teclado.</summary>
    Input,

    /// <summary>Coleta de dados, sugestoes e conteudo promovido.</summary>
    Privacy,

    /// <summary>Animacoes, notificacoes e enfeites que custam GPU.</summary>
    Interface,

    /// <summary>Arquivos de configuracao dos proprios jogos.</summary>
    Game
}
