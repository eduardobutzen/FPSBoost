import { and, asc, count, desc, eq, sql } from "drizzle-orm";

import { db, licencas, mensagens, tickets, usuarios } from "@/lib/db";

import type { Assunto, StatusTicket } from "./assuntos";

/**
 * Chamados de suporte.
 *
 * <p>Um modulo so para os dois lados. A tentacao e separar - `lib/conta/tickets` e
 * `lib/admin/tickets` - mas as regras sao as mesmas conversa: quem escreve muda o
 * estado, o estado decide a fila, e a fila e o que o administrador abre de manha.
 * Duas copias dessas regras divergem na primeira correcao.</p>
 *
 * <p>A separacao que importa nao e por tela, e por <b>dono</b>: toda leitura de
 * cliente passa por <code>usuarioId</code> e toda escrita confere antes de gravar.</p>
 */

export interface TicketNaLista {
  id: string;
  titulo: string;
  assunto: Assunto;
  status: StatusTicket;
  criadoEm: Date;
  atualizadoEm: Date;
  mensagens: number;
}

export interface Mensagem {
  id: string;
  corpo: string;
  deAdmin: boolean;
  autor: string | null;
  criadaEm: Date;
}

export interface Conversa {
  id: string;
  titulo: string;
  assunto: Assunto;
  status: StatusTicket;
  criadoEm: Date;
  atualizadoEm: Date;
  resolvidoEm: Date | null;
  cliente: { id: string; email: string; nome: string | null };
  licenca: { numero: string; status: string; maxMaquinas: number } | null;
  mensagens: Mensagem[];
}

// ------------------------------------------------------------------ leitura

const CONTAGEM = sql<number>`(
  select count(*)::int from ${mensagens} where ${mensagens.ticketId} = ${tickets.id}
)`;

/** Os chamados de um cliente. Sempre presos ao dono - nunca recebe id de ticket. */
export async function ticketsDoCliente(usuarioId: string): Promise<TicketNaLista[]> {
  return db
    .select({
      id: tickets.id,
      titulo: tickets.titulo,
      assunto: tickets.assunto,
      status: tickets.status,
      criadoEm: tickets.criadoEm,
      atualizadoEm: tickets.atualizadoEm,
      mensagens: CONTAGEM,
    })
    .from(tickets)
    .where(eq(tickets.usuarioId, usuarioId))
    .orderBy(desc(tickets.atualizadoEm))
    .limit(50);
}

export interface TicketNaFila extends TicketNaLista {
  cliente: string;
  numero: string | null;
}

/**
 * A fila do administrador.
 *
 * <p>Ordenada por estado antes de data: os abertos primeiro, e dentro deles o mais
 * <b>antigo</b> no topo. Ordenar tudo por data mais recente poria um chamado ja
 * respondido na frente de outro esperando ha tres dias - que e a forma de atendimento
 * em que ninguem nunca e atendido.</p>
 */
export async function filaDeTickets(
  incluirResolvidos = false,
): Promise<TicketNaFila[]> {
  const base = db
    .select({
      id: tickets.id,
      titulo: tickets.titulo,
      assunto: tickets.assunto,
      status: tickets.status,
      criadoEm: tickets.criadoEm,
      atualizadoEm: tickets.atualizadoEm,
      mensagens: CONTAGEM,
      cliente: usuarios.email,
      numero: licencas.numero,
    })
    .from(tickets)
    .innerJoin(usuarios, eq(usuarios.id, tickets.usuarioId))
    .leftJoin(
      licencas,
      sql`${licencas.id} = (
        select l.id from ${licencas} l
         where l.usuario_id = ${tickets.usuarioId}
         order by l.valida_ate desc
         limit 1
      )`,
    );

  const linhas = await (incluirResolvidos
    ? base
    : base.where(sql`${tickets.status} <> 'resolvido'`)
  )
    // 'aberto' antes de 'respondido' antes de 'resolvido'; dentro de cada um, o mais
    // antigo primeiro.
    .orderBy(
      sql`case ${tickets.status} when 'aberto' then 0 when 'respondido' then 1 else 2 end`,
      asc(tickets.atualizadoEm),
    )
    .limit(100);

  return linhas;
}

/** Quantos chamados esperam resposta. Vai no selo da trilha do administrador. */
export async function quantosAbertos(): Promise<number> {
  const [linha] = await db
    .select({ v: count() })
    .from(tickets)
    .where(eq(tickets.status, "aberto"));

  return linha?.v ?? 0;
}

