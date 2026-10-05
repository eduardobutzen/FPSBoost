import { desc, eq } from "drizzle-orm";

import { db, registroAcoes, usuarios } from "@/lib/db";

/**
 * O rastro de tudo que um administrador faz.
 *
 * <p>Existe por dois motivos, e o segundo e o que importa mais: lembrar o que foi
 * feito, e <b>poder provar</b> o que foi feito. Quando um cliente disser que a licenca
 * dele foi cancelada sem motivo, a resposta precisa ser uma linha com data, autor e
 * detalhe - nao a memoria de alguem.</p>
 *
 * <p>Por isso o registro e escrito pela mesma funcao que executa a acao, e nao por
 * quem chama: acao que grava o proprio rastro nao tem como ser esquecida.</p>
 */

export type Acao =
  | "licenca.criar"
  | "licenca.suspender"
  | "licenca.reativar"
  | "licenca.estender"
  /** Dias somados em muitas licencas de uma vez, por uma falha nossa. */
  | "licenca.lote"
  | "licenca.vagas"
  | "maquina.soltar"
  | "hwid.resetar"
  | "usuario.editar"
  | "versao.publicar"
  | "versao.remover";

export async function anotar(
  autorId: string,
  acao: Acao,
  alvo: string,
  detalhe?: Record<string, unknown>,
): Promise<void> {
  await db.insert(registroAcoes).values({ autorId, acao, alvo, detalhe: detalhe ?? null });
}

export interface LinhaDoRegistro {
  id: string;
  acao: string;
  alvo: string | null;
  detalhe: unknown;
  em: Date;
  autor: string | null;
}

export async function listarRegistro(limite = 60): Promise<LinhaDoRegistro[]> {
  const linhas = await db
    .select({
      id: registroAcoes.id,
      acao: registroAcoes.acao,
      alvo: registroAcoes.alvo,
      detalhe: registroAcoes.detalhe,
      em: registroAcoes.em,
      autor: usuarios.email,
    })
    .from(registroAcoes)
    // leftJoin e nao innerJoin: o autor e `on delete set null`, e uma linha sem autor
    // continua sendo a prova de que algo aconteceu. Com innerJoin ela sumiria.
    .leftJoin(usuarios, eq(usuarios.id, registroAcoes.autorId))
    .orderBy(desc(registroAcoes.em))
    .limit(limite);

  return linhas;
}

/** O texto que aparece na tela para cada acao. */
export const NOME_DA_ACAO: Record<string, string> = {
  "licenca.criar": "Criou uma licenca",
  "licenca.suspender": "Suspendeu a licenca",
  "licenca.reativar": "Reativou a licenca",
  "licenca.estender": "Estendeu a validade",
  "licenca.lote": "Somou dias em varias licencas",
  "licenca.vagas": "Mudou o limite de computadores",
  "maquina.soltar": "Soltou um computador",
  "hwid.resetar": "Resetou o HWID",
  "usuario.editar": "Editou os dados do usuario",
  "versao.publicar": "Publicou uma versao",
  "versao.remover": "Removeu uma versao",
};
