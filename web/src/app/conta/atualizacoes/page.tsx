import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  BotaoLink,
  Cabecalho,
  Painel,
  Selo,
  Vazio,
  dataLonga,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { comoLista, emMegabytes, listarVersoes } from "@/lib/conta/versoes";

export const metadata = { title: "Atualizacoes - PhantonBoost" };

export default async function Atualizacoes() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/atualizacoes");
  }

  const versoes = await listarVersoes(30);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Atualizacoes"
        sub="O que mudou em cada versao do painel."
        acao={
          <BotaoLink href="/conta/download" aparencia="secundario">
            <Icone nome="download" className="size-4" />
            Baixar a ultima
          </BotaoLink>
        }
      />

      {versoes.length === 0 ? (
        <Vazio icone="novidades" titulo="Nenhuma versao publicada ainda">
          Quando a primeira sair, o que mudou fica registrado aqui — inclusive as
          correcoes, nao so as novidades.
        </Vazio>
      ) : (
        <div className="flex flex-col gap-4">
          {versoes.map((v, i) => {
            const linhas = comoLista(v.notas);

            return (
              <Painel key={v.versao} className="p-6">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <div className="flex flex-wrap items-center gap-2.5">
                    <code className="rounded-md bg-acento-tenue px-2 py-0.5 font-mono text-xs text-acento">
                      {v.versao}
                    </code>
                    {i === 0 ? <Selo tom="bom">mais recente</Selo> : null}
                  </div>

                  <span className="text-xs text-texto-suave">
                    {dataLonga(v.publicadaEm)} · {emMegabytes(v.tamanhoBytes)}
                  </span>
                </div>

                {linhas.length === 0 ? (
                  <p className="mt-4 text-sm text-texto-suave">
                    Esta versao foi publicada sem notas.
                  </p>
                ) : (
                  <ul className="mt-4 flex flex-col gap-2">
                    {linhas.map((linha, j) => (
                      <li key={j} className="flex gap-2.5 text-sm leading-relaxed">
                        <span className="mt-[7px] size-1 shrink-0 rounded-full bg-texto-suave/50" />
                        <span className="text-texto-suave">{linha}</span>
                      </li>
                    ))}
                  </ul>
                )}
              </Painel>
            );
          })}
        </div>
      )}

      <p className="text-sm leading-relaxed text-texto-suave">
        Otimizacao que entra no catalogo entra com o ganho medido e com caminho de
        volta. Quando uma sai, o motivo fica escrito aqui — inclusive quando o motivo
        for que ela nao entregava o que prometia.
      </p>
    </div>
  );
}
