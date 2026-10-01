import Link from "next/link";

import { Icone } from "@/components/painel/icones";
import {
  Cabecalho,
  Painel,
  Selo,
  SeloChamado,
  Vazio,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import { NOME_DO_ASSUNTO } from "@/lib/suporte/assuntos";
import { filaDeTickets } from "@/lib/suporte/tickets";

export default async function Tickets({ searchParams }: PageProps<"/admin/tickets">) {
  await exigirAdmin();

  const { todos } = await searchParams;
  const incluirResolvidos = todos === "1";
  const fila = await filaDeTickets(incluirResolvidos);

  const esperando = fila.filter((t) => t.status === "aberto").length;

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Chamados"
        sub={
          esperando > 0
            ? `${esperando} ${esperando === 1 ? "chamado espera" : "chamados esperam"} resposta.`
            : "Nenhum chamado esperando resposta."
        }
        acao={
          <Link
            href={incluirResolvidos ? "/admin/tickets" : "/admin/tickets?todos=1"}
            className="rounded-lg border border-borda px-3.5 py-2 text-xs transition-colors hover:bg-superficie-2"
          >
            {incluirResolvidos ? "Esconder resolvidos" : "Mostrar resolvidos"}
          </Link>
        }
      />

      {fila.length === 0 ? (
        <Vazio icone="registro" titulo="Nenhum chamado na fila">
          Quando um cliente abrir um chamado, ele aparece aqui — e o mais antigo sem
          resposta fica no topo.
        </Vazio>
      ) : (
        <Painel className="divide-y divide-borda-suave">
          {fila.map((t) => (
            <Link
              key={t.id}
              href={`/admin/tickets/${t.id}`}
              className="flex items-center gap-4 px-5 py-4 transition-colors hover:bg-superficie-2/50"
            >
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="truncate text-sm font-medium">{t.titulo}</span>
                  <SeloChamado status={t.status} paraAdmin />
                  {t.assunto === "hardware" ? <Selo tom="neutro">hardware</Selo> : null}
                </div>

                <p className="mt-0.5 truncate text-xs text-texto-suave">
                  {t.cliente}
                  {t.numero ? ` · ${t.numero}` : " · sem licenca"} ·{" "}
                  {NOME_DO_ASSUNTO[t.assunto]} · {t.mensagens}{" "}
                  {t.mensagens === 1 ? "mensagem" : "mensagens"}
                </p>
              </div>

              {/*
                O tempo de espera e o numero que decide o que abrir primeiro, entao
                fica grande e a direita, onde o olho cai depois de ler o titulo.
              */}
              <span className="shrink-0 text-xs text-texto-suave">
                {haQuantoTempo(t.atualizadoEm)}
              </span>

              <Icone nome="seta" className="size-4 shrink-0 text-texto-suave/50" />
            </Link>
          ))}
        </Painel>
      )}
    </div>
  );
}
