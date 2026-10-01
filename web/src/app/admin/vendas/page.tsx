import Link from "next/link";

import { Icone } from "@/components/painel/icones";
import {
  Cabecalho,
  Painel,
  SeloCobranca,
  Vazio,
  dataEHora,
} from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import { FILTROS, filtroValido, listarVendas } from "@/lib/admin/vendas";
import { emDinheiro } from "@/lib/conta/pagamentos";

const PROVEDOR = { mercadopago: "Mercado Pago", paypal: "PayPal" } as const;

export default async function Vendas({ searchParams }: PageProps<"/admin/vendas">) {
  await exigirAdmin();

  const { s, p } = await searchParams;
  const filtro = filtroValido(typeof s === "string" ? s : undefined);
  const pagina = await listarVendas(filtro, Number(p) || 1);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Vendas"
        sub={`${pagina.total} ${pagina.total === 1 ? "cobranca" : "cobrancas"} neste filtro.`}
      />

      <div className="flex flex-wrap gap-1.5">
        {FILTROS.map((f) => (
          <Link
            key={f.valor}
            href={f.valor === "todas" ? "/admin/vendas" : `/admin/vendas?s=${f.valor}`}
            aria-current={f.valor === filtro ? "page" : undefined}
            className={`rounded-lg px-3 py-1.5 text-sm transition-colors ${
              f.valor === filtro
                ? "bg-acento-tenue font-medium text-acento"
                : "text-texto-suave hover:bg-superficie hover:text-texto"
            }`}
          >
            {f.texto}
          </Link>
        ))}
      </div>

      {pagina.linhas.length === 0 ? (
        <Vazio icone="vendas" titulo="Nenhuma cobranca neste filtro">
          {filtro === "todas"
            ? "As cobrancas aparecem aqui quando o pagamento estiver ligado."
            : "Troque o filtro para ver as outras."}
        </Vazio>
      ) : (
        <Painel className="overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full min-w-3xl border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-borda-suave">
                  <th className="px-5 py-3 font-medium text-texto-suave">Cliente</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Valor</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Provedor</th>
                  <th className="px-5 py-3 font-medium text-texto-suave">Data</th>
                  <th className="px-5 py-3 text-right font-medium text-texto-suave">Status</th>
                </tr>
              </thead>

              <tbody>
                {pagina.linhas.map((v) => (
                  <tr key={v.id} className="border-b border-borda-suave last:border-0">
                    <th scope="row" className="px-5 py-3.5 text-left font-normal">
                      <Link
                        href={`/admin/clientes/${v.usuarioId}`}
                        className="text-texto transition-colors hover:text-acento"
                      >
                        {v.email}
                      </Link>
                      {/*
                        A referencia do provedor e o que se cola no painel do Mercado
                        Pago quando o cliente diz que pagou. Sem ela, achar a transacao
                        la dentro vira garimpo por valor e horario.
                      */}
                      <code className="mt-0.5 block font-mono text-[11px] text-texto-suave/60">
                        {v.refExterna}
                      </code>
                    </th>

                    <td className="whitespace-nowrap px-5 py-3.5 font-medium">
                      {emDinheiro(v.valorCentavos, v.moeda)}
                    </td>

                    <td className="whitespace-nowrap px-5 py-3.5 text-texto-suave">
                      {PROVEDOR[v.provedor]}
                    </td>

                    <td className="whitespace-nowrap px-5 py-3.5 text-texto-suave">
                      {dataEHora(v.pagaEm ?? v.criadaEm)}
                    </td>

                    <td className="px-5 py-3.5 text-right">
                      <SeloCobranca status={v.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="flex items-center justify-between border-t border-borda-suave px-5 py-3">
            <span className="text-xs text-texto-suave">
              Pagina {pagina.pagina} de {pagina.paginas}
            </span>

            {pagina.paginas > 1 ? (
              <div className="flex gap-2">
                {pagina.pagina > 1 ? (
                  <Passo filtro={filtro} para={pagina.pagina - 1} volta />
                ) : null}
                {pagina.pagina < pagina.paginas ? (
                  <Passo filtro={filtro} para={pagina.pagina + 1} />
                ) : null}
              </div>
            ) : null}
          </div>
        </Painel>
      )}
    </div>
  );
}

function Passo({
  filtro,
  para,
  volta = false,
}: {
  filtro: string;
  para: number;
  volta?: boolean;
}) {
  const partes = new URLSearchParams();

  if (filtro !== "todas") partes.set("s", filtro);
  partes.set("p", String(para));

  return (
    <Link
      href={`/admin/vendas?${partes}`}
      aria-label={volta ? "Pagina anterior" : "Proxima pagina"}
      className="grid size-8 place-items-center rounded-lg border border-borda-suave text-texto-suave hover:bg-superficie-2 hover:text-texto"
    >
      <Icone nome="seta" className={`size-4 ${volta ? "rotate-180" : ""}`} />
    </Link>
  );
}
