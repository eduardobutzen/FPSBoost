import { NextResponse } from "next/server";

import { usuarioLogado } from "@/lib/auth/supabase";

/**
 * Quem esta logado, em quatro campos.
 *
 * <p>Existe para a landing. Ela e pre-renderizada: chamar <code>usuarioLogado</code>
 * dentro dela a transformaria numa funcao por visita, somando uma ida ao servidor de
 * autenticacao e uma consulta ao banco - que fica em outro continente - na pagina que
 * mais precisa abrir rapido, e para a maioria das visitas, que nem tem sessao.</p>
 *
 * <p>As telas de /conta e /admin ja sao dinamicas e ja carregam o usuario; elas
 * recebem os dados prontos e nao passam por aqui.</p>
 */
export async function GET() {
  const eu = await usuarioLogado();

  if (!eu) {
    return NextResponse.json({ logado: false });
  }

  return NextResponse.json({
    logado: true,
    nome: eu.nome ?? eu.email.split("@")[0],
    email: eu.email,
    avatarUrl: eu.avatarUrl,
    admin: eu.papel === "admin",
  });
}
