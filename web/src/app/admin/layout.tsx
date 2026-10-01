import { TrilhaAdmin } from "@/components/admin/trilha";
import { Navbar } from "@/components/navbar";
import { exigirAdmin } from "@/lib/admin/acesso";
import { quantosAbertos } from "@/lib/suporte/tickets";

export const metadata = { title: "Administracao - PhantomBoost" };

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
  await exigirAdmin();
  const chamadosAbertos = await quantosAbertos();

  return (
    <div className="flex min-h-full flex-col">
      <Navbar area="admin" />

      <div className="mx-auto flex w-full max-w-7xl flex-1 gap-6 px-4 py-6 lg:px-6">
        <aside className="hidden w-52 shrink-0 lg:block">
          <div className="sticky top-[76px]">
            <TrilhaAdmin chamadosAbertos={chamadosAbertos} />
          </div>
        </aside>

        <main className="min-w-0 flex-1">{children}</main>
      </div>
    </div>
  );
}
