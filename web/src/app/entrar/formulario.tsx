"use client";

import { useActionState, useState } from "react";

import { criarConta, entrar, type EstadoDoFormulario } from "./acoes";

/**
 * Entrar e criar conta no mesmo lugar.
 *
 * Quando os provedores sociais forem ligados no Supabase, eles entram como botoes
 * acima do formulario - a estrutura desta tela ja acomoda isso, e por isso o app
 * desktop nunca teve formulario proprio: ele abre esta pagina no navegador e funciona
 * com qualquer forma de entrar que exista aqui.
 */
export function Formulario({ destino }: { destino: string }) {
  const [criando, setCriando] = useState(false);

  const [estado, acao, enviando] = useActionState<EstadoDoFormulario, FormData>(
    criando ? criarConta : entrar,
    undefined,
  );

  return (
    <main className="mx-auto flex min-h-screen max-w-md flex-col justify-center gap-8 p-8">
      <div>
        <h1 className="text-2xl font-semibold">
          {criando ? "Criar conta" : "Entrar"}
        </h1>
        <p className="mt-1 text-sm text-neutral-400">
          {criando
            ? "Use o mesmo e-mail da sua compra."
            : "Entre para acessar sua licenca e o download."}
        </p>
      </div>

      <form action={acao} className="flex flex-col gap-4">
        <input type="hidden" name="destino" value={destino} />

        <label className="flex flex-col gap-1.5">
          <span className="text-xs uppercase tracking-wide text-neutral-400">E-mail</span>
          <input
            name="email"
            type="email"
            required
            autoComplete="email"
            className="rounded-lg border border-neutral-700 bg-neutral-900 px-3 py-2.5 outline-none focus:border-neutral-500"
          />
        </label>

        <label className="flex flex-col gap-1.5">
          <span className="text-xs uppercase tracking-wide text-neutral-400">Senha</span>
          <input
            name="senha"
            type="password"
            required
            minLength={8}
            autoComplete={criando ? "new-password" : "current-password"}
            className="rounded-lg border border-neutral-700 bg-neutral-900 px-3 py-2.5 outline-none focus:border-neutral-500"
          />
        </label>

        {estado?.erro ? (
          <p role="alert" className="text-sm text-red-400">
            {estado.erro}
          </p>
        ) : null}

        <button
          type="submit"
          disabled={enviando}
          className="rounded-lg bg-blue-300 px-4 py-2.5 font-medium text-neutral-950 disabled:opacity-50"
        >
          {enviando ? "Aguarde..." : criando ? "Criar conta" : "Entrar"}
        </button>
      </form>

      <button
        type="button"
        onClick={() => setCriando((v) => !v)}
        className="text-sm text-neutral-400 underline underline-offset-4 hover:text-neutral-200"
      >
        {criando ? "Ja tenho conta" : "Ainda nao tenho conta"}
      </button>
    </main>
  );
}
