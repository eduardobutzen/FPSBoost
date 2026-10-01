import {
  bigint,
  boolean,
  index,
  integer,
  jsonb,
  pgEnum,
  pgTable,
  text,
  timestamp,
  uniqueIndex,
  uuid,
} from "drizzle-orm/pg-core";

/**
 * Esquema do banco.
 *
 * Cobre as fases 1 e 2 do plano: fundacao, licenca e pagamento. Chamados, tutoriais e
 * benchmarks enviados pelo cliente entram com as fases deles - tabela criada antes de
 * ter uso vira tabela que ninguem sabe se ainda serve.
 */

// ---------------------------------------------------------------- tipos

export const planoEnum = pgEnum("plano", ["mensal", "anual"]);

export const licencaStatusEnum = pgEnum("licenca_status", [
  "ativa",
  /** Pagamento atrasado. O app ainda abre ate o token vencer; e a janela de cobranca. */
  "inadimplente",
  /** Cancelada ou estornada. A proxima revalidacao nega. */
  "suspensa",
]);

export const assinaturaStatusEnum = pgEnum("assinatura_status", [
  "ativa",
  "inadimplente",
  "cancelada",
  /** Cancelamento pedido, mas o periodo pago ainda corre. */
  "encerrando",
]);

export const cobrancaStatusEnum = pgEnum("cobranca_status", [
  "pendente",
  "aprovada",
  "recusada",
  "estornada",
]);

export const provedorEnum = pgEnum("provedor", ["mercadopago", "paypal"]);

export const canalEnum = pgEnum("canal", ["estavel", "beta"]);

export const papelEnum = pgEnum("papel", ["cliente", "admin"]);

export const ticketStatusEnum = pgEnum("ticket_status", [
  /** A bola esta com a gente: o cliente escreveu e ninguem respondeu ainda. */
  "aberto",
  /** A bola esta com o cliente: respondemos e estamos esperando. */
  "respondido",
  "resolvido",
]);

/**
 * Para que serve o chamado.
 *
 * Existe para o administrador saber o que o espera antes de abrir. `hardware` e a
 * categoria mais importante: com uma maquina por conta, trocar uma peca vira um
 * chamado, e esses precisam ser achados juntos.
 */
export const ticketAssuntoEnum = pgEnum("ticket_assunto", [
  "hardware",
  "pagamento",
  "tecnico",
  "outro",
]);

// ---------------------------------------------------------------- pessoas

/**
 * O login fica no Supabase Auth; aqui mora o que e do produto.
 * <p>
 * A ligacao e por <code>authId</code> e nao por chave estrangeira entre esquemas: o
 * vinculo continua valendo se um dia a autenticacao mudar de lugar, e migracao nao
 * depende do esquema interno do Supabase.
 */
export const usuarios = pgTable(
  "usuarios",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    authId: uuid("auth_id").notNull(),
    email: text("email").notNull(),
    nome: text("nome"),
    /**
     * Endereco publico da foto, no armazenamento do Supabase.
     *
     * <p>Guarda o endereco e nao a imagem: binario em coluna de banco atravessa a
     * rede em toda consulta que esquecer de exclui-lo, e aqui o retrato do usuario e
     * lido em quase toda tela.</p>
     */
    avatarUrl: text("avatar_url"),
    papel: papelEnum("papel").notNull().default("cliente"),
    criadoEm: timestamp("criado_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [
    uniqueIndex("usuarios_auth_id_idx").on(t.authId),
    uniqueIndex("usuarios_email_idx").on(t.email),
  ],
);

// ---------------------------------------------------------------- dinheiro

/**
 * A assinatura em termos seus, nao do provedor. O resto do sistema le daqui e nunca
 * pergunta ao Mercado Pago ou ao PayPal - e o que permite ter dois provedores sem
 * duplicar cada regra de negocio.
 */
export const assinaturas = pgTable(
  "assinaturas",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    usuarioId: uuid("usuario_id")
      .notNull()
      .references(() => usuarios.id, { onDelete: "restrict" }),
    provedor: provedorEnum("provedor").notNull(),
    /** Identificador da assinatura no provedor. */
    refExterna: text("ref_externa").notNull(),
    plano: planoEnum("plano").notNull(),
    status: assinaturaStatusEnum("status").notNull().default("ativa"),
    /** Ate quando esta pago. E o que decide se a licenca continua valendo. */
    periodoAte: timestamp("periodo_ate", { withTimezone: true }).notNull(),
    canceladaEm: timestamp("cancelada_em", { withTimezone: true }),
    criadaEm: timestamp("criada_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [
    // O par provedor + referencia e unico: e o que impede um webhook reenviado de
    // criar uma segunda assinatura para a mesma compra.
    uniqueIndex("assinaturas_provedor_ref_idx").on(t.provedor, t.refExterna),
    index("assinaturas_usuario_idx").on(t.usuarioId),
  ],
);

