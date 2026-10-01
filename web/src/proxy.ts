import { createServerClient } from "@supabase/ssr";
import { NextResponse, type NextRequest } from "next/server";

import { paraLogin } from "@/lib/auth/destino";

/**
 * Renova a sessao e barra quem nao esta logado, antes de qualquer tela renderizar.
 *
 * <p>Existe por dois motivos concretos.</p>
 *
 * <p>O primeiro e a renovacao. O cliente do Supabase renova o token quando ele esta
 * perto de vencer, mas para isso precisa <b>gravar</b> o cookie novo - e componente de
 * servidor nao pode escrever cookie. O resultado silencioso era: a renovacao acontecia,
 * o cookie era descartado, e o cliente caia para a tela de login quando o token vencia,
 * mesmo tendo acabado de usar o site. Aqui a escrita e permitida.</p>
 *
 * <p>O segundo e o destino. A checagem de sessao no layout nao sabe qual pagina foi
 * pedida, entao mandava todo mundo para <code>?destino=/conta</code>. Aqui o caminho
 * esta na mao antes de a rota existir.</p>
 *
 * <p>Em Next 16 este arquivo se chama <code>proxy</code>: o nome
 * <code>middleware</code> foi descontinuado na versao 16 e o antigo nao e mais lido.</p>
 */
export async function proxy(pedido: NextRequest) {
  let resposta = NextResponse.next({ request: pedido });

  const supabase = createServerClient(
    process.env.NEXT_PUBLIC_SUPABASE_URL!,
    process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!,
    {
      cookies: {
        getAll: () => pedido.cookies.getAll(),
        setAll: (novos) => {
          // Grava nos dois lados: no pedido para que a pagina logo adiante ja leia o
          // cookie novo, e na resposta para que o navegador guarde. Esquecer um dos
          // dois faz a renovacao valer so por uma requisicao.
          for (const { name, value } of novos) {
            pedido.cookies.set(name, value);
          }

          resposta = NextResponse.next({ request: pedido });

          for (const { name, value, options } of novos) {
            resposta.cookies.set(name, value, options);
          }
        },
      },
    },
  );

  // getUser e nao getSession: e a chamada que fala com o servidor de autenticacao e,
  // de quebra, dispara a renovacao. getSession so le o cookie, que e o que o navegador
  // mandou.
  const { data } = await supabase.auth.getUser();

  /*
   * So /conta redireciona. /admin cai no notFound do layout de proposito: mandar para
   * o login confirmaria para qualquer visitante anonimo que existe um painel ali.
   * Entrando no matcher mesmo assim, a sessao do administrador continua sendo renovada.
   */
  if (!data.user && pedido.nextUrl.pathname.startsWith("/conta")) {
    return NextResponse.redirect(
      new URL(paraLogin(pedido.nextUrl.pathname, pedido.nextUrl.search), pedido.url),
    );
  }

  return resposta;
}

/**
 * So onde ha sessao em jogo.
 *
 * Sem `matcher` isto rodaria em toda requisicao - inclusive na landing, que hoje e
 * estatica e nao custa nada. Uma chamada ao Supabase por visita transformaria a pagina
 * de venda em funcao de servidor por causa de uma checagem que ela nao usa.
 */
export const config = {
  matcher: ["/conta/:path*", "/admin/:path*", "/app/:path*"],
};
