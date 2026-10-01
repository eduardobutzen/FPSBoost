import Link from "next/link";

import { Marca } from "@/components/marca";
import { usuarioLogado } from "@/lib/auth/supabase";

import { MenuDoPerfil, type QuemSou } from "./menu-do-perfil";
import { UsuarioNaBarra } from "./usuario";

/**
 * A barra de cima, uma so para o site inteiro.
 *
 * <p>Antes eram tres - uma na landing, uma na area do cliente, uma na administracao -
 * e as tres ja divergiam em altura, espacamento e no que mostravam. A unica diferenca
 * que faz sentido e quem esta olhando: visitante ve "Entrar" e "Assinar", cliente ve a
 * propria foto.</p>
 *
 * <p>Nao ha botao "Site": a logo leva para a pagina inicial, que e o que todo mundo ja
 * tenta primeiro.</p>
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

const SECOES = [
  { href: "/#recursos", texto: "Recursos" },
  { href: "/#jogos", texto: "Jogos" },
  { href: "/#planos", texto: "Planos" },
  { href: "/#perguntas", texto: "Perguntas" },
];

export async function Navbar({
  /** Marca a area em que se esta. A landing nao passa nada. */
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
      <div className="mx-auto flex h-14 w-full max-w-7xl items-center gap-5 px-4 lg:px-6">
        <Marca />

        {area ? (
          <span className="hidden text-sm text-texto-suave sm:block">
            {area === "admin" ? (
              <span className="rounded-md bg-atencao/15 px-2 py-0.5 text-xs font-medium text-atencao">
                Administracao
              </span>
            ) : (
              "Sua conta"
            )}
          </span>
        ) : (
          <nav className="hidden items-center gap-1 md:flex">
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
        )}

        <div className="ml-auto flex items-center gap-2">
          {area ? eu ? <MenuDoPerfil eu={eu} /> : null : <UsuarioNaBarra />}
        </div>
      </div>
    </header>
  );
}
