import Link from "next/link";

import { Marca } from "@/components/marca";
import { Icone } from "@/components/painel/icones";
import { usuarioLogado } from "@/lib/auth/supabase";

import { MenuDoPerfil, type QuemSou } from "./menu-do-perfil";
import { UsuarioNaBarra } from "./usuario";

/**
 * A barra de cima, uma so para o site inteiro.
 *
 * <p>Antes eram tres - uma na landing, uma na area do cliente, uma na administracao -
 * e as tres ja divergiam em altura, espacamento e no que mostravam. A unica diferenca
 * que faz sentido e quem esta olhando: visitante ve "Entrar" e "Criar conta", cliente
 * ve a propria foto.</p>
 *
 * <p>No meio ficam as duas coisas que alguem pode querer de qualquer tela: falar com
 * o suporte e comprar. Nao ha botao "Site" nem rotulo dizendo onde se esta - a logo
 * leva para a pagina inicial e a propria tela diz o resto.</p>
 */

/** O e-mail serve de nome enquanto ninguem preencheu um. */
function aoVivo(eu: Awaited<ReturnType<typeof usuarioLogado>>): QuemSou | null {
  return eu
    ? {
        nome: eu.nome ?? eu.email.split("@")[0],
        email: eu.email,
        avatarUrl: eu.avatarUrl,
        admin: eu.papel === "admin",
      }
    : null;
}

export async function Navbar({
  /** Area logada: o usuario ja foi carregado pelo layout e vem resolvido daqui. */
  area,
}: {
  area?: "conta" | "admin";
}) {
  /*
   * So as areas logadas perguntam no servidor. Na landing, quem pergunta e o
   * navegador depois de a pagina chegar - ver `usuario.tsx`.
   */
  const eu: QuemSou | null = area ? aoVivo(await usuarioLogado()) : null;

  return (
    <header className="sticky top-0 z-50 border-b border-borda-suave bg-fundo/85 backdrop-blur-md">
      {/*
        Centrado de verdade so a partir de `md`: ali o grupo e posicionado pela tela,
        e nao entre a logo e o canto direito - com flex puro ele andaria para os lados
        conforme o nome do usuario fosse maior ou menor.

        Abaixo disso ele volta para o fluxo normal. Centrado em tela estreita, o
        "Comprar" passava por cima do "Criar conta": o posicionamento absoluto nao
        sabe a largura do que esta a direita.
      */}
      <div className="relative mx-auto flex h-14 w-full max-w-7xl items-center gap-3 px-4 lg:px-6">
        <Marca />

        <nav className="flex items-center gap-1.5 md:absolute md:left-1/2 md:-translate-x-1/2">
          <Link
            href="/conta/suporte"
            aria-label="Suporte"
            className="inline-flex items-center gap-2 rounded-lg px-2.5 py-1.5 text-sm text-texto-suave transition-colors hover:bg-superficie hover:text-texto sm:px-3"
          >
            <Icone nome="registro" className="size-4" />
            {/* No celular fica so o icone: o rotulo e o que nao cabe. */}
            <span className="hidden sm:inline">Suporte</span>
          </Link>

          <Link
            href="/comprar"
            className="inline-flex items-center gap-2 rounded-lg bg-acento px-3.5 py-1.5 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
          >
            Comprar
          </Link>
        </nav>

        <div className="ml-auto flex items-center gap-2">
          {area ? eu ? <MenuDoPerfil eu={eu} /> : null : <UsuarioNaBarra />}
        </div>
      </div>
    </header>
  );
}
