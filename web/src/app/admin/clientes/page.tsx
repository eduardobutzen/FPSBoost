import Link from "next/link";

import { Icone } from "@/components/painel/icones";
import { Cabecalho, Painel, Selo, Vazio, dataCurta } from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import {
  contarAlvoDoLote,
  DIAS_MAXIMOS_EM_LOTE,
  JANELA_MAXIMA_EM_LOTE,
  listarClientes,
  type ClienteNaLista,
} from "@/lib/admin/clientes";

import { AcoesRapidas } from "./acoes-rapidas";
import { DiasEmLote } from "./dias-em-lote";

export default async function Clientes({ searchParams }: PageProps<"/admin/clientes">) {
  await exigirAdmin();

  const { q, p } = await searchParams;

  /*
    Os dois tamanhos de alvo saem daqui, e nao do clique no radio.

    Sao duas contagens em `licencas` - baratas - e chegam na tela antes de alguem
    escolher. "Todas as licencas" ao lado de "2.431" e uma decisao; sozinho, e um
    radio como qualquer outro.
  */
  const [pagina, emVigor, todas] = await Promise.all([
    listarClientes(typeof q === "string" ? q : "", Number(p) || 1),
    contarAlvoDoLote({ quais: "em-vigor" }),
    contarAlvoDoLote({ quais: "todas" }),
  ]);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Clientes"
        sub={`${pagina.total} ${pagina.total === 1 ? "conta" : "contas"} cadastradas.`}
        acao={
          <DiasEmLote
            emVigor={emVigor ?? 0}
            todas={todas ?? 0}
            diasMaximos={DIAS_MAXIMOS_EM_LOTE}
            janelaMaxima={JANELA_MAXIMA_EM_LOTE}
          />
        }
      />

      <Busca valor={pagina.busca} />

      {pagina.linhas.length === 0 ? (
        <Vazio icone="clientes" titulo={pagina.busca ? "Nada encontrado" : "Nenhum cliente ainda"}>
          {pagina.busca
            ? `Nenhuma conta com "${pagina.busca}" no e-mail, no nome ou no numero da licenca.`
            : "As contas aparecem aqui conforme as pessoas se cadastram."}
        </Vazio>
      ) : (
        <Painel className="overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full min-w-3xl border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-borda-suave">
                  <th className="px-5 py-3 font-medium text-texto-suave">Cliente</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Licenca</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Plano</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Vale ate</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">PCs</th>
                  <th className="px-5 py-3 text-right font-medium text-texto-suave">Estado</th>
                  <th className="px-2 py-3">
                    <span className="sr-only">Acoes</span>
                  </th>
                </tr>
              </thead>

              <tbody>
                {pagina.linhas.map((c) => (
                  <Linha key={c.id} cliente={c} />
                ))}
              </tbody>
            </table>
          </div>

          <Paginas pagina={pagina.pagina} paginas={pagina.paginas} busca={pagina.busca} />
        </Painel>
      )}
    </div>
  );
}

/**
 * A busca e um formulario comum, sem JavaScript.
 *
 * <p>Busca que filtra enquanto se digita precisa de componente de cliente e de uma
 * consulta por tecla. Aqui a lista inteira cabe numa pagina por muito tempo, e a
 * vantagem de recarregar e que o endereco fica compartilhavel: "olha a conta dessa
 * pessoa" vira um link.</p>
 */
function Busca({ valor }: { valor: string }) {
  return (
    <form action="/admin/clientes" className="flex gap-2">
      <div className="relative flex-1">
        <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-texto-suave">
          <Icone nome="busca" className="size-4" />
        </span>

        <input
          type="search"
          name="q"
          defaultValue={valor}
          placeholder="E-mail, nome ou numero da licenca"
          className="w-full rounded-lg border border-borda-suave bg-superficie py-2.5 pl-9 pr-3 text-sm placeholder:text-texto-suave/60"
        />
      </div>

      <button
        type="submit"
        className="rounded-lg border border-borda px-4 py-2.5 text-sm font-medium transition-colors hover:bg-superficie-2"
      >
        Procurar
      </button>

      {valor ? (
        <Link
          href="/admin/clientes"
          className="inline-flex items-center rounded-lg px-3 py-2.5 text-sm text-texto-suave transition-colors hover:text-texto"
        >
          Limpar
        </Link>
      ) : null}
    </form>
  );
}

