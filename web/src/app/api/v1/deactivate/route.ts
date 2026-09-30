import { NextResponse } from "next/server";

import { soltar } from "@/lib/license/servico";

import { erro, lerDispositivo } from "../_lib/pedido";

/** Solta esta maquina e libera a vaga. Sem isso, trocar de PC vira chamado. */
export async function POST(pedido: Request) {
  const lido = await lerDispositivo(pedido);

  if (!lido.ok) {
    return lido.resposta;
  }

  try {
    const r = await soltar(lido.dados.tokenDispositivo, lido.dados.impressaoDigital);

    return r.ok ? NextResponse.json(r) : erro(r.codigo, r.mensagem, r.http);
  } catch (falha) {
    console.error("[deactivate] falhou", falha);

    return erro("erro-interno", "Nao foi possivel soltar a maquina agora.", 500);
  }
}
