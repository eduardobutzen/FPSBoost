import { redirect } from "next/navigation";

import { sair } from "@/app/entrar/acoes";
import { usuarioLogado } from "@/lib/auth/supabase";

/** Area do cliente. Por enquanto so confirma quem entrou; cresce na fase 3. */
export default async function Conta() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta");
  }

  return (
    <main className="mx-auto flex min-h-screen max-w-2xl flex-col justify-center gap-6 p-8">
      <div>
        <h1 className="text-2xl font-semibold">Sua conta</h1>
        <p className="mt-1 text-sm text-neutral-400">{eu.email}</p>
      </div>

      <p className="text-sm text-neutral-400">
        Download, licenca e maquinas aparecem aqui quando a area do cliente ficar pronta.
      </p>

      <form action={sair}>
        <button
          type="submit"
          className="rounded-lg border border-neutral-700 px-4 py-2 text-sm hover:bg-neutral-800"
        >
          Sair
        </button>
      </form>
    </main>
  );
}
