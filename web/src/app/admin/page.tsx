import Link from "next/link";

import { Icone, type IconePainel } from "@/components/painel/icones";
import {
  Aviso,
  Cabecalho,
  Painel,
  Secao,
  Selo,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";
import { carregarMetricas, type Metricas } from "@/lib/admin/metricas";
import { listarRegistro, NOME_DA_ACAO } from "@/lib/admin/registro";
import { emDinheiro } from "@/lib/conta/pagamentos";

export default async function VisaoGeralAdmin() {
  await exigirAdmin();

  const [m, registro] = await Promise.all([carregarMetricas(), listarRegistro(6)]);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho titulo="Visao geral" sub="O estado do negocio agora." />

      {/*
        O aviso mais importante da tela inteira, e por isso vem antes dos numeros:
        pagamento que chegou e nao virou licenca e um cliente que pagou e esta sem
        acesso agora, sem saber por que e sem ter o que fazer.
      */}
      {m.webhooksTravados > 0 ? (
        <Aviso tom="critico">
          <strong>
            {m.webhooksTravados} {m.webhooksTravados === 1 ? "pagamento" : "pagamentos"} chegou e
            nao virou licenca.
          </strong>{" "}
          Alguem pagou e esta sem acesso. E a fila de reprocessamento em
          `eventos_webhook`.
        </Aviso>
      ) : null}

      {m.licencasPendentes > 0 ? (
        <Aviso>
          {m.licencasPendentes}{" "}
          {m.licencasPendentes === 1 ? "licenca esta" : "licencas estao"} com pagamento
          pendente. O painel desses clientes continua funcionando ate o token vencer.
        </Aviso>
      ) : null}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Numero
          icone="vendas"
          rotulo="Receita nos 30 dias"
          valor={emDinheiro(m.receita30dCentavos)}
          nota={`${emDinheiro(m.receitaTotalCentavos)} desde o inicio`}
        />
        <Numero
          icone="clientes"
          rotulo="Clientes"
          valor={String(m.clientes)}
          nota={`${m.clientesNovos30d} nos ultimos 30 dias`}
        />
        <Numero
          icone="chave"
          rotulo="Licencas ativas"
          valor={String(m.licencasAtivas)}
          nota={`${m.licencasPendentes} pendentes · ${m.licencasSuspensas} suspensas`}
        />
        <Numero
          icone="computadores"
          rotulo="Computadores ativos"
          valor={String(m.maquinasAtivas)}
          nota="Maquinas autorizadas agora"
        />
      </div>

      <div className="grid gap-5 xl:grid-cols-[1.6fr_1fr]">
        <Grafico serie={m.receitaPorMes} />

        <div className="flex flex-col gap-3">
          <Secao>Precisa de olho</Secao>

          <Painel className="divide-y divide-borda-suave">
            <Atencao
              rotulo="Vencem em 7 dias"
              valor={m.vencendo7d}
              texto="Renovacao que pode falhar sem ninguem notar"
              tom={m.vencendo7d > 0 ? "atencao" : "neutro"}
            />
            <Atencao
              rotulo="Cobrancas recusadas (30d)"
              valor={m.cobrancasRecusadas30d}
              texto="Cartao recusado vira cancelamento se ninguem falar"
              tom={m.cobrancasRecusadas30d > 0 ? "atencao" : "neutro"}
            />
            <Atencao
              rotulo="Pagamentos travados"
              valor={m.webhooksTravados}
              texto="Pagou e nao recebeu. Zero e o unico numero certo"
              tom={m.webhooksTravados > 0 ? "critico" : "bom"}
            />
          </Painel>
        </div>
      </div>

      <div className="flex flex-col gap-3">
        <div className="flex items-center justify-between">
          <Secao>Ultimas acoes</Secao>
          <Link
            href="/admin/registro"
            className="text-xs text-acento transition-colors hover:text-acento/80"
          >
            Ver o registro
          </Link>
        </div>

        {registro.length === 0 ? (
          <Painel className="px-5 py-8 text-center text-sm text-texto-suave">
            Nenhuma acao de administrador registrada ainda.
          </Painel>
        ) : (
          <Painel className="divide-y divide-borda-suave">
            {registro.map((linha) => (
              <div key={linha.id} className="flex flex-wrap items-center gap-3 px-5 py-3">
                <span className="text-sm">{NOME_DA_ACAO[linha.acao] ?? linha.acao}</span>
                {linha.alvo ? (
                  <code className="font-mono text-xs text-texto-suave">{linha.alvo}</code>
                ) : null}
                <span className="ml-auto text-xs text-texto-suave">
                  {linha.autor ?? "autor removido"} · {haQuantoTempo(linha.em)}
                </span>
              </div>
            ))}
          </Painel>
        )}
      </div>
    </div>
  );
}

