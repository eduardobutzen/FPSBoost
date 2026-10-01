import Link from "next/link";
import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  Cabecalho,
  Painel,
  Secao,
  SeloChamado,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { NOME_DO_ASSUNTO } from "@/lib/suporte/assuntos";
import { ticketsDoCliente } from "@/lib/suporte/tickets";

import { FormularioDeChamado } from "./formulario";

export const metadata = { title: "Suporte - PhantomBoost" };

export default async function Suporte() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/suporte");
  }

  const lista = await ticketsDoCliente(eu.usuarioId);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Suporte"
        sub="Abra um chamado e acompanhe a resposta aqui mesmo."
      />

      {lista.length > 0 ? (
        <div className="flex flex-col gap-3">
          <Secao>Seus chamados</Secao>

          <Painel className="divide-y divide-borda-suave">
            {lista.map((t) => (
              <Link
                key={t.id}
                href={`/conta/suporte/${t.id}`}
                className="flex items-center gap-4 px-5 py-4 transition-colors hover:bg-superficie-2/50"
              >
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="truncate text-sm font-medium">{t.titulo}</span>
                    <SeloChamado status={t.status} />
                  </div>
                  <p className="mt-0.5 text-xs text-texto-suave">
                    {NOME_DO_ASSUNTO[t.assunto]} · {t.mensagens}{" "}
                    {t.mensagens === 1 ? "mensagem" : "mensagens"} · {haQuantoTempo(t.atualizadoEm)}
                  </p>
                </div>

                <Icone nome="seta" className="size-4 shrink-0 text-texto-suave/50" />
              </Link>
            ))}
          </Painel>
        </div>
      ) : null}

      <div className="flex flex-col gap-3">
        <Secao>{lista.length > 0 ? "Abrir outro" : "Abrir um chamado"}</Secao>
        <FormularioDeChamado />
      </div>
    </div>
  );
}
