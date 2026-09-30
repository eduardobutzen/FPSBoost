import { desc, eq } from "drizzle-orm";

import { db, versoes } from "@/lib/db";

/**
 * As versoes publicadas: a que baixar e o que mudou em cada uma.
 *
 * A mesma tabela alimenta o download e o changelog. Sao duas telas porque respondem a
 * perguntas diferentes - "o que eu instalo agora" e "vale a pena atualizar" - mas uma
 * fonte so, para nunca dizerem versoes diferentes.
 */

export interface VersaoPublicada {
  versao: string;
  canal: "estavel" | "beta";
  arquivo: string;
  sha256: string;
  tamanhoBytes: number;
  notas: string | null;
  publicadaEm: Date;
}

export async function ultimaVersao(): Promise<VersaoPublicada | null> {
  const [linha] = await db
    .select()
    .from(versoes)
    .where(eq(versoes.canal, "estavel"))
    .orderBy(desc(versoes.publicadaEm))
    .limit(1);

  return linha ?? null;
}

export async function listarVersoes(limite = 20): Promise<VersaoPublicada[]> {
  return db
    .select()
    .from(versoes)
    .where(eq(versoes.canal, "estavel"))
    .orderBy(desc(versoes.publicadaEm))
    .limit(limite);
}

export function emMegabytes(bytes: number): string {
  return `${(bytes / 1024 / 1024).toFixed(0)} MB`;
}

/**
 * Quebra as notas da versao em linhas para virar lista na tela.
 *
 * As notas sao texto livre escrito por quem publica. Tratar cada linha como um item e
 * tirar o hifen da frente deixa escrever do jeito natural - uma linha por mudanca, com
 * ou sem marcador - sem precisar de editor especial no painel admin.
 */
export function comoLista(notas: string | null): string[] {
  if (!notas) {
    return [];
  }

  return notas
    .split("\n")
    .map((linha) => linha.replace(/^\s*[-*•]\s*/, "").trim())
    .filter((linha) => linha.length > 0);
}
