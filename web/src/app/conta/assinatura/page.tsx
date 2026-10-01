import { redirect } from "next/navigation";

import {
  Aviso,
  BotaoLink,
  Cabecalho,
  Painel,
  Rotulo,
  Secao,
  Selo,
  SeloCobranca,
  Vazio,
  dataEHora,
  dataLonga,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { diasAte, licencaAtual } from "@/lib/conta/dados";
import {
  assinaturaDe,
  emDinheiro,
  listarCobrancas,
  totalPago,
  type AssinaturaNaConta,
} from "@/lib/conta/pagamentos";

export const metadata = { title: "Assinatura - PhantomBoost" };

const PROVEDOR = { mercadopago: "Mercado Pago", paypal: "PayPal" } as const;

export default async function Assinatura() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/assinatura");
  }

  const [licenca, assinatura, ultimas, pago] = await Promise.all([
    licencaAtual(eu.usuarioId),
    assinaturaDe(eu.usuarioId),
    listarCobrancas(eu.usuarioId, 1),
    totalPago(eu.usuarioId),
  ]);

  if (!licenca) {
    return (
      <div className="flex flex-col gap-6">
        <Cabecalho titulo="Assinatura" />
        <Vazio
          icone="assinatura"
          titulo="Sua conta ainda nao tem assinatura"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          Depois de assinar, o plano, a data de renovacao e o historico de cobrancas
          ficam aqui.
        </Vazio>
      </div>
    );
  }

  const dias = diasAte(licenca.validaAte);

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho titulo="Assinatura" sub="Plano, renovacao e historico de pagamento." />

      {licenca.status === "inadimplente" ? (
        <Aviso>
          Nao conseguimos processar sua ultima cobranca. Estamos tentando de novo, e o
          painel continua funcionando enquanto isso. Se o cartao mudou, atualize no{" "}
          {assinatura ? PROVEDOR[assinatura.provedor] : "provedor de pagamento"}.
        </Aviso>
      ) : null}

      {licenca.status === "suspensa" ? (
        <Aviso tom="critico">
          Esta assinatura foi encerrada. O painel para de validar na proxima checagem.
          Voce pode assinar de novo quando quiser — seus computadores continuam
          registrados.
        </Aviso>
      ) : null}

      {assinatura?.status === "encerrando" ? (
        <Aviso tom="acento">
          Cancelamento confirmado. Voce continua com acesso ate{" "}
          <strong>{dataLonga(licenca.validaAte)}</strong>, que e o fim do periodo que ja
          foi pago.
        </Aviso>
      ) : null}

      <Cartao licenca={licenca} assinatura={assinatura} dias={dias} />

      <div className="grid gap-3 sm:grid-cols-3">
        <Numero
          rotulo="Total pago"
          valor={pago.centavos > 0 ? emDinheiro(pago.centavos, pago.moeda) : "—"}
          nota="Somando as cobrancas aprovadas"
        />
        <Numero
          rotulo="Cobrancas"
          valor={String(ultimas.total)}
          nota="Aprovadas, pendentes e recusadas"
        />
        <Numero
          rotulo="Cliente desde"
          valor={dataLonga(licenca.criadaEm).replace(/ de \d{4}$/, "")}
          nota={licenca.criadaEm.getFullYear().toString()}
        />
      </div>

      <div className="flex flex-col gap-3">
        <div className="flex items-center justify-between">
          <Secao>Ultimas cobrancas</Secao>
          {ultimas.total > ultimas.linhas.length ? (
            <a
              href="/conta/pedidos"
              className="text-xs text-acento transition-colors hover:text-acento/80"
            >
              Ver todas
            </a>
          ) : null}
        </div>

        {ultimas.linhas.length === 0 ? (
          <Painel className="px-5 py-8 text-center text-sm text-texto-suave">
            Nenhuma cobranca registrada ainda.
          </Painel>
        ) : (
          <Painel className="divide-y divide-borda-suave">
            {ultimas.linhas.slice(0, 4).map((c) => (
              <div key={c.id} className="flex flex-wrap items-center gap-4 px-5 py-3.5">
                <div className="min-w-0 flex-1">
                  <p className="text-sm font-medium">{emDinheiro(c.valorCentavos, c.moeda)}</p>
                  <p className="text-xs text-texto-suave">
                    {dataEHora(c.pagaEm ?? c.criadaEm)} · {PROVEDOR[c.provedor]}
                  </p>
                </div>
                <SeloCobranca status={c.status} />
              </div>
            ))}
          </Painel>
        )}
      </div>

      <Painel className="flex flex-wrap items-center justify-between gap-4 p-5">
        <div>
          <p className="text-sm font-medium">Quer cancelar ou trocar de plano?</p>
          <p className="mt-1 text-sm text-texto-suave">
            Escreva para o suporte com o numero da sua licenca. Cancelamento vale a
            partir do fim do periodo que ja foi pago.
          </p>
        </div>

        <BotaoLink
          href={`mailto:suporte@phantomboost.com.br?subject=Assinatura ${licenca.numero}`}
          aparencia="secundario"
        >
          Falar com o suporte
        </BotaoLink>
      </Painel>
    </div>
  );
}

