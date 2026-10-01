/**
 * O que a landing diz.
 *
 * Fica fora das telas por um motivo pratico: preco, quantidade de otimizacoes e texto
 * de plano mudam sozinhos, e procurar isso no meio de JSX e onde se erra. Aqui esta
 * tudo num lugar so, e `produto.test.ts` confere contra o codigo do app o unico numero
 * que a pagina afirma.
 */

/**
 * Quantas otimizacoes o painel traz.
 *
 * Numero de marketing que e verdade: sai da contagem do `TweakCatalog.cs`, e o teste
 * quebra quando alguem adiciona uma otimizacao e esquece desta linha. E o contrario do
 * "1000+ otimizacoes" que o mercado usa - numero redondo que ninguem consegue conferir.
 */
export const TOTAL_OTIMIZACOES = 54;

export const JOGOS = ["Counter-Strike 2", "Fortnite", "GTA V Enhanced"] as const;

export type Icone =
  | "raio"
  | "alvo"
  | "faisca"
  | "controle"
  | "lixeira"
  | "escudo"
  | "relogio"
  | "rede"
  | "olho"
  | "disco"
  | "engrenagem"
  | "tela"
  | "mouse"
  | "grafico"
  | "voltar"
  | "camadas"
  | "cpu"
  | "alerta";

export interface Recurso {
  icone: Icone;
  nome: string;
  texto: string;
}

/** O grid grande. A ordem e a de valor percebido, nao a de implementacao. */
export const RECURSOS: Recurso[] = [
  {
    icone: "grafico",
    nome: "Medicao antes e depois",
    texto: "FPS medio, 1% low e frametime capturados pelo PresentMon, sem tocar no jogo.",
  },
  {
    icone: "alvo",
    nome: "Perfil de driver por jogo",
    texto: "Um perfil NVIDIA so para o cs2.exe, sem mudar o resto da sua maquina.",
  },
  {
    icone: "raio",
    nome: "Plano de energia",
    texto: "Tira o processador do modo economico que derruba o clock no meio da partida.",
  },
  {
    icone: "tela",
    nome: "Taxa de atualizacao",
    texto: "Acha monitor de 144 Hz rodando a 60 Hz. E mais comum do que parece.",
  },
  {
    icone: "controle",
    nome: "Configuracao dos jogos",
    texto: "Edita os arquivos oficiais de CS2, Fortnite e GTA V com backup antes.",
  },
  {
    icone: "escudo",
    nome: "Integridade de memoria",
    texto: "O maior ganho unico do Windows 11, atras de um aviso que explica o custo.",
  },
  {
    icone: "faisca",
    nome: "Limpeza de sistema",
    texto: "Cache, temporarios e shader cache antigo, com o tamanho medido antes.",
  },
  {
    icone: "relogio",
    nome: "Programas na inicializacao",
    texto: "Le as chaves Run, a pasta Startup e as tarefas agendadas de uma vez so.",
  },
  {
    icone: "lixeira",
    nome: "Desinstalar apps do Windows",
    texto: "Lista o que veio de fabrica, com icone e tamanho, e tira o que voce nao usa.",
  },
  {
    icone: "rede",
    nome: "Rede e latencia",
    texto: "Algoritmo de Nagle, reserva de banda do QoS e Delivery Optimization.",
  },
  {
    icone: "engrenagem",
    nome: "Resposta do sistema",
    texto: "Prioridade da tarefa de jogo e CPU que o Windows reserva para segundo plano.",
  },
  {
    icone: "olho",
    nome: "Privacidade",
    texto: "Telemetria, ID de anuncio, historico de atividade e conteudo promovido.",
  },
  {
    icone: "disco",
    nome: "Disco e sistema de arquivos",
    texto: "Data de ultimo acesso do NTFS e nomes 8.3, que so custam escrita.",
  },
  {
    icone: "mouse",
    nome: "Mouse e teclado",
    texto: "Aceleracao do ponteiro, atraso de repeticao e teclas de aderencia.",
  },
  {
    icone: "voltar",
    nome: "Ponto de restauracao",
    texto: "Criado antes do primeiro ajuste avancado, alem do historico do proprio app.",
  },
  {
    icone: "camadas",
    nome: "Servicos que so pesam",
    texto: "SysMain, DiagTrack e Xbox saem do caminho. Rede, audio e seguranca, nunca.",
  },
  {
    icone: "cpu",
    nome: "Diagnostico do hardware",
    texto: "Le processador, placa, memoria, disco e monitor antes de sugerir qualquer coisa.",
  },
  {
    icone: "alerta",
    nome: "Avisos que ninguem da",
    texto: "Memoria rodando abaixo do perfil XMP e driver de video velho, com o que fazer.",
  },
];

