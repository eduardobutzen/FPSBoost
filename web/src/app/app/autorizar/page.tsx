import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";

import { autorizarMaquina } from "./acoes";

/**
 * "O PhantonBoost quer usar sua licenca neste computador."
 *
 * E a unica tela do fluxo que o cliente ve no navegador. Ela existe para que a
 * autorizacao seja um ato consciente: sem ela, qualquer programa que abrisse a URL
 * certa ativaria uma maquina em nome de quem estivesse logado.
 */
export default async function Autorizar({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | undefined>>;
}) {
  const p = await searchParams;

  const porta = Number(p.porta);
  const desafio = p.desafio ?? "";
  const maquina = p.maquina ?? "";
  const estado = p.estado ?? "";
  const apelido = p.apelido ?? "";

  const pedidoValido =
    Number.isInteger(porta) &&
    porta >= 1024 &&
    porta <= 65535 &&
    desafio.length > 0 &&
    /^[0-9a-f]{32}$/.test(maquina) &&
    estado.length > 0;

  if (!pedidoValido) {
    return (
      <Moldura titulo="Pedido invalido">
        <p className="text-sm text-neutral-400">
          Este link nao veio do PhantonBoost, ou expirou. Abra o app e tente de novo.
        </p>
      </Moldura>
    );
  }

  const eu = await usuarioLogado();

  if (!eu) {
    // Volta para ca depois de entrar, com todos os parametros intactos.
    const aqui = new URLSearchParams({
      porta: String(porta),
      desafio,
      maquina,
      estado,
      ...(apelido ? { apelido } : {}),
    });

    redirect(`/entrar?destino=${encodeURIComponent(`/app/autorizar?${aqui}`)}`);
  }

  return (
    <Moldura titulo="Autorizar este computador">
      <p className="text-sm text-neutral-400">
        O PhantonBoost quer usar a licenca de <strong className="text-neutral-200">{eu.email}</strong>{" "}
        neste computador.
      </p>

      <dl className="mt-6 flex flex-col gap-2 rounded-lg border border-neutral-800 bg-neutral-900/60 p-4 text-sm">
        <div className="flex justify-between gap-4">
          <dt className="text-neutral-400">Computador</dt>
          <dd className="truncate">{apelido || "sem nome"}</dd>
        </div>
        <div className="flex justify-between gap-4">
          <dt className="text-neutral-400">Identificacao</dt>
          {/* Os oito primeiros bastam para o cliente comparar com o que o app mostra,
              e nao expoem a impressao digital inteira numa tela que pode ser filmada. */}
          <dd className="font-mono text-xs text-neutral-400">{maquina.slice(0, 8)}...</dd>
        </div>
      </dl>

      <form action={autorizarMaquina} className="mt-6 flex flex-col gap-3">
        <input type="hidden" name="porta" value={porta} />
        <input type="hidden" name="desafio" value={desafio} />
        <input type="hidden" name="maquina" value={maquina} />
        <input type="hidden" name="estado" value={estado} />
        <input type="hidden" name="apelido" value={apelido} />

        <button
          type="submit"
          className="rounded-lg bg-blue-300 px-4 py-2.5 font-medium text-neutral-950"
        >
          Autorizar
        </button>
      </form>

      <p className="mt-4 text-xs text-neutral-500">
        Se voce nao abriu o PhantonBoost agora, feche esta pagina.
      </p>
    </Moldura>
  );
}

function Moldura({ titulo, children }: { titulo: string; children: React.ReactNode }) {
  return (
    <main className="mx-auto flex min-h-screen max-w-md flex-col justify-center p-8">
      <h1 className="text-2xl font-semibold">{titulo}</h1>
      <div className="mt-2">{children}</div>
    </main>
  );
}
