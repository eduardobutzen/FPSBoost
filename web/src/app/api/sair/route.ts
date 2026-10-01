import { NextResponse } from "next/server";

import { clienteDoServidor } from "@/lib/auth/supabase";

/**
 * Sair, por formulario.
 *
 * <p>E um endereco e nao uma acao de servidor porque o menu de perfil vive no
 * cabecalho de <b>todas</b> as telas, inclusive na landing - que e estatica. Importar
 * uma acao de servidor ali dentro tiraria a landing do pre-render e transformaria a
 * pagina de venda numa funcao por visita.</p>
 */
export async function POST(pedido: Request) {
  const supabase = await clienteDoServidor();
  await supabase.auth.signOut();

  return NextResponse.redirect(new URL("/", pedido.url), {
    // 303 e nao 307: depois de um POST, o navegador precisa buscar o destino com GET.
    // Com 307 ele repetiria o POST na pagina inicial.
    status: 303,
  });
}