export interface Categoria {
  nome: string;
  texto: string;
  exemplos: string[];
}

/** A tabela do meio da pagina. As descricoes sao as mesmas do enum no codigo. */
export const CATEGORIAS: Categoria[] = [
  {
    nome: "Sistema",
    texto: "Nucleo do Windows: agendamento, prioridade e resposta.",
    exemplos: ["Modo Jogo", "Gravacao em segundo plano", "Integridade de memoria", "HAGS"],
  },
  {
    nome: "Energia",
    texto: "Plano de energia, suspensao de dispositivos, hibernacao.",
    exemplos: ["Alto desempenho", "Suspensao seletiva de USB", "Inicializacao rapida"],
  },
  {
    nome: "Placa de video",
    texto: "Driver e comportamento da GPU.",
    exemplos: ["Perfil por jogo", "Atraso de TDR", "Telemetria da NVIDIA"],
  },
  {
    nome: "Tela",
    texto: "Taxa de atualizacao e modo de exibicao.",
    exemplos: ["Hertz no maximo", "Tela cheia exclusiva", "Sobreposicao de planos"],
  },
  {
    nome: "Rede",
    texto: "Pilha de rede e latencia.",
    exemplos: ["Algoritmo de Nagle", "Reserva de banda do QoS", "Delivery Optimization"],
  },
  {
    nome: "Inicializacao",
    texto: "O que sobe junto com o Windows.",
    exemplos: ["Atraso de inicio", "Pre-carga do Edge", "Programas de terceiros"],
  },
  {
    nome: "Disco",
    texto: "Sistema de arquivos e armazenamento.",
    exemplos: ["Data de ultimo acesso", "Nomes 8.3", "SysMain em SSD"],
  },
  {
    nome: "Entrada",
    texto: "Mouse e teclado.",
    exemplos: ["Aceleracao do ponteiro", "Resposta do teclado", "Teclas de aderencia"],
  },
  {
    nome: "Privacidade",
    texto: "Coleta de dados, sugestoes e conteudo promovido.",
    exemplos: ["Nivel de telemetria", "ID de anuncio", "Historico de atividade"],
  },
  {
    nome: "Interface",
    texto: "Animacoes, notificacoes e enfeites que custam GPU.",
    exemplos: ["Animacoes de janela", "Widgets", "Notificacoes"],
  },
  {
    nome: "Jogos",
    texto: "Arquivos de configuracao dos proprios jogos.",
    exemplos: ["cs2_video.txt", "GameUserSettings.ini", "settings.xml"],
  },
];

export interface Plano {
  id: "mensal" | "anual";
  nome: string;
  chamada: string;
  /**
   * Em centavos, ou `null` enquanto o preco nao esta definido.
   *
   * A pagina trata `null` como estado de verdade, nao como erro: mostra o que o plano
   * inclui e troca so o numero por "em definicao". Inventar um preco para a tela nao
   * ficar vazia e o jeito mais rapido de prometer o que nao se vai cobrar.
   */
  centavos: number | null;
  periodo: string;
  destaque: boolean;
  inclui: string[];
  observacao?: string;
}

export const PLANOS: Plano[] = [
  {
    id: "mensal",
    nome: "Mensal",
    chamada: "Para experimentar sem compromisso.",
    centavos: 2990,
    periodo: "por mes",
    destaque: false,
    inclui: [
      `As ${TOTAL_OTIMIZACOES} otimizacoes do catalogo`,
      "Perfis de CS2, Fortnite e GTA V",
      "Medicao antes e depois",
      "Limpeza, inicializacao e desinstalacao",
      "Ate 2 computadores",
      "Atualizacoes enquanto a assinatura estiver ativa",
    ],
  },
  {
    id: "anual",
    nome: "Anual",
    chamada: "O mesmo painel, pagando menos por mes.",
    centavos: 16790,
    periodo: "por ano",
    destaque: true,
    inclui: [
      "Tudo do plano mensal",
      // 16790 / 12 = 1399,16...; o arredondamento para baixo e de proposito: numero
      // de propaganda que arredonda para cima vira reclamacao na primeira conta.
      "Sai por R$ 13,99 por mes",
      "Suporte com prioridade",
      "Preco travado enquanto voce renovar",
    ],
    observacao: "Pix e cartao pelo Mercado Pago. Fora do Brasil, PayPal.",
  },
];