/**
 * Uma conversa inteira.
 *
 * <p><code>usuarioId</code> nulo significa "quem le e administrador". Quando vem
 * preenchido, o chamado so e devolvido se for daquele dono - e por isso que a tela do
 * cliente nunca precisa conferir nada: se nao e dele, nao existe.</p>
 */
export async function conversa(
  ticketId: string,
  usuarioId: string | null,
): Promise<Conversa | null> {
  const [linha] = await db
    .select({
      id: tickets.id,
      titulo: tickets.titulo,
      assunto: tickets.assunto,
      status: tickets.status,
      criadoEm: tickets.criadoEm,
      atualizadoEm: tickets.atualizadoEm,
      resolvidoEm: tickets.resolvidoEm,
      clienteId: usuarios.id,
      email: usuarios.email,
      nome: usuarios.nome,
    })
    .from(tickets)
    .innerJoin(usuarios, eq(usuarios.id, tickets.usuarioId))
    .where(
      usuarioId === null
        ? eq(tickets.id, ticketId)
        : and(eq(tickets.id, ticketId), eq(tickets.usuarioId, usuarioId)),
    )
    .limit(1);

  if (!linha) {
    return null;
  }

  const [conversas, licenca] = await Promise.all([
    listarMensagens(ticketId),
    db
      .select({
        numero: licencas.numero,
        status: licencas.status,
        maxMaquinas: licencas.maxMaquinas,
      })
      .from(licencas)
      .where(eq(licencas.usuarioId, linha.clienteId))
      .orderBy(desc(licencas.validaAte))
      .limit(1),
  ]);

  return {
    id: linha.id,
    titulo: linha.titulo,
    assunto: linha.assunto,
    status: linha.status,
    criadoEm: linha.criadoEm,
    atualizadoEm: linha.atualizadoEm,
    resolvidoEm: linha.resolvidoEm,
    cliente: { id: linha.clienteId, email: linha.email, nome: linha.nome },
    licenca: licenca[0] ?? null,
    mensagens: conversas,
  };
}

/**
 * As mensagens de um chamado, opcionalmente so as que vieram depois de uma.
 *
 * <p>O corte e o <b>id</b> de uma mensagem, nao um horario - e isso custou um teste
 * para descobrir. O Postgres guarda o instante com microssegundos; o Date do
 * JavaScript so tem milissegundos. Mandar o horario da ultima mensagem de volta como
 * parametro devolvia um valor ligeiramente menor que o gravado, e a comparacao
 * trazia <i>a propria mensagem outra vez</i>. No chat isso apareceria como a ultima
 * linha se repetindo a cada batida.</p>
 *
 * <p>Com o id, o instante exato e lido dentro do proprio SELECT e nunca passa pelo
 * JavaScript. O par <code>(criada_em, id)</code> ainda resolve o empate de duas
 * mensagens gravadas no mesmo microssegundo.</p>
 */
export async function listarMensagens(
  ticketId: string,
  depoisDe?: string,
): Promise<Mensagem[]> {
  const corte = depoisDe
    ? sql`and (${mensagens.criadaEm}, ${mensagens.id}) > (
        select c.criada_em, c.id from ${mensagens} c where c.id = ${depoisDe}::uuid
      )`
    : sql``;

  return db
    .select({
      id: mensagens.id,
      corpo: mensagens.corpo,
      deAdmin: mensagens.deAdmin,
      autor: usuarios.nome,
      criadaEm: mensagens.criadaEm,
    })
    .from(mensagens)
    .leftJoin(usuarios, eq(usuarios.id, mensagens.autorId))
    .where(sql`${eq(mensagens.ticketId, ticketId)} ${corte}`)
    .orderBy(asc(mensagens.criadaEm), asc(mensagens.id))
    .limit(500);
}

/**
 * O cliente e dono deste chamado?
 *
 * <p>Usado pelo endereco que o chat consulta de segundo em segundo. Separado de
 * <code>conversa</code> porque aquela traz a conversa inteira, e perguntar "e seu?"
 * nao deveria custar carregar duzentas mensagens.</p>
 */
export async function ehDono(ticketId: string, usuarioId: string): Promise<boolean> {
  const [linha] = await db
    .select({ id: tickets.id })
    .from(tickets)
    .where(and(eq(tickets.id, ticketId), eq(tickets.usuarioId, usuarioId)))
    .limit(1);

  return linha !== undefined;
}

