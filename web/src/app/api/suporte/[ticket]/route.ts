import { NextResponse } from "next/server";

import { usuarioLogado } from "@/lib/auth/supabase";
import { ehDono, listarMensagens, responder } from "@/lib/suporte/tickets";

/**
 * O endereco que o chat usa.
 *
 * <p>GET traz o que chegou depois de uma mensagem; POST manda a proxima. Os dois lados
 * - cliente e administrador - usam este mesmo endereco, e a diferenca esta so em quem
 * pode ler o que: administrador abre qualquer chamado, cliente so o dele.</p>
 *
 * <p>E consulta periodica, nao conexao aberta. Uma conexao de verdade (WebSocket ou
 * SSE) obrigaria a segurar uma funcao de servidor viva por conversa, que na Vercel e
 * cobrado por tempo e e cortado no limite de duracao. Tres segundos de intervalo sao
 * imperceptiveis numa conversa de suporte e custam uma consulta indexada que quase
 * sempre devolve zero linha.</p>
 */

async function permitido(ticketId: string) {
  const eu = await usuarioLogado();

  if (!eu) {
    return null;
  }

  if (eu.papel === "admin") {
    return { eu, admin: true as const };
  }

  return (await ehDono(ticketId, eu.usuarioId)) ? { eu, admin: false as const } : null;
}

export async function GET(
  pedido: Request,
  { params }: { params: Promise<{ ticket: string }> },
) {
  const { ticket } = await params;
  const quem = await permitido(ticket);

  if (!quem) {
    // 404 e nao 403: quem nao e dono nao precisa saber que o chamado existe.
    return NextResponse.json({ erro: "nao-encontrado" }, { status: 404 });
  }

  const depois = new URL(pedido.url).searchParams.get("depois") ?? undefined;

  return NextResponse.json({ mensagens: await listarMensagens(ticket, depois || undefined) });
}

export async function POST(
  pedido: Request,
  { params }: { params: Promise<{ ticket: string }> },
) {
  const { ticket } = await params;
  const quem = await permitido(ticket);

  if (!quem) {
    return NextResponse.json({ erro: "nao-encontrado" }, { status: 404 });
  }

  const corpo = await pedido.json().catch(() => null);

  const deu = await responder(ticket, quem.eu.usuarioId, quem.admin, corpo?.corpo);

  if (!deu) {
    return NextResponse.json({ erro: "vazio" }, { status: 400 });
  }

  // Devolve o que entrou junto com a resposta: sem isso a tela de quem escreveu
  // esperaria ate tres segundos para ver a propria mensagem aparecer.
  return NextResponse.json({ mensagens: await listarMensagens(ticket, corpo?.depois || undefined) });
}
