import Link from "next/link";
import { notFound, redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  Botao,
  Cabecalho,
  Painel,
  SeloChamado,
  dataLonga,
} from "@/components/painel/pecas";
import { Chat } from "@/components/suporte/chat";
import { usuarioLogado } from "@/lib/auth/supabase";
import { NOME_DO_ASSUNTO } from "@/lib/suporte/assuntos";
import { conversa } from "@/lib/suporte/tickets";

import { fecharChamado } from "../acoes";

export const metadata = { title: "Chamado - PhantomBoost" };

export default async function Chamado({ params }: PageProps<"/conta/suporte/[id]">) {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/suporte");
  }

  const { id } = await params;

  // usuarioId preenchido: se o chamado nao e dele, nao existe. A tela nao precisa
  // conferir nada depois disto.
  const c = await conversa(id, eu.usuarioId);

  if (!c) {
    notFound();
  }

  return (
    <div className="flex flex-col gap-6">
      <div>
        <Link
          href="/conta/suporte"
          className="inline-flex items-center gap-1.5 text-xs text-texto-suave transition-colors hover:text-texto"
        >
          <Icone nome="seta" className="size-3.5 rotate-180" />
          Suporte
        </Link>
      </div>

      <Cabecalho
        titulo={c.titulo}
        sub={`${NOME_DO_ASSUNTO[c.assunto]} · aberto em ${dataLonga(c.criadoEm)}`}
        acao={
          <div className="flex items-center gap-3">
            <SeloChamado status={c.status} />

            {c.status !== "resolvido" ? (
              <form action={fecharChamado}>
                <input type="hidden" name="ticket" value={c.id} />
                <Botao aparencia="secundario" className="px-3.5 py-2 text-xs">
                  Marcar como resolvido
                </Botao>
              </form>
            ) : null}
          </div>
        }
      />

      {c.assunto === "hardware" && c.licenca ? (
        <Painel className="flex flex-wrap items-center justify-between gap-3 p-4 text-sm">
          <span className="text-texto-suave">
            Sua licenca <code className="font-mono text-texto">{c.licenca.numero}</code> vale
            para {c.licenca.maxMaquinas}{" "}
            {c.licenca.maxMaquinas === 1 ? "computador" : "computadores"}.
          </span>
          <Link href="/conta/computador" className="text-xs text-acento hover:text-acento/80">
            Ver meu computador
          </Link>
        </Painel>
      ) : null}

      <Chat
        ticketId={c.id}
        souAdmin={false}
        fechado={c.status === "resolvido"}
        iniciais={c.mensagens.map((m) => ({
          id: m.id,
          corpo: m.corpo,
          deAdmin: m.deAdmin,
          autor: m.autor,
          criadaEm: m.criadaEm.toISOString(),
        }))}
      />
    </div>
  );
}
