import { NextResponse } from "next/server";

import { trocarAutorizacao } from "@/lib/license/servico";

import { erro, lerTroca } from "../../_lib/pedido";

/**
 * Troca o codigo que veio do navegador pelo acesso desta maquina.
 *
 * Chamada uma unica vez por maquina, logo depois de o cliente autorizar no site. A
 * partir daqui o app se vira sozinho com o token do dispositivo.
 */
export async function POST(pedido: Request) {
  const lido = await lerTroca(pedido);

  if (!lido.ok) {
    return lido.resposta;
  }

  try {
    const r = await trocarAutorizacao(
      lido.dados.codigo, lido.dados.verificador, lido.dados.impressaoDigital);

    return r.ok ? NextResponse.json(r) : erro(r.codigo, r.mensagem, r.http);
  } catch (falha) {
    console.error("[trocar] falhou", falha);

    return erro("erro-interno", "Nao foi possivel concluir agora. Tente em alguns minutos.", 500);
  }
}