/**
 * Quanto o anual economiza contra doze mensais, em pontos percentuais.
 *
 * <p>Calculado dos dois precos, e nao escrito a mao: numero de desconto em texto fixo
 * e o primeiro a mentir quando um dos planos muda de valor - e ninguem confere.</p>
 */
export function economiaDoAnual(): number | null {
  const mensal = PLANOS.find((p) => p.id === "mensal")?.centavos;
  const anual = PLANOS.find((p) => p.id === "anual")?.centavos;

  if (!mensal || !anual) {
    return null;
  }

  const cheio = mensal * 12;

  return anual >= cheio ? null : Math.round((1 - anual / cheio) * 100);
}

export interface Pergunta {
  pergunta: string;
  resposta: string;
}

/**
 * A primeira pergunta e a que o cliente realmente tem.
 *
 * Quem procura "fps boost" ja ouviu falar de alguem banido por usar programa de
 * otimizacao. Enterrar isso no meio da lista, depois de "como cancelo", seria fingir
 * que a duvida nao existe.
 */
export const PERGUNTAS: Pergunta[] = [
  {
    pergunta: "Isso toma ban?",
    resposta:
      "Nao. O painel nunca le nem escreve memoria de jogo, nunca injeta DLL e nunca " +
      "instala driver de kernel - que e exatamente o que VAC, EAC e BattlEye procuram. " +
      "Ele mexe em configuracao do Windows, em configuracao do driver de video pela API " +
      "oficial da NVIDIA e nos arquivos de configuracao que os proprios jogos criam. Sao " +
      "as mesmas mudancas que voce faria a mao.",
  },
  {
    pergunta: "E se ficar pior do que estava?",
    resposta:
      "Toda otimizacao guarda o valor anterior antes de mudar qualquer coisa, e a aba " +
      "Backup desfaz item por item ou tudo de uma vez. Antes do primeiro ajuste avancado " +
      "o painel tambem cria um ponto de restauracao do Windows. E por isso que a medicao " +
      "importa: se o numero nao melhorou, voce ve e reverte.",
  },
  {
    pergunta: "Quanto de FPS eu vou ganhar?",
    resposta:
      "Depende do seu PC, e quem responde isso com um numero na propaganda esta " +
      "chutando. Um PC com placa de video sobrando e processador sufocado ganha muito; um " +
      "PC ja bem configurado ganha pouco. O painel mede o seu antes e o seu depois e " +
      "mostra a diferenca - inclusive quando ela for pequena.",
  },
  {
    pergunta: "Funciona so nesses tres jogos?",
    resposta:
      "As otimizacoes do Windows, do driver e do sistema valem para qualquer jogo. O que " +
      `e especifico de ${JOGOS.join(", ")} sao os perfis prontos que editam os arquivos ` +
      "de configuracao de cada um. Outros jogos entram conforme a gente consiga testar de " +
      "verdade.",
  },
  {
    pergunta: "Preciso ficar conectado na internet?",
    resposta:
      "So para autorizar o computador na primeira vez. Depois disso o painel guarda uma " +
      "licenca assinada que vale offline por varios dias e se renova sozinha quando voce " +
      "estiver conectado. Queda de internet nao tranca o seu jogo.",
  },
  {
    pergunta: "Serve no Windows 10?",
    resposta:
      "Serve. Windows 10 e Windows 11, 64 bits. Algumas otimizacoes so existem em uma das " +
      "duas versoes, e o painel esconde o que nao se aplica ao seu sistema em vez de " +
      "mostrar botao que nao faz nada.",
  },
  {
    pergunta: "Posso usar em mais de um computador?",
    resposta:
      "Pode, dentro do limite do seu plano. Se voce formatar ou trocar de maquina, a area " +
      "do cliente tem um botao para soltar o computador antigo e liberar a vaga na hora, " +
      "sem falar com o suporte.",
  },
  {
    pergunta: "Como eu cancelo?",
    resposta:
      "Pela sua conta, a qualquer momento, sem falar com ninguem. A assinatura continua " +
      "valendo ate o fim do periodo que voce ja pagou.",
  },
];
