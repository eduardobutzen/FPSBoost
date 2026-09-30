import { and, count, desc, eq } from "drizzle-orm";

import { assinaturas, cobrancas, db } from "@/lib/db";

/**
 * Assinatura e cobrancas, do ponto de vista do cliente.
 *
 * Le das tabelas do produto e nunca do Mercado Pago ou do PayPal. A area do cliente
 * precisa abrir rapido e continuar abrindo quando o provedor estiver fora do ar - e
 * quem escreve essas linhas e o webhook, que ja rodou antes de alguem olhar a tela.
 */

export type StatusAssinatura = "ativa" | "inadimplente" | "cancelada" | "encerrando";

export interface AssinaturaNaConta {
  plano: "mensal" | "anual";
  status: StatusAssinatura;
  provedor: "mercadopago" | "paypal";
  periodoAte: Date;
  canceladaEm: Date | null;
  criadaEm: Date;
}

export async function assinaturaDe(usuarioId: string): Promise<AssinaturaNaConta | null> {
  const [linha] = await db
    .select()
    .from(assinaturas)
    .where(eq(assinaturas.usuarioId, usuarioId))
    // A que vale mais tempo primeiro, igual ao criterio da licenca. Quem assinou,
    // cancelou e assinou de novo tem duas linhas, e a tela precisa mostrar a que vale.
    .orderBy(desc(assinaturas.periodoAte), desc(assinaturas.criadaEm))
    .limit(1);

  if (!linha) {
    return null;
  }

  return {
    plano: linha.plano,
    status: linha.status,
    provedor: linha.provedor,
    periodoAte: linha.periodoAte,
    canceladaEm: linha.canceladaEm,
    criadaEm: linha.criadaEm,
  };
}

export type StatusCobranca = "pendente" | "aprovada" | "recusada" | "estornada";

export interface CobrancaNaConta {
  id: string;
  /**
   * O que o cliente cita no suporte.
   *
   * Vem do identificador interno, nao da referencia do provedor: a referencia externa
   * pode conter dado que so interessa a nos, e ela muda de formato quando o provedor
   * muda. Oito caracteres bastam para achar a linha e sao curtos o bastante para
   * alguem ditar no chat.
   */
  numero: string;
  valorCentavos: number;
  moeda: string;
  status: StatusCobranca;
  provedor: "mercadopago" | "paypal";
  pagaEm: Date | null;
  criadaEm: Date;
}

export const POR_PAGINA = 8;

export interface PaginaDeCobrancas {
  linhas: CobrancaNaConta[];
  total: number;
  pagina: number;
  paginas: number;
}

export async function listarCobrancas(
  usuarioId: string,
  pagina = 1,
): Promise<PaginaDeCobrancas> {
  const [{ total }] = await db
    .select({ total: count() })
    .from(cobrancas)
    .where(eq(cobrancas.usuarioId, usuarioId));

  const paginas = Math.max(1, Math.ceil(total / POR_PAGINA));
  // Pagina fora do intervalo chega pela barra de enderecos, e o certo e mostrar a
  // ultima em vez de uma tabela vazia que parece defeito.
  const atual = Math.min(Math.max(1, Math.trunc(pagina) || 1), paginas);

  const linhas = await db
    .select()
    .from(cobrancas)
    .where(eq(cobrancas.usuarioId, usuarioId))
    .orderBy(desc(cobrancas.criadaEm))
    .limit(POR_PAGINA)
    .offset((atual - 1) * POR_PAGINA);

  return {
    total,
    pagina: atual,
    paginas,
    linhas: linhas.map((c) => ({
      id: c.id,
      numero: `PB-${c.id.replace(/-/g, "").slice(0, 6).toUpperCase()}`,
      valorCentavos: c.valorCentavos,
      moeda: c.moeda,
      status: c.status,
      provedor: c.provedor,
      pagaEm: c.pagaEm,
      criadaEm: c.criadaEm,
    })),
  };
}

/** O total ja pago. Serve de resumo na visao geral e de conferencia para o cliente. */
export async function totalPago(usuarioId: string): Promise<{ centavos: number; moeda: string }> {
  const linhas = await db
    .select({ valor: cobrancas.valorCentavos, moeda: cobrancas.moeda })
    .from(cobrancas)
    .where(and(eq(cobrancas.usuarioId, usuarioId), eq(cobrancas.status, "aprovada")));

  return {
    centavos: linhas.reduce((soma, l) => soma + l.valor, 0),
    // Moedas diferentes na mesma conta so acontecem se alguem pagar ora em real, ora
    // em dolar. Enquanto nao houver esse caso, a primeira linha responde.
    moeda: linhas[0]?.moeda ?? "BRL",
  };
}

export function emDinheiro(centavos: number, moeda = "BRL"): string {
  return new Intl.NumberFormat("pt-BR", { style: "currency", currency: moeda }).format(
    centavos / 100,
  );
}
