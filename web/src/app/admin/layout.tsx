import Link from "next/link";

import { sair } from "@/app/entrar/acoes";
import { TrilhaAdmin } from "@/components/admin/trilha";
import { Icone } from "@/components/painel/icones";
import { Botao, Selo } from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";

export const metadata = { title: "Administracao - PhantonBoost" };

/**
 * O quadro do painel de administracao.
 *
 * <p>A checagem de papel mora aqui, e so aqui, para as telas. Tela nova dentro de
 * /admin nasce fechada.</p>
 *
 * <p>Isso <b>nao</b> cobre as acoes de servidor: uma funcao <code>"use server"</code>
 * e um endereco que qualquer um pode chamar sem nunca abrir a pagina que a contem.
 * Cada acao em <code>acoes.ts</code> chama <code>exigirAdmin</code> de novo.</p>
 */
export default async function LayoutAdmin({ children }: LayoutProps<"/admin">) {
  const eu = await exigirAdmin();

  return (
    <div className="flex min-h-full flex-col">
      <header className="sticky top-0 z-40 border-b border-borda-suave bg-fundo/85 backdrop-blur-md">
        <div className="mx-auto flex h-14 w-full max-w-7xl items-center gap-4 px-4 lg:px-6">
          <Link href="/admin" className="flex shrink-0 items-center gap-2.5">
            <span className="grid size-7 place-items-center rounded-md bg-acento text-sm font-bold text-acento-escuro">
              P
            </span>
            <span className="font-semibold tracking-tight">PhantonBoost</span>
          </Link>

          {/*
            O selo nao e enfeite. As duas areas tem a mesma cara, e quem administra e
            cliente tambem: sem uma marca clara, suspender uma licenca achando que se
            esta na propria conta e erro de um clique.
          */}
          <Selo tom="atencao">
            <Icone nome="escudo" className="size-3" />
            Administracao
          </Selo>

          <div className="ml-auto flex items-center gap-3">
            <Link
              href="/conta"
              className="hidden rounded-md px-3 py-1.5 text-sm text-texto-suave transition-colors hover:bg-superficie hover:text-texto sm:block"
            >
              Minha conta
            </Link>

            <div className="flex items-center gap-2.5 rounded-lg border border-borda-suave bg-superficie py-1 pl-1 pr-2.5">
              <span className="grid size-7 place-items-center rounded-md bg-superficie-2 text-xs font-semibold text-texto-suave">
                {(eu.nome ?? eu.email).trim().charAt(0).toUpperCase() || "?"}
              </span>

              <span className="hidden max-w-[12rem] truncate text-xs font-medium sm:block">
                {eu.email}
              </span>

              <form action={sair} className="flex">
                <Botao
                  aparencia="fantasma"
                  className="px-1.5 py-1"
                  title="Sair da conta"
                  aria-label="Sair da conta"
                >
                  <Icone nome="sair" className="size-4" />
                </Botao>
              </form>
            </div>
          </div>
        </div>
      </header>

      <div className="mx-auto flex w-full max-w-7xl flex-1 gap-6 px-4 py-6 lg:px-6">
        <aside className="hidden w-52 shrink-0 lg:block">
          <div className="sticky top-[76px]">
            <TrilhaAdmin />
          </div>
        </aside>

        <main className="min-w-0 flex-1">{children}</main>
      </div>
    </div>
  );
}
