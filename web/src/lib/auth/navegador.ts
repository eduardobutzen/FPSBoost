"use client";

import { createBrowserClient } from "@supabase/ssr";

/**
 * O cliente de autenticacao que roda no navegador.
 *
 * <p>Precisa existir para duas coisas que so acontecem do lado de ca: vincular o
 * Discord, que redireciona a janela, e o segundo fator, cujo codigo QR e gerado pela
 * biblioteca e nunca deve passar pelo nosso servidor.</p>
 *
 * <p>Usa a chave anonima, que e publica por desenho - quem manda no que ela pode
 * fazer e a sessao do usuario, nao o segredo da chave.</p>
 */
export function clienteDoNavegador() {
  return createBrowserClient(
    process.env.NEXT_PUBLIC_SUPABASE_URL!,
    process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!,
  );
}