/** Cada cobranca, aprovada ou nao. E o livro de vendas. */
export const cobrancas = pgTable(
  "cobrancas",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    usuarioId: uuid("usuario_id")
      .notNull()
      .references(() => usuarios.id, { onDelete: "restrict" }),
    assinaturaId: uuid("assinatura_id").references(() => assinaturas.id, {
      onDelete: "set null",
    }),
    provedor: provedorEnum("provedor").notNull(),
    refExterna: text("ref_externa").notNull(),
    /** Em centavos, para nunca depender de ponto flutuante com dinheiro. */
    valorCentavos: integer("valor_centavos").notNull(),
    moeda: text("moeda").notNull(),
    status: cobrancaStatusEnum("status").notNull(),
    pagaEm: timestamp("paga_em", { withTimezone: true }),
    criadaEm: timestamp("criada_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [
    uniqueIndex("cobrancas_provedor_ref_idx").on(t.provedor, t.refExterna),
    index("cobrancas_usuario_idx").on(t.usuarioId),
    index("cobrancas_paga_em_idx").on(t.pagaEm),
  ],
);

/**
 * Tudo que chega dos provedores, cru.
 * <p>
 * Guardar a carga original antes de interpretar e o que permite reprocessar quando a
 * interpretacao tinha bug - sem isso, um erro no manipulador vira cliente que pagou e
 * ficou sem licenca, sem nenhuma forma de recuperar.
 */
export const eventosWebhook = pgTable(
  "eventos_webhook",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    provedor: provedorEnum("provedor").notNull(),
    /** Identificador do evento no provedor. E a chave de idempotencia. */
    eventoExterno: text("evento_externo").notNull(),
    carga: jsonb("carga").notNull(),
    recebidoEm: timestamp("recebido_em", { withTimezone: true }).notNull().defaultNow(),
    processadoEm: timestamp("processado_em", { withTimezone: true }),
    /** Preenchido quando o processamento falhou. Alimenta a fila de reprocessamento. */
    erro: text("erro"),
    tentativas: integer("tentativas").notNull().default(0),
  },
  (t) => [
    uniqueIndex("eventos_provedor_externo_idx").on(t.provedor, t.eventoExterno),
    // Para a tela de "pagou e nao virou licenca": os que chegaram e nunca processaram.
    index("eventos_pendentes_idx").on(t.processadoEm),
  ],
);

// ---------------------------------------------------------------- licenca

export const licencas = pgTable(
  "licencas",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    usuarioId: uuid("usuario_id")
      .notNull()
      .references(() => usuarios.id, { onDelete: "restrict" }),
    assinaturaId: uuid("assinatura_id").references(() => assinaturas.id, {
      onDelete: "set null",
    }),
    /**
     * Numero da licenca, para o cliente citar no suporte e para voce achar no painel.
     * <b>Nao e credencial</b>: o acesso e pela conta, e saber este numero nao da
     * acesso a nada. Existe porque "minha licenca e a PB-K3M2..." resolve um chamado
     * mais rapido que "meu e-mail e...".
     */
    numero: text("numero").notNull(),
    plano: planoEnum("plano").notNull(),
    status: licencaStatusEnum("status").notNull().default("ativa"),
    /**
     * Uma maquina por conta.
     *
     * <p>E o numero que sustenta a licenca: sem limite, uma conta vira licenca de
     * grupo. O computador e identificado pela impressao de hardware, e troca de peca
     * ou de PC passa pelo suporte - que e tambem onde se percebe uma conta sendo
     * compartilhada.</p>
     *
     * <p>Continua sendo uma coluna, e nao uma constante, porque excecao existe: um
     * cliente que joga no PC e no notebook pode receber duas vagas pelo painel sem
     * mudar uma linha de codigo.</p>
     */
    maxMaquinas: integer("max_maquinas").notNull().default(1),
    validaAte: timestamp("valida_ate", { withTimezone: true }).notNull(),
    criadaEm: timestamp("criada_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [
    uniqueIndex("licencas_numero_idx").on(t.numero),
    index("licencas_usuario_idx").on(t.usuarioId),
  ],
);

/** Uma linha por maquina ativada. E o que o cliente ve e solta na area dele. */
export const ativacoes = pgTable(
  "ativacoes",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    licencaId: uuid("licenca_id")
      .notNull()
      .references(() => licencas.id, { onDelete: "cascade" }),
    /** Hash dos identificadores de hardware. Nunca guarda os originais. */
    impressaoDigital: text("impressao_digital").notNull(),
    /** Para o cliente reconhecer qual maquina e qual na hora de soltar. */
    apelido: text("apelido"),

    /**
     * Credencial desta maquina, guardada como hash.
     * <p>
     * Substitui a chave digitada: depois que o cliente autoriza pelo navegador, o app
     * recebe este segredo e o usa para revalidar sozinho, sem pedir login de novo. Vai
     * em hash porque vazamento do banco nao pode virar acesso - e o mesmo motivo pelo
     * qual senha nunca e guardada em claro.
     */
    tokenHash: text("token_hash"),
    primeiroAcesso: timestamp("primeiro_acesso", { withTimezone: true }).notNull().defaultNow(),
    ultimoAcesso: timestamp("ultimo_acesso", { withTimezone: true }).notNull().defaultNow(),
    soltaEm: timestamp("solta_em", { withTimezone: true }),
  },
  (t) => [
    // A mesma maquina nao pode ocupar duas vagas da mesma licenca.
    uniqueIndex("ativacoes_licenca_maquina_idx").on(t.licencaId, t.impressaoDigital),
  ],
);