function Linha({ cliente }: { cliente: ClienteNaLista }) {
  return (
    <tr className="border-b border-borda-suave transition-colors last:border-0 hover:bg-superficie-2/50">
      <th scope="row" className="px-5 py-3.5 text-left font-normal">
        <Link
          href={`/admin/clientes/${cliente.id}`}
          className="font-medium text-texto transition-colors hover:text-acento"
        >
          {cliente.nome ?? cliente.email}
        </Link>
        <span className="mt-0.5 block text-xs text-texto-suave">
          {cliente.nome ? cliente.email : `desde ${dataCurta(cliente.criadoEm)}`}
          {cliente.papel === "admin" ? " · administrador" : ""}
        </span>
      </th>

      <td className="whitespace-nowrap px-5 py-3.5">
        {cliente.numero ? (
          <code className="font-mono text-xs">{cliente.numero}</code>
        ) : (
          <span className="text-xs text-texto-suave">sem licenca</span>
        )}
      </td>

      <td className="px-5 py-3.5 capitalize text-texto-suave">{cliente.plano ?? "—"}</td>

      <td className="whitespace-nowrap px-5 py-3.5 text-texto-suave">
        {cliente.validaAte ? dataCurta(cliente.validaAte) : "—"}
      </td>

      <td className="px-5 py-3.5 text-texto-suave">{cliente.maquinas}</td>

      <td className="px-5 py-3.5 text-right">
        {cliente.status === "ativa" ? (
          <Selo tom="bom">ativa</Selo>
        ) : cliente.status === "inadimplente" ? (
          <Selo tom="atencao">pendente</Selo>
        ) : cliente.status === "suspensa" ? (
          <Selo tom="critico">suspensa</Selo>
        ) : (
          <Selo>—</Selo>
        )}
      </td>

      <td className="px-2 py-3.5 text-right">
        <AcoesRapidas
          linha={{
            usuarioId: cliente.id,
            quem: cliente.nome ?? cliente.email,
            licencaId: cliente.licencaId,
            status: cliente.status,
            maquinas: cliente.maquinas,
          }}
        />
      </td>
    </tr>
  );
}

function Paginas({
  pagina,
  paginas,
  busca,
}: {
  pagina: number;
  paginas: number;
  busca: string;
}) {
  const endereco = (n: number) => {
    const partes = new URLSearchParams();

    if (busca) partes.set("q", busca);
    partes.set("p", String(n));

    return `/admin/clientes?${partes}`;
  };

  return (
    <div className="flex items-center justify-between border-t border-borda-suave px-5 py-3">
      <span className="text-xs text-texto-suave">
        Pagina {pagina} de {paginas}
      </span>

      {paginas > 1 ? (
        <div className="flex gap-2">
          {pagina > 1 ? (
            <Link
              href={endereco(pagina - 1)}
              aria-label="Pagina anterior"
              className="grid size-8 place-items-center rounded-lg border border-borda-suave text-texto-suave hover:bg-superficie-2 hover:text-texto"
            >
              <Icone nome="seta" className="size-4 rotate-180" />
            </Link>
          ) : null}

          {pagina < paginas ? (
            <Link
              href={endereco(pagina + 1)}
              aria-label="Proxima pagina"
              className="grid size-8 place-items-center rounded-lg border border-borda-suave text-texto-suave hover:bg-superficie-2 hover:text-texto"
            >
              <Icone nome="seta" className="size-4" />
            </Link>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
