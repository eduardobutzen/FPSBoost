import { Cabecalho, Painel, Vazio, dataEHora } from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import { listarRegistro, NOME_DA_ACAO } from "@/lib/admin/registro";

export default async function Registro() {
  await exigirAdmin();

  const linhas = await listarRegistro(100);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Registro"
        sub="Tudo o que um administrador fez, com autor, data e o valor anterior."
      />

      {linhas.length === 0 ? (
        <Vazio icone="registro" titulo="Nenhuma acao registrada">
          Suspender licenca, somar dias, soltar computador e publicar versao aparecem
          aqui automaticamente.
        </Vazio>
      ) : (
        <Painel className="divide-y divide-borda-suave">
          {linhas.map((linha) => (
            <div key={linha.id} className="flex flex-wrap items-start gap-4 px-5 py-4">
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="text-sm font-medium">
                    {NOME_DA_ACAO[linha.acao] ?? linha.acao}
                  </span>

                  {linha.alvo ? (
                    <code className="rounded bg-superficie-2 px-1.5 py-0.5 font-mono text-[11px] text-texto-suave">
                      {linha.alvo}
                    </code>
                  ) : null}
                </div>

                {linha.detalhe ? <Detalhe detalhe={linha.detalhe} /> : null}
              </div>

              <div className="shrink-0 text-right">
                <p className="text-xs text-texto-suave">{dataEHora(linha.em)}</p>
                <p className="text-[11px] text-texto-suave/70">
                  {/*
                    O autor e `on delete set null`: se a conta de quem agiu sumir, a
                    linha fica. Prova sem autor ainda e prova de que aconteceu.
                  */}
                  {linha.autor ?? "autor removido"}
                </p>
              </div>
            </div>
          ))}
        </Painel>
      )}
    </div>
  );
}

/**
 * O "de" e o "para" de cada acao.
 *
 * <p>E a parte que faz o registro servir para alguma coisa: "suspendeu a licenca" diz
 * o que foi feito, "de ativa para suspensa" diz o que desfazer.</p>
 */
function Detalhe({ detalhe }: { detalhe: unknown }) {
  if (typeof detalhe !== "object" || detalhe === null) {
    return null;
  }

  const pares = Object.entries(detalhe as Record<string, unknown>);

  if (pares.length === 0) {
    return null;
  }

  return (
    <dl className="mt-1.5 flex flex-wrap gap-x-4 gap-y-1 text-[11px] text-texto-suave">
      {pares.map(([chave, valor]) => (
        <div key={chave} className="flex gap-1.5">
          <dt className="text-texto-suave/60">{chave}:</dt>
          <dd className="font-mono">{comoTexto(valor)}</dd>
        </div>
      ))}
    </dl>
  );
}

function comoTexto(valor: unknown): string {
  if (valor === null || valor === undefined) {
    return "—";
  }

  // Data em ISO fica ilegivel no meio de uma linha curta. O registro guarda ISO de
  // proposito (nao depende de fuso de quem le); a traducao acontece so aqui.
  if (typeof valor === "string" && /^\d{4}-\d{2}-\d{2}T/.test(valor)) {
    return dataEHora(new Date(valor));
  }

  return String(valor);
}
