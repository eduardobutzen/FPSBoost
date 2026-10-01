import { NextResponse } from "next/server";

import { perfilDoDispositivo } from "@/lib/license/servico";

import { erro, lerDispositivo } from "../_lib/pedido";

/**
 * O perfil de quem esta usando o app.
 *
 * <p>O app mostra o nome e a foto que o cliente escolheu no site. Sem isto, a janela
 * nao tem como saber quem esta do outro lado: ela nunca viu um e-mail nem uma senha -
 * a autorizacao inteira acontece pelo navegador.</p>
 */
export async function POST(pedido: Request) {
  const lido = await lerDispositivo(pedido);

  if (!lido.ok) {
    return lido.resposta;
  }

  try {
    const perfil = await perfilDoDispositivo(
      lido.dados.tokenDispositivo,
      lido.dados.impressaoDigital,
    );

    if (!perfil) {
      return erro("dispositivo-invalido", "Este computador nao esta autorizado.", 401);
    }

    return NextResponse.json({ ok: true, ...perfil });
  } catch (falha) {
    console.error("[perfil] falhou", falha);

    // Perfil e enfeite: se falhar, o app segue com a inicial do nome que ja tem. Nao
    // e motivo para tirar ninguem de dentro do programa.
    return erro("erro-interno", "Nao foi possivel ler o perfil agora.", 500);
  }
}
