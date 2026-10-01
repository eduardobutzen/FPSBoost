import { and, desc, eq, isNull } from "drizzle-orm";
import { NextResponse } from "next/server";

import { ativacoes, db, licencas, versoes } from "@/lib/db";
import { guardavel } from "@/lib/license/segredos";

import { erro } from "../../_lib/pedido";

/**
 * Feed do atualizador automatico.
 *
 * Diferente das outras, esta e GET com o token na URL: quem chama e o atualizador, e
 * ele so sabe buscar um endereco.
 *
 * GET em rota e dinamico por padrao desde a versao 15 do Next - conferido na
 * documentacao desta versao. Se um dia voltar a ser cacheado, a resposta de uma licenca
 * apareceria para outra, e este comentario e o aviso de que essa checagem importa aqui.
 */
/**
 * Pasta publica com o feed do Velopack daquele canal.
 *
 * Caminho fixo por canal, e nao por versao: o atualizador le sempre o mesmo
 * releases.win.json, e publicar e sobrescrever aquele arquivo.
 */
function feedDoCanal(canal: string) {
  const base = process.env.NEXT_PUBLIC_SUPABASE_URL ?? "";

  return `${base}/storage/v1/object/public/aplicativo/canal/${canal}/`;
}

export async function GET(pedido: Request) {
  const url = new URL(pedido.url);
  const token = url.searchParams.get("dispositivo") ?? "";
  const canal = url.searchParams.get("canal") === "beta" ? "beta" : "estavel";

  if (token.length === 0 || token.length > 200) {
    return erro("pedido-invalido", "Identificacao ausente.", 400);
  }

  try {
    const [dono] = await db
      .select({ status: licencas.status })
      .from(ativacoes)
      .innerJoin(licencas, eq(licencas.id, ativacoes.licencaId))
      .where(and(eq(ativacoes.tokenHash, guardavel(token)), isNull(ativacoes.soltaEm)))
      .limit(1);

    if (!dono) {
      return erro("maquina-desconhecida", "Esta maquina nao esta em nenhuma licenca.", 403);
    }

    // Suspensa nao recebe atualizacao. Inadimplente recebe: a cobranca ainda esta
    // sendo tentada, e travar a atualizacao de quem so teve o cartao recusado uma vez
    // cria um problema pior que o que resolve.
    if (dono.status === "suspensa") {
      return erro("licenca-suspensa", "Esta licenca foi cancelada.", 403);
    }

    const [ultima] = await db
      .select()
      .from(versoes)
      .where(eq(versoes.canal, canal))
      .orderBy(desc(versoes.publicadaEm))
      .limit(1);

    if (!ultima) {
      // Sem versao publicada nao e erro: o atualizador entende "nada novo" e segue.
      return NextResponse.json({ ok: true, versao: null });
    }

    return NextResponse.json({
      ok: true,
      versao: ultima.versao,
      /*
       * Onde o atualizador do app procura os pacotes.
       *
       * Vai na resposta, e nao embutido no executavel, porque a versao instalada e
       * justamente a velha: se um dia o balde mudar de endereco, um app que carrega o
       * endereco antigo nunca mais se atualiza - e a unica forma de corrigir seria
       * pedir para todo mundo baixar na mao, que e exatamente o que este recurso veio
       * acabar.
       */
      feed: feedDoCanal(canal),
      canal: ultima.canal,
      arquivo: ultima.arquivo,
      sha256: ultima.sha256,
      tamanhoBytes: ultima.tamanhoBytes,
      notas: ultima.notas,
      publicadaEm: ultima.publicadaEm.toISOString(),
    });
  } catch (falha) {
    console.error("[releases] falhou", falha);

    return erro("erro-interno", "Nao foi possivel consultar as versoes agora.", 500);
  }
}
