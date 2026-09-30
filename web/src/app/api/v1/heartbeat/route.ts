import { NextResponse } from "next/server";

import { revalidar } from "@/lib/license/servico";

import { erro, lerDispositivo } from "../_lib/pedido";

/**
 * Revalidacao diaria, em segundo plano.
 *
 * E aqui que cancelamento e estorno passam a valer: o token em circulacao continua
 * funcionando ate vencer, e a renovacao e negada. Essa e a janela de ate sete dias que
 * o plano assume de proposito, em troca de o app nao cair por oscilacao de conexao.
 */
export async function POST(pedido: Request) {
  const lido = await lerDispositivo(pedido);

  if (!lido.ok) {
    return lido.resposta;
  }

  try {
    const r = await revalidar(lido.dados.tokenDispositivo, lido.dados.impressaoDigital);

    return r.ok ? NextResponse.json(r) : erro(r.codigo, r.mensagem, r.http);
  } catch (falha) {
    console.error("[heartbeat] falhou", falha);

    // O app trata 500 como "tente depois" e segue com o token atual. Derrubar o
    // cliente porque o servidor teve um problema seria punir quem pagou.
    return erro("erro-interno", "Nao foi possivel revalidar agora.", 500);
  }
}