/**
 * Codigo de uso unico gerado quando o cliente autoriza uma maquina pelo navegador.
 * <p>
 * Vive poucos minutos e some depois de trocado. O desafio guardado aqui e a metade
 * publica de um par que so o app conhece: sem ele, alguem que interceptasse o codigo
 * na volta ainda nao conseguiria troca-lo por uma licenca.
 */
export const autorizacoes = pgTable(
  "autorizacoes",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    /** O codigo em si, em hash - ele viaja na URL de retorno. */
    codigoHash: text("codigo_hash").notNull(),
    usuarioId: uuid("usuario_id")
      .notNull()
      .references(() => usuarios.id, { onDelete: "cascade" }),
    /** SHA-256 do segredo que o app guardou. Confirma que quem troca e quem pediu. */
    desafio: text("desafio").notNull(),
    impressaoDigital: text("impressao_digital").notNull(),
    apelido: text("apelido"),
    expiraEm: timestamp("expira_em", { withTimezone: true }).notNull(),
    usadoEm: timestamp("usado_em", { withTimezone: true }),
    criadoEm: timestamp("criado_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [
    uniqueIndex("autorizacoes_codigo_idx").on(t.codigoHash),
    index("autorizacoes_expira_idx").on(t.expiraEm),
  ],
);

// ---------------------------------------------------------------- entrega

export const versoes = pgTable(
  "versoes",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    versao: text("versao").notNull(),
    canal: canalEnum("canal").notNull().default("estavel"),
    arquivo: text("arquivo").notNull(),
    /** Confere a integridade do download e detecta build trocado. */
    sha256: text("sha256").notNull(),
    tamanhoBytes: bigint("tamanho_bytes", { mode: "number" }).notNull(),
    notas: text("notas"),
    publicadaEm: timestamp("publicada_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [uniqueIndex("versoes_canal_versao_idx").on(t.canal, t.versao)],
);

// ---------------------------------------------------------------- suporte

/**
 * Um chamado de ajuda.
 *
 * <p>Nasceu junto com o limite de uma maquina por conta: quem troca de placa de video
 * perde o acesso ate alguem liberar, e esse alguem precisa de um lugar para ser
 * encontrado. E-mail nao serve - some na caixa de entrada e nao mostra a licenca de
 * quem escreveu.</p>
 */
export const tickets = pgTable(
  "tickets",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    usuarioId: uuid("usuario_id")
      .notNull()
      .references(() => usuarios.id, { onDelete: "cascade" }),
    assunto: ticketAssuntoEnum("assunto").notNull(),
    titulo: text("titulo").notNull(),
    status: ticketStatusEnum("status").notNull().default("aberto"),
    criadoEm: timestamp("criado_em", { withTimezone: true }).notNull().defaultNow(),
    /**
     * Mexe a cada mensagem. E por este campo que a fila e ordenada: chamado parado ha
     * tres dias precisa aparecer antes de um que acabou de ser respondido.
     */
    atualizadoEm: timestamp("atualizado_em", { withTimezone: true }).notNull().defaultNow(),
    resolvidoEm: timestamp("resolvido_em", { withTimezone: true }),
  },
  (t) => [
    index("tickets_usuario_idx").on(t.usuarioId),
    // A consulta do painel: o que esta aberto, mais parado primeiro.
    index("tickets_status_atualizado_idx").on(t.status, t.atualizadoEm),
  ],
);

export const mensagens = pgTable(
  "mensagens",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    ticketId: uuid("ticket_id")
      .notNull()
      .references(() => tickets.id, { onDelete: "cascade" }),
    autorId: uuid("autor_id").references(() => usuarios.id, { onDelete: "set null" }),
    /**
     * De que lado veio, gravado na hora.
     *
     * <p>Nao e derivado do papel do autor agora: se um cliente virar administrador - ou
     * o contrario - as mensagens antigas trocariam de lado sozinhas, e a conversa
     * passaria a mentir sobre quem disse o que.</p>
     */
    deAdmin: boolean("de_admin").notNull(),
    corpo: text("corpo").notNull(),
    criadaEm: timestamp("criada_em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [index("mensagens_ticket_idx").on(t.ticketId, t.criadaEm)],
);

// ---------------------------------------------------------------- rastro

/**
 * Toda acao de administrador. Se uma licenca for revogada, fica escrito quem fez,
 * quando e por que - inclusive para te defender de uma reclamacao.
 */
export const registroAcoes = pgTable(
  "registro_acoes",
  {
    id: uuid("id").defaultRandom().primaryKey(),
    autorId: uuid("autor_id").references(() => usuarios.id, { onDelete: "set null" }),
    acao: text("acao").notNull(),
    alvo: text("alvo"),
    detalhe: jsonb("detalhe"),
    em: timestamp("em", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [index("registro_acoes_em_idx").on(t.em)],
);
