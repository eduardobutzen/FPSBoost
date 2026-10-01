import { desc, eq } from "drizzle-orm";

import { db, versoes } from "@/lib/db";

import { anotar } from "./registro";

/**
 * Publicar uma versao do painel.
 *
 * <p>Enquanto isto nao existia, a tela de download do cliente nunca saia do estado
 * vazio: nao havia caminho para colocar uma linha em `versoes` a nao ser abrir o
 * banco na mao.</p>
 *
 * <p>O arquivo entra como endereco, nao como upload. Binario de 60 MB passando por
 * funcao de servidor e caro e lento, e o instalador ja vai viver num lugar proprio
 * (release do repositorio, armazenamento de objetos) quando houver assinatura de
 * codigo. Colar o endereco hoje nao atrapalha isso depois.</p>
 */

export interface Rascunho {
  versao: string;
  canal: "estavel" | "beta";
  arquivo: string;
  sha256: string;
  tamanhoBytes: number;
  notas: string;
}

/**
 * Confere o rascunho antes de gravar.
 *
 * <p>Pura de proposito: e a parte que precisa de teste, e testar validacao atraves de
 * um formulario e de uma acao de servidor custa dez vezes mais para provar a mesma
 * coisa.</p>
 */
export function conferir(bruto: Partial<Rascunho>): { erros: string[]; limpo?: Rascunho } {
  const erros: string[] = [];

  const versao = (bruto.versao ?? "").trim();
  const arquivo = (bruto.arquivo ?? "").trim();
  const sha256 = (bruto.sha256 ?? "").trim().toLowerCase();
  const tamanhoBytes = Number(bruto.tamanhoBytes);
  const canal = bruto.canal === "beta" ? "beta" : "estavel";
  const notas = (bruto.notas ?? "").trim();

  // Numero de versao com tres partes. O app compara versoes para decidir se ha
  // atualizacao, e "1.2" contra "1.2.0" e o tipo de diferenca que faz a comparacao
  // mentir sem erro nenhum aparecer.
  if (!/^\d+\.\d+\.\d+$/.test(versao)) {
    erros.push("A versao precisa ter tres numeros, como 1.2.0.");
  }

  // So https: o instalador e exatamente o arquivo que nao pode trafegar em claro.
  if (!/^https:\/\/\S+$/.test(arquivo)) {
    erros.push("O endereco do arquivo precisa comecar com https://.");
  }

  // 64 digitos hexadecimais. Soma errada e pior que soma ausente: o cliente confere,
  // nao bate, e conclui que baixou um arquivo adulterado.
  if (!/^[0-9a-f]{64}$/.test(sha256)) {
    erros.push("O SHA-256 precisa ter 64 caracteres hexadecimais.");
  }

  if (!Number.isFinite(tamanhoBytes) || tamanhoBytes <= 0) {
    erros.push("O tamanho precisa ser um numero de bytes maior que zero.");
  }

  if (erros.length > 0) {
    return { erros };
  }

  return {
    erros: [],
    limpo: { versao, canal, arquivo, sha256, tamanhoBytes, notas },
  };
}

export type ResultadoDaPublicacao =
  | { ok: true; versao: string }
  | { ok: false; erros: string[] };

export async function publicar(
  autorId: string,
  bruto: Partial<Rascunho>,
): Promise<ResultadoDaPublicacao> {
  const { erros, limpo } = conferir(bruto);

  if (!limpo) {
    return { ok: false, erros };
  }

  const [jaExiste] = await db
    .select({ id: versoes.id })
    .from(versoes)
    .where(eq(versoes.versao, limpo.versao))
    .limit(1);

  if (jaExiste) {
    // A restricao unica do banco ja barraria, mas com um erro de Postgres cru na cara
    // de quem publicou. Esta checagem existe para a mensagem, nao para a garantia.
    return { ok: false, erros: [`A versao ${limpo.versao} ja foi publicada.`] };
  }

  await db.insert(versoes).values({
    versao: limpo.versao,
    canal: limpo.canal,
    arquivo: limpo.arquivo,
    sha256: limpo.sha256,
    tamanhoBytes: limpo.tamanhoBytes,
    notas: limpo.notas.length > 0 ? limpo.notas : null,
  });

  await anotar(autorId, "versao.publicar", limpo.versao, {
    canal: limpo.canal,
    tamanhoBytes: limpo.tamanhoBytes,
  });

  return { ok: true, versao: limpo.versao };
}

export interface VersaoNaLista {
  id: string;
  versao: string;
  canal: "estavel" | "beta";
  arquivo: string;
  sha256: string;
  tamanhoBytes: number;
  notas: string | null;
  publicadaEm: Date;
}

export async function listarTodasAsVersoes(): Promise<VersaoNaLista[]> {
  return db.select().from(versoes).orderBy(desc(versoes.publicadaEm)).limit(50);
}

/**
 * Tira uma versao do ar.
 *
 * <p>Apaga a linha em vez de marcar como escondida: a tabela e so o catalogo do que
 * esta disponivel, e o arquivo continua onde esta. Serve para desfazer uma publicacao
 * errada - endereco com erro de digitacao, soma trocada - minutos depois.</p>
 */
export async function remover(autorId: string, id: string): Promise<boolean> {
  const [alvo] = await db.select().from(versoes).where(eq(versoes.id, id)).limit(1);

  if (!alvo) {
    return false;
  }

  await db.delete(versoes).where(eq(versoes.id, id));
  await anotar(autorId, "versao.remover", alvo.versao, { canal: alvo.canal });

  return true;
}
