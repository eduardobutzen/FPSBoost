import Link from "next/link";
import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  Cabecalho,
  Painel,
  SeloCobranca,
  Vazio,
  dataEHora,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { emDinheiro, listarCobrancas } from "@/lib/conta/pagamentos";

export const metadata = { title: "Pedidos - PhantonBoost" };

const PROVEDOR = { mercadopago: "Mercado Pago", paypal: "PayPal" } as const;

export default async function Pedidos({ searchParams }: PageProps<"/conta/pedidos">) {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/pedidos");
  }

  const { p } = await searchParams;
  const pagina = await listarCobrancas(eu.usuarioId, Number(p) || 1);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho titulo="Pedidos" sub="Historico completo das suas cobrancas." />

      {pagina.total === 0 ? (
        <Vazio icone="pedidos" titulo="Nenhum pedido ainda">
          Suas cobrancas aparecem aqui assim que a primeira for registrada — aprovadas,
          pendentes e recusadas, todas.
        </Vazio>
      ) : (
        <Painel className="overflow-hidden">
          {/*
            A tabela nao cabe num celular. Rola dentro da caixa em vez de esticar a
            pagina, e o degrade na direita e o que avisa que ha coluna escondida.
          */}
          <div className="relative">
            <div
              aria-hidden="true"
              className="pointer-events-none absolute inset-y-0 right-0 z-10 w-10 bg-linear-to-l from-superficie to-transparent sm:hidden"
            />

            <div className="overflow-x-auto">
              <table className="w-full min-w-xl border-collapse text-left text-sm">
                <thead>
                  <tr className="border-b border-borda-suave">
                    <th className="px-5 py-3 font-medium text-texto-suave">Pedido</th>
                    <th className="px-5 py-3 font-medium text-texto-suave">Valor</th>
                    <th className="px-5 py-3 font-medium text-texto-suave">Data</th>
                    <th className="px-5 py-3 text-right font-medium text-texto-suave">
                      Status
                    </th>
                  </tr>
                </thead>

                <tbody>
                  {pagina.linhas.map((c) => (
                    <tr key={c.id} className="border-b border-borda-suave last:border-0">
                      <th scope="row" className="px-5 py-4 text-left font-normal">
                        <code className="font-mono text-xs">{c.numero}</code>
                        <span className="mt-0.5 block text-xs text-texto-suave">
                          {PROVEDOR[c.provedor]}
                        </span>
                      </th>

                      <td className="whitespace-nowrap px-5 py-4 font-medium">
                        {emDinheiro(c.valorCentavos, c.moeda)}
                      </td>

                      <td className="whitespace-nowrap px-5 py-4 text-texto-suave">
                        {dataEHora(c.pagaEm ?? c.criadaEm)}
                      </td>

                      <td className="px-5 py-4 text-right">
                        <SeloCobranca status={c.status} />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <Paginas pagina={pagina.pagina} paginas={pagina.paginas} total={pagina.total} />
        </Painel>
      )}

      <p className="text-sm leading-relaxed text-texto-suave">
        Cobranca recusada nao tira o seu acesso na hora: tentamos de novo antes de
        suspender qualquer coisa, e o painel continua funcionando nessa janela.
      </p>
    </div>
  );
}

function Paginas({
  pagina,
  paginas,
  total,
}: {
  pagina: number;
  paginas: number;
  total: number;
}) {
  if (paginas <= 1) {
    return (
      <div className="border-t border-borda-suave px-5 py-3 text-xs text-texto-suave">
        {total} {total === 1 ? "pedido" : "pedidos"}
      </div>
    );
  }

  return (
    <div className="flex items-center justify-between border-t border-borda-suave px-5 py-3">
      <span className="text-xs text-texto-suave">
        Pagina {pagina} de {paginas} · {total} pedidos
      </span>

      <div className="flex gap-2">
        <Passo para={pagina - 1} ativo={pagina > 1} rotulo="Pagina anterior" volta />
        <Passo para={pagina + 1} ativo={pagina < paginas} rotulo="Proxima pagina" />
      </div>
    </div>
  );
}

/**
 * Um passo da paginacao.
 *
 * Quando nao ha para onde ir vira <span> e nao um link desativado: link que nao leva a
 * lugar nenhum continua recebendo foco do teclado e continua sendo anunciado como
 * link, o que confunde mais do que ajuda.
 */
function Passo({
  para,
  ativo,
  rotulo,
  volta = false,
}: {
  para: number;
  ativo: boolean;
  rotulo: string;
  volta?: boolean;
}) {
  const visual = `grid size-8 place-items-center rounded-lg border border-borda-suave ${
    ativo ? "text-texto-suave hover:bg-superficie-2 hover:text-texto" : "text-texto-suave/25"
  }`;

  const seta = <Icone nome="seta" className={`size-4 ${volta ? "rotate-180" : ""}`} />;

  return ativo ? (
    <Link href={`/conta/pedidos?p=${para}`} aria-label={rotulo} className={visual}>
      {seta}
    </Link>
  ) : (
    <span aria-hidden="true" className={visual}>
      {seta}
    </span>
  );
}
