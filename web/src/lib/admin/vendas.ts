import { count, desc, eq } from "drizzle-orm";

import { cobrancas, db, usuarios } from "@/lib/db";

/**
 * As vendas, todas elas.
 *
 * <p>Lista as cobrancas de todos os clientes com o e-mail de quem pagou, que e por
 * onde se procura quando alguem escreve dizendo que pagou e nao recebeu.</p>
 */

export type FiltroDeStatus = "todas" | "pendente" | "aprovada" | "recusada" | "estornada";

export const FILTROS: { valor: FiltroDeStatus; texto: string }[] = [
  { valor: "todas", texto: "Todas" },
  { valor: "aprovada", texto: "Aprovadas" },
  { valor: "pendente", texto: "Pendentes" },
  { valor: "recusada", texto: "Recusadas" },
  { valor: "estornada", texto: "Estornadas" },
];

export interface VendaNaLista {
  id: string;
  usuarioId: string;
  email: string;
  valorCentavos: number;
  moeda: string;
  status: "pendente" | "aprovada" | "recusada" | "estornada";
  provedor: "mercadopago" | "paypal";
  refExterna: string;
  pagaEm: Date | null;
  criadaEm: Date;
}

export const POR_PAGINA = 20;

export interface PaginaDeVendas {
  linhas: VendaNaLista[];
  total: number;
  pagina: number;
  paginas: number;
  filtro: FiltroDeStatus;
}

/** Aceita so os valores conhecidos: o filtro chega pela barra de enderecos. */
export function filtroValido(bruto: string | undefined): FiltroDeStatus {
  return FILTROS.some((f) => f.valor === bruto) ? (bruto as FiltroDeStatus) : "todas";
}

export async function listarVendas(
  filtro: FiltroDeStatus = "todas",
  pagina = 1,
): Promise<PaginaDeVendas> {
  const onde = filtro === "todas" ? undefined : eq(cobrancas.status, filtro);

  const [{ total }] = await db.select({ total: count() }).from(cobrancas).where(onde);

  const paginas = Math.max(1, Math.ceil(total / POR_PAGINA));
  const atual = Math.min(Math.max(1, Math.trunc(pagina) || 1), paginas);

  const linhas = await db
    .select({
      id: cobrancas.id,
      usuarioId: cobrancas.usuarioId,
      email: usuarios.email,
      valorCentavos: cobrancas.valorCentavos,
      moeda: cobrancas.moeda,
      status: cobrancas.status,
      provedor: cobrancas.provedor,
      refExterna: cobrancas.refExterna,
      pagaEm: cobrancas.pagaEm,
      criadaEm: cobrancas.criadaEm,
    })
    .from(cobrancas)
    .innerJoin(usuarios, eq(usuarios.id, cobrancas.usuarioId))
    .where(onde)
    .orderBy(desc(cobrancas.criadaEm))
    .limit(POR_PAGINA)
    .offset((atual - 1) * POR_PAGINA);

  return { linhas, total, pagina: atual, paginas, filtro };
}
