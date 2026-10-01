import { removerVersao } from "@/app/admin/acoes";
import {
  Botao,
  Cabecalho,
  Painel,
  Secao,
  Selo,
  Vazio,
  dataEHora,
} from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import { listarTodasAsVersoes } from "@/lib/admin/publicacao";
import { emMegabytes } from "@/lib/conta/versoes";

import { FormularioDeVersao } from "./formulario";

export default async function Versoes() {
  await exigirAdmin();

  const versoes = await listarTodasAsVersoes();

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Versoes"
        sub="Publique o instalador e as notas que o cliente vai ler."
      />

      <div className="flex flex-col gap-3">
        <Secao>Publicar</Secao>
        <FormularioDeVersao />
      </div>

      <div className="flex flex-col gap-3">
        <Secao>Publicadas</Secao>

        {versoes.length === 0 ? (
          <Vazio icone="download" titulo="Nenhuma versao publicada">
            Enquanto nao houver uma, a tela de download do cliente fica vazia — e quem
            assinar nao tem o que instalar.
          </Vazio>
        ) : (
          <div className="flex flex-col gap-3">
            {versoes.map((v) => (
              <Painel key={v.id} className="p-5">
                <div className="flex flex-wrap items-start justify-between gap-4">
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2.5">
                      <code className="font-mono text-base font-medium">{v.versao}</code>
                      {v.canal === "beta" ? (
                        <Selo tom="atencao">beta</Selo>
                      ) : (
                        <Selo tom="acento">estavel</Selo>
                      )}
                    </div>

                    <p className="mt-1.5 text-xs text-texto-suave">
                      {dataEHora(v.publicadaEm)} · {emMegabytes(v.tamanhoBytes)}
                    </p>

                    <a
                      href={v.arquivo}
                      className="mt-2 block truncate text-xs text-acento transition-colors hover:text-acento/80"
                    >
                      {v.arquivo}
                    </a>

                    <code className="mt-1 block truncate font-mono text-[11px] text-texto-suave/60">
                      {v.sha256}
                    </code>
                  </div>

                  {/*
                    Remover existe para desfazer uma publicacao errada minutos depois -
                    endereco com erro de digitacao, soma trocada. Nao e para "limpar"
                    o historico: versao antiga e o que permite a um cliente voltar
                    quando uma atualizacao quebra o PC dele.
                  */}
                  <form action={removerVersao} className="shrink-0">
                    <input type="hidden" name="versao" value={v.id} />
                    <Botao aparencia="perigo" className="px-3.5 py-2 text-xs">
                      Remover
                    </Botao>
                  </form>
                </div>

                {v.notas ? (
                  <pre className="mt-4 whitespace-pre-wrap border-t border-borda-suave pt-4 font-sans text-sm leading-relaxed text-texto-suave">
                    {v.notas}
                  </pre>
                ) : null}
              </Painel>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