function Cartao({
  licenca,
  assinatura,
  dias,
}: {
  licenca: NonNullable<Awaited<ReturnType<typeof licencaAtual>>>;
  assinatura: AssinaturaNaConta | null;
  dias: number;
}) {
  const total = licenca.plano === "anual" ? 365 : 30;
  // Nunca abaixo de zero nem acima de cem: licenca renovada com folga daria mais de
  // 100% e a barra passaria da caixa.
  const restante = Math.min(100, Math.max(0, (dias / total) * 100));

  return (
    <Painel destaque className="overflow-hidden">
      <div className="relative">
        <div aria-hidden="true" className="brilho pointer-events-none absolute inset-0 opacity-60" />

        <div className="relative flex flex-wrap items-start justify-between gap-6 p-6">
          <div>
            <Rotulo>Plano</Rotulo>
            <div className="mt-1.5 flex items-center gap-2.5">
              <span className="text-2xl font-semibold capitalize tracking-tight">
                {licenca.plano}
              </span>
              {licenca.status === "ativa" ? (
                <Selo tom="bom">ativa</Selo>
              ) : licenca.status === "inadimplente" ? (
                <Selo tom="atencao">pagamento pendente</Selo>
              ) : (
                <Selo tom="critico">encerrada</Selo>
              )}
            </div>
            <p className="mt-2 text-sm text-texto-suave">
              {assinatura ? PROVEDOR[assinatura.provedor] : "Cobranca manual"} ·{" "}
              {licenca.maxMaquinas} computadores
            </p>
          </div>

          <div className="text-right">
            <Rotulo>Numero da licenca</Rotulo>
            <code className="mt-1.5 block font-mono text-sm">{licenca.numero}</code>
            <span className="text-xs text-texto-suave/70">Cite no suporte</span>
          </div>
        </div>
      </div>

      <div className="border-t border-borda-suave p-6">
        <div className="flex items-end justify-between gap-4">
          <div>
            <p className="text-sm text-texto-suave">
              {licenca.status === "suspensa" ? "Encerrou em" : "Renova em"}
            </p>
            <p className="mt-0.5 font-medium">{dataLonga(licenca.validaAte)}</p>
          </div>

          <p className="text-sm text-texto-suave">
            {dias > 0 ? `${dias} ${dias === 1 ? "dia" : "dias"} restantes` : "Vencida"}
          </p>
        </div>

        <div className="mt-3 h-1.5 overflow-hidden rounded-full bg-superficie-2">
          <div
            className={`h-full rounded-full ${dias <= 7 ? "bg-atencao" : "bg-acento"}`}
            style={{ width: `${restante}%` }}
          />
        </div>
      </div>
    </Painel>
  );
}

function Numero({ rotulo, valor, nota }: { rotulo: string; valor: string; nota: string }) {
  return (
    <Painel className="p-5">
      <p className="text-sm text-texto-suave">{rotulo}</p>
      <p className="mt-2 text-xl font-semibold tracking-tight">{valor}</p>
      <p className="mt-1 text-xs text-texto-suave">{nota}</p>
    </Painel>
  );
}