function Numero({
  icone,
  rotulo,
  valor,
  nota,
}: {
  icone: IconePainel;
  rotulo: string;
  valor: string;
  nota: string;
}) {
  return (
    <Painel className="flex items-start justify-between gap-4 p-5">
      <div className="min-w-0">
        <p className="text-sm text-texto-suave">{rotulo}</p>
        <p className="mt-2 truncate text-2xl font-semibold tracking-tight">{valor}</p>
        <p className="mt-1 text-xs text-texto-suave">{nota}</p>
      </div>

      <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-superficie-2 text-texto-suave">
        <Icone nome={icone} />
      </span>
    </Painel>
  );
}

function Atencao({
  rotulo,
  valor,
  texto,
  tom,
}: {
  rotulo: string;
  valor: number;
  texto: string;
  tom: "neutro" | "bom" | "atencao" | "critico";
}) {
  return (
    <div className="flex items-center gap-4 px-5 py-4">
      <div className="min-w-0 flex-1">
        <p className="text-sm font-medium">{rotulo}</p>
        <p className="mt-0.5 text-xs text-texto-suave">{texto}</p>
      </div>

      <Selo tom={tom}>{valor}</Selo>
    </div>
  );
}

/**
 * Receita por mes, em barras de CSS.
 *
 * <p>Sem biblioteca de grafico: sao seis barras, e qualquer uma delas traria centenas
 * de kilobytes e um componente de cliente para desenhar seis retangulos. A escala e
 * relativa ao maior mes, entao o grafico continua legivel com R$ 300 ou R$ 300 mil.</p>
 */
function Grafico({ serie }: { serie: Metricas["receitaPorMes"] }) {
  const maior = Math.max(...serie.map((p) => p.centavos), 1);
  const vazio = serie.every((p) => p.centavos === 0);

  const MES = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

  return (
    <div className="flex flex-col gap-3">
      <Secao>Receita por mes</Secao>

      <Painel className="flex flex-1 flex-col p-5">
        {vazio ? (
          <p className="my-auto py-8 text-center text-sm text-texto-suave">
            Nenhuma cobranca aprovada ainda. O grafico aparece com a primeira venda.
          </p>
        ) : (
          <div className="flex flex-1 items-end gap-3 pt-4">
            {serie.map((p) => {
              const [, mes] = p.mes.split("-");
              // Piso de 2%: mes com zero precisa aparecer como traco, nao sumir.
              const altura = Math.max(2, (p.centavos / maior) * 100);

              return (
                <div key={p.mes} className="flex flex-1 flex-col items-center gap-2">
                  <span className="text-[11px] text-texto-suave">
                    {p.centavos > 0 ? emDinheiro(p.centavos).replace(/\s/g, " ") : "—"}
                  </span>

                  <div className="flex h-32 w-full items-end">
                    <div
                      className={`w-full rounded-t ${p.centavos > 0 ? "bg-acento" : "bg-superficie-2"}`}
                      style={{ height: `${altura}%` }}
                    />
                  </div>

                  <span className="text-[11px] text-texto-suave">
                    {MES[Number(mes) - 1]}
                  </span>
                </div>
              );
            })}
          </div>
        )}
      </Painel>
    </div>
  );
}
