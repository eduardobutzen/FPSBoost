import { createClient } from "@supabase/supabase-js";
import { eq } from "drizzle-orm";

import { db, usuarios } from "@/lib/db";

/**
 * O perfil do cliente: nome e foto.
 *
 * <p>A foto vai para o armazenamento do Supabase e so o endereco entra no banco.
 * Guardar o binario numa coluna faria toda consulta que esquecesse de exclui-la
 * arrastar a imagem pela rede - e o retrato e lido em quase toda tela.</p>
 */

export const LIMITE_DA_FOTO = 2 * 1024 * 1024;
export const BALDE = "avatares";

/**
 * Cliente com a chave de servico, so para o armazenamento.
 *
 * <p>A alternativa seria o navegador enviar direto, com a chave anonima e regras de
 * acesso no balde. Isso significaria ligar RLS para um caso so e confiar no navegador
 * para dizer de quem e a pasta. Aqui o servidor ja sabe quem esta logado, e o caminho
 * do arquivo sai do id da sessao - nao de nada que o cliente mandou.</p>
 */
function armazenamento() {
  const url = process.env.NEXT_PUBLIC_SUPABASE_URL;
  const chave = process.env.SUPABASE_SERVICE_ROLE_KEY;

  if (!url || !chave) {
    throw new Error(
      "NEXT_PUBLIC_SUPABASE_URL e SUPABASE_SERVICE_ROLE_KEY sao necessarias para " +
        "guardar a foto de perfil.",
    );
  }

  return createClient(url, chave, {
    auth: { autoRefreshToken: false, persistSession: false },
  }).storage.from(BALDE);
}

const TIPOS: Record<string, { ext: string; assinatura: number[] }> = {
  // A assinatura e os primeiros bytes do arquivo. O `type` que o navegador manda e
  // so um rotulo: qualquer um renomeia .exe para .png e o campo chega dizendo imagem.
  "image/png": { ext: "png", assinatura: [0x89, 0x50, 0x4e, 0x47] },
  "image/jpeg": { ext: "jpg", assinatura: [0xff, 0xd8, 0xff] },
  "image/webp": { ext: "webp", assinatura: [0x52, 0x49, 0x46, 0x46] },
};

export type ErroDaFoto = "tipo" | "tamanho" | "conteudo" | "vazio";

export type ResultadoDaFoto = { ok: true; url: string } | { ok: false; motivo: ErroDaFoto };

/**
 * Confere os bytes, nao o rotulo.
 *
 * <p>Separado da gravacao para poder ser testado sem rede: e a parte que decide se um
 * arquivo entra, e a unica que tem como errar em silencio.</p>
 */
export function conferirFoto(
  tipo: string,
  tamanho: number,
  primeirosBytes: Uint8Array,
): { ok: true; ext: string } | { ok: false; motivo: ErroDaFoto } {
  if (tamanho === 0) {
    return { ok: false, motivo: "vazio" };
  }

  if (tamanho > LIMITE_DA_FOTO) {
    return { ok: false, motivo: "tamanho" };
  }

  const esperado = TIPOS[tipo];

  if (!esperado) {
    return { ok: false, motivo: "tipo" };
  }

  const bate = esperado.assinatura.every((b, i) => primeirosBytes[i] === b);

  return bate ? { ok: true, ext: esperado.ext } : { ok: false, motivo: "conteudo" };
}

export async function trocarFoto(usuarioId: string, arquivo: File): Promise<ResultadoDaFoto> {
  const bytes = new Uint8Array(await arquivo.arrayBuffer());
  const conferencia = conferirFoto(arquivo.type, bytes.byteLength, bytes.subarray(0, 4));

  if (!conferencia.ok) {
    return conferencia;
  }

  const balde = armazenamento();

  // O nome muda a cada troca. Sobrescrever o mesmo caminho faria o navegador e o CDN
  // continuarem mostrando a foto antiga ate o cache vencer - e a pessoa concluiria
  // que a troca nao funcionou.
  const caminho = `${usuarioId}/${Date.now()}.${conferencia.ext}`;

  const { error } = await balde.upload(caminho, bytes, {
    contentType: arquivo.type,
    cacheControl: "31536000",
  });

  if (error) {
    throw new Error(`Nao consegui guardar a foto: ${error.message}`);
  }

  const { data } = balde.getPublicUrl(caminho);

  const [antes] = await db
    .select({ url: usuarios.avatarUrl })
    .from(usuarios)
    .where(eq(usuarios.id, usuarioId))
    .limit(1);

  await db
    .update(usuarios)
    .set({ avatarUrl: data.publicUrl })
    .where(eq(usuarios.id, usuarioId));

  await apagarAnterior(antes?.url ?? null, usuarioId);

  return { ok: true, url: data.publicUrl };
}

export async function removerFoto(usuarioId: string): Promise<void> {
  const [antes] = await db
    .select({ url: usuarios.avatarUrl })
    .from(usuarios)
    .where(eq(usuarios.id, usuarioId))
    .limit(1);

  await db.update(usuarios).set({ avatarUrl: null }).where(eq(usuarios.id, usuarioId));
  await apagarAnterior(antes?.url ?? null, usuarioId);
}

/**
 * Apaga a foto anterior, quando ela era nossa.
 *
 * <p>Quem entrou pelo Discord chega com o endereco da foto <i>de la</i>. Tentar
 * apagar isso nao faria nada, mas extrair um caminho de um endereco que nao e nosso e
 * o tipo de conta que acaba apagando o arquivo errado - entao o endereco precisa
 * comecar pelo nosso balde e pela pasta do proprio usuario.</p>
 */
async function apagarAnterior(url: string | null, usuarioId: string): Promise<void> {
  if (!url) return;

  const marca = `/${BALDE}/`;
  const corte = url.indexOf(marca);

  if (corte < 0) return;

  const caminho = url.slice(corte + marca.length);

  if (!caminho.startsWith(`${usuarioId}/`)) return;

  await armazenamento().remove([caminho]);
}

export const LIMITE_DO_NOME = 60;

/** Troca o nome que aparece na barra, no suporte e no app. */
export async function trocarNome(usuarioId: string, bruto: unknown): Promise<boolean> {
  const nome = typeof bruto === "string" ? bruto.trim().slice(0, LIMITE_DO_NOME) : "";

  if (nome.length === 0) {
    return false;
  }

  await db.update(usuarios).set({ nome }).where(eq(usuarios.id, usuarioId));

  return true;
}