// ------------------------------------------------------------------ escrita

export const LIMITE_DO_CORPO = 4000;
export const LIMITE_DO_TITULO = 120;

/** Recorta e limpa o que veio do formulario. Vazio depois disso nao vira mensagem. */
export function limpar(bruto: unknown, limite: number): string {
  return typeof bruto === "string" ? bruto.trim().slice(0, limite) : "";
}

export type ResultadoDeAbertura =
  | { ok: true; id: string }
  | { ok: false; motivo: "vazio" | "demais" };

/**
 * Quantos chamados sem resolver um cliente pode ter ao mesmo tempo.
 *
 * <p>Nao e para economizar linha no banco: cinco conversas abertas em paralelo com a
 * mesma pessoa viram cinco respostas pela metade. Fechar uma antes de abrir a proxima
 * atende melhor quem pergunta.</p>
 */
export const MAX_ABERTOS_POR_CLIENTE = 5;

export async function abrirTicket(
  usuarioId: string,
  assunto: Assunto,
  tituloBruto: unknown,
  corpoBruto: unknown,
): Promise<ResultadoDeAbertura> {
  const titulo = limpar(tituloBruto, LIMITE_DO_TITULO);
  const corpo = limpar(corpoBruto, LIMITE_DO_CORPO);

  if (titulo.length === 0 || corpo.length === 0) {
    return { ok: false, motivo: "vazio" };
  }

  const [{ v: abertos }] = await db
    .select({ v: count() })
    .from(tickets)
    .where(and(eq(tickets.usuarioId, usuarioId), sql`${tickets.status} <> 'resolvido'`));

  if (abertos >= MAX_ABERTOS_POR_CLIENTE) {
    return { ok: false, motivo: "demais" };
  }

  const [novo] = await db
    .insert(tickets)
    .values({ usuarioId, assunto, titulo, status: "aberto" })
    .returning({ id: tickets.id });

  await db
    .insert(mensagens)
    .values({ ticketId: novo.id, autorId: usuarioId, deAdmin: false, corpo });

  return { ok: true, id: novo.id };
}

/**
 * Responde num chamado.
 *
 * <p>Quem escreve decide o estado: cliente devolve para <code>aberto</code>,
 * administrador para <code>respondido</code>. Isso tambem reabre um chamado resolvido
 * quando o cliente volta a escrever - que e o comportamento que ele espera, em vez de
 * ter de abrir outro contando a historia de novo.</p>
 */
export async function responder(
  ticketId: string,
  autorId: string,
  deAdmin: boolean,
  corpoBruto: unknown,
  agora: Date = new Date(),
): Promise<boolean> {
  const corpo = limpar(corpoBruto, LIMITE_DO_CORPO);

  if (corpo.length === 0) {
    return false;
  }

  const [existe] = await db
    .select({ id: tickets.id })
    .from(tickets)
    .where(
      deAdmin
        ? eq(tickets.id, ticketId)
        : and(eq(tickets.id, ticketId), eq(tickets.usuarioId, autorId)),
    )
    .limit(1);

  if (!existe) {
    return false;
  }

  await db.insert(mensagens).values({ ticketId, autorId, deAdmin, corpo });

  await db
    .update(tickets)
    .set({
      status: deAdmin ? "respondido" : "aberto",
      atualizadoEm: agora,
      resolvidoEm: null,
    })
    .where(eq(tickets.id, ticketId));

  return true;
}

/** Fecha ou reabre. Os dois lados podem fechar; so o cliente volta atras escrevendo. */
export async function mudarStatus(
  ticketId: string,
  novo: StatusTicket,
  usuarioId: string | null,
  agora: Date = new Date(),
): Promise<boolean> {
  const alvo =
    usuarioId === null
      ? eq(tickets.id, ticketId)
      : and(eq(tickets.id, ticketId), eq(tickets.usuarioId, usuarioId));

  const [existe] = await db.select({ id: tickets.id }).from(tickets).where(alvo).limit(1);

  if (!existe) {
    return false;
  }

  await db
    .update(tickets)
    .set({
      status: novo,
      atualizadoEm: agora,
      resolvidoEm: novo === "resolvido" ? agora : null,
    })
    .where(eq(tickets.id, ticketId));

  return true;
}
