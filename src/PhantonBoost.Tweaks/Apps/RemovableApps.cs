namespace PhantonBoost.Tweaks.Apps;

/// <param name="Package">Nome do pacote como o Windows o conhece.</param>
/// <param name="Recommended">
/// Falso quando o app tem uso real para quem joga. Continua na lista, porque a escolha e
/// do usuario, mas nao entra no "selecionar recomendados".
/// </param>
public sealed record RemovableApp(
    string Package,
    string Name,
    string Description,
    string? Warning,
    bool Recommended);

/// <summary>
/// Os aplicativos da Store que o painel se dispoe a remover.
/// <para>
/// Isto e uma <b>lista de permissao</b>, e essa escolha e o que impede um acidente. A
/// pergunta "e removivel?" feita ao Windows devolve, entre outras coisas, a propria
/// Microsoft Store, o Edge e os codecs de video - e tambem tudo que o usuario instalou
/// por conta propria. Uma lista de bloqueio teria de prever cada um desses casos; a de
/// permissao erra para o lado seguro, porque o que nao esta escrito aqui nunca aparece
/// na tela.
/// </para>
/// </summary>
public static class RemovableApps
{
    public static IReadOnlyList<RemovableApp> All { get; } =
    [
        // ---------- Recomendados: nada disso serve para jogar ----------
        new("Microsoft.BingNews", "Noticias", "Aplicativo de noticias da Microsoft.", null, true),
        new("Microsoft.BingWeather", "Clima", "Previsao do tempo da Microsoft.", null, true),
        new("Microsoft.BingSearch", "Pesquisa da web no Iniciar",
            "Traz resultados da internet para a busca do menu Iniciar.",
            "A busca do Iniciar passa a procurar so no seu PC.", true),
        new("Microsoft.MicrosoftSolitaireCollection", "Paciencia",
            "Colecao de jogos de cartas que vem com o Windows.", null, true),
        new("Microsoft.GetHelp", "Obter Ajuda", "Canal de suporte da Microsoft.", null, true),
        new("Microsoft.WindowsFeedbackHub", "Hub de Comentarios",
            "Envio de sugestoes e reclamacoes para a Microsoft.", null, true),
        new("Microsoft.Todos", "Microsoft To Do", "Lista de tarefas.", null, true),
        new("Microsoft.PowerAutomateDesktop", "Power Automate",
            "Ferramenta de automacao voltada para uso corporativo.", null, true),
        new("Microsoft.Windows.DevHome", "Dev Home", "Painel para programadores.", null, true),
        new("Microsoft.StartExperiencesApp", "Recomendacoes do Iniciar",
            "Sugestoes de conteudo exibidas no menu Iniciar.", null, true),
        new("Microsoft.WidgetsPlatformRuntime", "Widgets",
            "Painel de widgets da barra de tarefas.", null, true),
        new("MicrosoftWindows.Client.WebExperience", "Feed de noticias dos Widgets",
            "O conteudo que abastece o painel de widgets.", null, true),
        new("Microsoft.Copilot", "Copilot", "Assistente de IA da Microsoft.", null, true),
        new("Clipchamp.Clipchamp", "Clipchamp", "Editor de video da Microsoft.", null, true),
        new("Microsoft.OutlookForWindows", "Novo Outlook", "Cliente de e-mail da Microsoft.", null, true),
        new("Microsoft.WindowsAlarms", "Alarmes e Relogio", "Alarmes, cronometro e fuso horario.", null, true),
        new("Microsoft.WindowsSoundRecorder", "Gravador de Som", "Gravador de audio simples.", null, true),
        new("Microsoft.MicrosoftStickyNotes", "Notas Autoadesivas", "Post-its na area de trabalho.", null, true),
        new("Microsoft.ZuneMusic", "Windows Media Player", "Reprodutor de musica da Microsoft.", null, true),
        new("Microsoft.YourPhone", "Vincular ao Celular", "Espelha notificacoes e fotos do celular.", null, true),
        new("MicrosoftWindows.CrossDevice", "Continuar no PC",
            "Integracao entre o PC e outros aparelhos.", null, true),
        new("MicrosoftCorporationII.QuickAssist", "Assistencia Rapida",
            "Acesso remoto para suporte.", null, true),
        new("MicrosoftCorporationII.MicrosoftFamily", "Seguranca da Familia",
            "Controle parental da Microsoft.", null, true),
        new("AdobeNotificationClient", "Notificacoes da Adobe",
            "Avisos da Creative Cloud.", null, true),

        // ---------- Tem uso para quem joga: so com aviso ----------
        new("Microsoft.XboxGamingOverlay", "Game Bar",
            "A sobreposicao que abre com Win+G para gravar e ver desempenho.",
            "Libera um pouco de CPU em jogo, mas Win+G para de funcionar e alguns titulos "
            + "perdem a gravacao de clipes.", false),
        new("Microsoft.GamingApp", "Xbox",
            "Aplicativo do Xbox, usado pelo Game Pass no PC.",
            "Se voce joga algo pelo Game Pass, o jogo deixa de abrir por aqui.", false),
        new("Microsoft.XboxIdentityProvider", "Login do Xbox",
            "Componente que faz o login da conta Microsoft dentro dos jogos.",
            "Varios jogos usam isto para entrar na conta, inclusive fora do Game Pass. "
            + "Remover costuma quebrar o login deles.", false),
        new("Microsoft.Xbox.TCUI", "Interface do Xbox nos jogos",
            "Telas de convite e perfil que alguns jogos abrem por cima.",
            "Jogos que dependem disso podem travar ao abrir essas telas.", false),
        new("Microsoft.XboxSpeechToTextOverlay", "Legendas do Xbox",
            "Transcricao de voz no chat do Xbox.", null, false),
        new("Microsoft.WindowsCamera", "Camera", "Aplicativo de camera do Windows.", null, false),
        new("Microsoft.OneDriveSync", "OneDrive (pacote da Store)",
            "Sincronizacao de arquivos na nuvem.",
            "Seus arquivos ja sincronizados continuam no PC, mas param de subir.", false)
    ];
}
