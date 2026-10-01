import Link from "next/link";

import { Marca } from "@/components/marca";

import { UsuarioNaBarra } from "./usuario";

/**
 * A barra das paginas publicas: landing e compra.
 *
 * <p>Diferente da barra do painel de proposito. Aqui a pessoa esta decidindo, e os
 * links levam as partes do argumento - o que o programa faz, em que jogos, quanto
 * custa, se toma ban. No painel ela ja decidiu, e o que importa e falar com o suporte
 * e renovar.</p>
 *
 * <p>Tentei uma barra so para o site inteiro e ficou errada nos dois lugares: a
 * landing perdeu a navegacao das secoes, e o painel ganhou ancoras que nao levam a
 * nada de dentro dele.</p>
 */

const SECOES = [
  { href: "/#recursos", texto: "Recursos" },
  { href: "/#jogos", texto: "Jogos" },
  { href: "/#planos", texto: "Planos" },
  { href: "/#perguntas", texto: "Perguntas" },
];

export function NavbarDoSite() {
  return (
    <header className="sticky top-0 z-50 border-b border-borda-suave bg-fundo/85 backdrop-blur-md">
      <div className="mx-auto flex h-14 w-full max-w-6xl items-center gap-6 px-5">
        <Marca />

        <nav className="hidden flex-1 items-center gap-1 md:flex">
          {SECOES.map((s) => (
            <Link
              key={s.href}
              href={s.href}
              className="rounded-md px-3 py-1.5 text-sm text-texto-suave transition-colors hover:bg-superficie hover:text-texto"
            >
              {s.texto}
            </Link>
          ))}
        </nav>

        {/*
          O canto direito e o mesmo das duas barras: quem esta logado ve a propria
          foto, quem nao esta ve como entrar.
        */}
        <div className="ml-auto flex items-center gap-2 md:ml-0">
          <UsuarioNaBarra />
        </div>
      </div>
    </header>
  );
}
