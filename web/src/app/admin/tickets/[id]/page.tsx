import Link from "next/link";
import { notFound } from "next/navigation";

import { mudarChamado, resetarHardware, soltarDoChamado } from "@/app/admin/acoes";
import { Icone } from "@/components/painel/icones";
import {
  Botao,
  Cabecalho,
  Painel,
  Rotulo,
  Secao,
  Selo,
  SeloChamado,
  dataEHora,
  dataLonga,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { Chat } from "@/components/suporte/chat";
import { exigirAdmin } from "@/lib/admin/acesso";
import { fichaDoCliente } from "@/lib/admin/clientes";
import { NOME_DO_ASSUNTO } from "@/lib/suporte/assuntos";
import { conversa } from "@/lib/suporte/tickets";

export default async function Chamado({ params }: PageProps<"/admin/tickets/[id]">) {
  await exigirAdmin();

  const { id } = await params;

  // null como dono: administrador abre qualquer chamado.
  const c = await conversa(id, null);

  if (!c) {
    notFound();
  }

  // A ficha vem junto porque a pergunta seguinte a "o que aconteceu" e sempre "quem e
  // essa pessoa e o que ela tem" - e procurar isso noutra aba e onde o atendimento
  // perde tempo.
  const ficha = await fichaDoCliente(c.cliente.id);

  return (
    <div className="flex flex-col gap-6">
      <div>
        <Link
          href="/admin/tickets"
          className="inline-flex items-center gap-1.5 text-xs text-texto-suave transition-colors hover:text-texto"
        >
          <Icone nome="seta" className="size-3.5 rotate-180" />
          Chamados
        </Link>
      </div>

      <Cabecalho
        titulo={c.titulo}
        sub={`${NOME_DO_ASSUNTO[c.assunto]} · aberto em ${dataLonga(c.criadoEm)}`}
        acao={
          <div className="flex items-center gap-3">
            <SeloChamado status={c.status} paraAdmin />

            <form action={mudarChamado}>
              <input type="hidden" name="ticket" value={c.id} />
              <input
                type="hidden"
                name="status"
                value={c.status === "resolvido" ? "aberto" : "resolvido"}
              />
              <Botao aparencia="secundario" className="px-3.5 py-2 text-xs">
                {c.status === "resolvido" ? "Reabrir" : "Resolver"}
              </Botao>
            </form>
          </div>
        }
      />

      <div className="grid gap-5 xl:grid-cols-[1fr_20rem]">
        <Chat
          ticketId={c.id}
          souAdmin
          fechado={c.status === "resolvido"}
          iniciais={c.mensagens.map((m) => ({
            id: m.id,
            corpo: m.corpo,
            deAdmin: m.deAdmin,
            autor: m.autor,
            criadaEm: m.criadaEm.toISOString(),
          }))}
        />

        <div className="flex flex-col gap-3">
          <Secao>Quem abriu</Secao>

          <Painel className="flex flex-col gap-4 p-5">
            <div>
              <Rotulo>Cliente</Rotulo>
              <Link
                href={`/admin/clientes/${c.cliente.id}`}
                className="mt-1 block truncate text-sm font-medium transition-colors hover:text-acento"
              >
                {c.cliente.nome ?? c.cliente.email}
              </Link>
              <p className="truncate text-xs text-texto-suave">{c.cliente.email}</p>
            </div>

            {ficha?.licenca ? (
              <div className="border-t border-borda-suave pt-4">
                <Rotulo>Licenca</Rotulo>
                <code className="mt-1 block font-mono text-xs">{ficha.licenca.numero}</code>
                <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
                  {ficha.licenca.status === "ativa" ? (
                    <Selo tom="bom">ativa</Selo>
                  ) : ficha.licenca.status === "inadimplente" ? (
                    <Selo tom="atencao">pendente</Selo>
                  ) : (
                    <Selo tom="critico">suspensa</Selo>
                  )}
                  <span className="text-xs text-texto-suave">
                    ate {dataLonga(ficha.licenca.validaAte)}
                  </span>
                </div>
              </div>
            ) : (
              <div className="border-t border-borda-suave pt-4">
                <Rotulo>Licenca</Rotulo>
                <p className="mt-1 text-xs text-texto-suave">Esta conta nao tem licenca.</p>
              </div>
            )}

            {/*
              O computador autorizado, com o botao de soltar aqui dentro. E o motivo
              de existir chamado de hardware: trocou de placa, perdeu o acesso. Mandar
              quem atende a outra tela para resolver o caso mais comum seria desenhar
              o atrito de proposito.
            */}
            <div className="border-t border-borda-suave pt-4">
              <Rotulo>
                Computador ({ficha?.maquinas.length ?? 0} de {ficha?.licenca?.maxMaquinas ?? 1})
              </Rotulo>

              {!ficha?.maquinas.length ? (
                <p className="mt-1 text-xs text-texto-suave">
                  Nenhum autorizado. A vaga esta livre — o cliente pode autorizar pelo
                  app agora.
                </p>
              ) : (
                <div className="mt-2 flex flex-col gap-3">
                  {ficha.maquinas.map((m) => (
                    <div key={m.id} className="flex flex-col gap-2">
                      <div>
                        <p className="truncate text-xs font-medium">
                          {m.apelido ?? "Sem apelido"}
                        </p>
                        <p className="text-[11px] text-texto-suave">
                          autorizado em {dataEHora(m.primeiroAcesso)}
                        </p>
                        <p className="text-[11px] text-texto-suave">
                          visto {haQuantoTempo(m.ultimoAcesso)}
                        </p>
                        <code
                          className="mt-1 block truncate font-mono text-[10px] text-texto-suave/60"
                          title={m.impressaoDigital}
                        >
                          {m.impressaoDigital}
                        </code>
                      </div>

                      <form action={soltarDoChamado}>
                        <input type="hidden" name="ativacao" value={m.id} />
                        <input type="hidden" name="ticket" value={c.id} />
                        <Botao aparencia="perigo" className="w-full px-3 py-1.5 text-xs">
                          Soltar este computador
                        </Botao>
                      </form>
                    </div>
                  ))}
                </div>
              )}

              {/*
                Resetar e soltar tudo de uma vez. Com uma vaga por conta, e o que o
                chamado de hardware quase sempre pede - e esta aqui, e nao noutra
                tela, porque e aqui que a conversa esta acontecendo.
              */}
              {ficha?.maquinas.length ? (
                <form action={resetarHardware} className="mt-3">
                  <input type="hidden" name="usuario" value={c.cliente.id} />
                  <input type="hidden" name="ticket" value={c.id} />
                  <Botao aparencia="secundario" className="w-full px-3 py-1.5 text-xs">
                    Resetar HWID
                  </Botao>
                </form>
              ) : null}
            </div>
          </Painel>
        </div>
      </div>
    </div>
  );
}
