import { NextResponse } from "next/server";

/**
 * O que as rotas de licenca tem em comum.
 *
 * O app trata a resposta pelo <b>codigo</b>, nunca pelo texto: mensagem muda com
 * revisao de redacao e com traducao, e logica presa a texto quebra em silencio na
 * primeira correcao de portugues. O texto vai junto so para a tela poder mostrar algo
 * util sem o app precisar conhecer cada caso.
 */

export function erro(codigo: string, mensagem: string, http: number): NextResponse {
  return NextResponse.json({ ok: false, codigo, mensagem }, { status: http });
}

export type Lido<T> = { ok: true; dados: T } | { ok: false; resposta: NextResponse };

/** Impressao digital: 32 hexadecimais, o que o app produz. */
const MAQUINA = /^[0-9a-f]{32}$/;

/**
 * Os limites de tamanho nao sao decoracao: sem eles um campo de megabytes chega ate o
 * banco e a consulta que compara segredo passa a varrer lixo.
 */
function texto(valor: unknown, max: number): string | null {
  return typeof valor === "string" && valor.length > 0 && valor.length <= max ? valor : null;
}

export interface Troca {
  codigo: string;
  verificador: string;
  impressaoDigital: string;
}

export async function lerTroca(pedido: Request): Promise<Lido<Troca>> {
  const cru = await json(pedido);

  if (!cru.ok) {
    return cru;
  }

  const d = cru.dados as Partial<Troca>;

  const codigo = texto(d.codigo, 200);
  const verificador = texto(d.verificador, 200);
  const impressaoDigital = texto(d.impressaoDigital, 32);

  if (!codigo || !verificador || !impressaoDigital || !MAQUINA.test(impressaoDigital)) {
    return { ok: false, resposta: erro("pedido-invalido", "Pedido incompleto.", 400) };
  }

  return { ok: true, dados: { codigo, verificador, impressaoDigital } };
}

export interface Dispositivo {
  tokenDispositivo: string;
  impressaoDigital: string;
}

export async function lerDispositivo(pedido: Request): Promise<Lido<Dispositivo>> {
  const cru = await json(pedido);

  if (!cru.ok) {
    return cru;
  }

  const d = cru.dados as Partial<Dispositivo>;

  const tokenDispositivo = texto(d.tokenDispositivo, 200);
  const impressaoDigital = texto(d.impressaoDigital, 32);

  if (!tokenDispositivo || !impressaoDigital || !MAQUINA.test(impressaoDigital)) {
    return { ok: false, resposta: erro("pedido-invalido", "Pedido incompleto.", 400) };
  }

  return { ok: true, dados: { tokenDispositivo, impressaoDigital } };
}

async function json(pedido: Request): Promise<Lido<unknown>> {
  try {
    return { ok: true, dados: await pedido.json() };
  } catch {
    return {
      ok: false,
      resposta: erro("corpo-invalido", "O corpo do pedido nao e JSON valido.", 400),
    };
  }
}
