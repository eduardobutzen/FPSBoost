import Link from "next/link";
import { redirect } from "next/navigation";

import { Icone, type IconePainel } from "@/components/painel/icones";
import {
  BotaoLink,
  Painel,
  Secao,
  Selo,
  Vazio,
  dataCurta,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { diasAte, licencaAtual, maquinasDaConta } from "@/lib/conta/dados";
import { assinaturaDe } from "@/lib/conta/pagamentos";
import { comoLista, emMegabytes, listarVersoes } from "@/lib/conta/versoes";
import { ticketsDoCliente } from "@/lib/suporte/tickets";

export const metadata = { title: "Visao geral - PhantomBoost" };

export default async function VisaoGeral() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta");
  }

  // Cinco leituras independentes, bem abaixo do limite do pool. Uma atras da outra
  // somaria cinco travessias do continente antes de a tela pintar.
  const [licenca, maquinas, assinatura, versoes, chamados] = await Promise.all([
    licencaAtual(eu.usuarioId),
    maquinasDaConta(eu.usuarioId),
    assinaturaDe(eu.usuarioId),
    listarVersoes(3),
    ticketsDoCliente(eu.usuarioId),
  ]);

  const primeiroNome = (eu.nome ?? eu.email).split(/[\s@]/)[0];
  const versao = versoes[0] ?? null;
  const respondidos = chamados.filter((t) => t.status === "respondido");

  return (
    <div className="flex flex-col gap-6">
      <Boasvindas nome={primeiroNome} temLicenca={licenca !== null} />

      {/*
        Resposta do suporte vem antes de tudo: e a unica coisa nesta tela que espera
        a pessoa, e nao o contrario.
      */}
      {respondidos.length > 0 ? (
        <Link
          href={`/conta/suporte/${respondidos[0].id}`}
          className="flex items-center gap-3 rounded-xl border border-acento/30 bg-acento-tenue px-5 py-4 transition-colors hover:bg-acento-tenue/70"
        >
          <Icone nome="registro" className="size-4 shrink-0 text-acento" />
          <span className="min-w-0 flex-1 text-sm">
            <strong className="font-medium text-acento">
              {respondidos.length === 1
                ? "O suporte respondeu voce."
                : `${respondidos.length} chamados seus foram respondidos.`}
            </strong>{" "}
            <span className="text-texto-suave">{respondidos[0].titulo}</span>
          </span>
          <Icone nome="seta" className="size-4 shrink-0 text-acento" />
        </Link>
      ) : null}

      {licenca ? (
        <>
          <div className="flex flex-col gap-3">
            <Secao>Resumo</Secao>

            <div className="grid gap-3 sm:grid-cols-3">
              <CartaoDeResumo
                icone="assinatura"
                rotulo="Assinatura"
                valor={licenca.plano === "anual" ? "Anual" : "Mensal"}
                nota={
                  assinatura?.status === "encerrando"
                    ? `Encerra em ${dataCurta(licenca.validaAte)}`
                    : `Renova em ${dataCurta(licenca.validaAte)}`
                }
                selo={<EstadoDaLicenca status={licenca.status} validaAte={licenca.validaAte} />}
              />

              <CartaoDeResumo
                icone="computadores"
                rotulo={licenca.maxMaquinas > 1 ? "Computadores" : "Computador"}
                valor={
                  licenca.maxMaquinas > 1
                    ? `${maquinas.length} de ${licenca.maxMaquinas}`
                    : maquinas.length > 0
                      ? "Autorizado"
                      : "Nenhum"
                }
                nota={
                  maquinas.length > 0
                    ? (maquinas[0].apelido ?? "Sem apelido")
                    : "Autorize pelo app"
                }
              />

              <CartaoDeResumo
                icone="download"
                rotulo="Ultima versao"
                valor={versao ? versao.versao : "Em breve"}
                nota={
                  versao
                    ? `${emMegabytes(versao.tamanhoBytes)} · ${dataCurta(versao.publicadaEm)}`
                    : "Nada publicado ainda"
                }
              />
            </div>
          </div>

          <div className="flex flex-col gap-3">
            <Secao>Acoes rapidas</Secao>

            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
              <Atalho
                href="/conta/download"
                icone="download"
                titulo="Baixar"
                texto="Instalador e soma"
              />
              <Atalho
                href="/conta/computador"
                icone="computadores"
                titulo="Meu computador"
                texto={maquinas.length > 0 ? "Autorizado" : "Nenhum ainda"}
              />
              <Atalho
                href="/conta/suporte"
                icone="registro"
                titulo="Suporte"
                texto={chamados.length > 0 ? `${chamados.length} chamado(s)` : "Abrir chamado"}
              />
              <Atalho
                href="/conta/assinatura"
                icone="assinatura"
                titulo="Assinatura"
                texto="Plano e datas"
              />
            </div>
          </div>

          <Novidades versoes={versoes} />
        </>
      ) : (
        <Vazio
          icone="chave"
          titulo="Sua conta ainda nao tem assinatura"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          Assim que voce assinar, o download, a licenca e o seu computador aparecem
          aqui.
        </Vazio>
      )}
    </div>
  );
}

function Boasvindas({ nome, temLicenca }: { nome: string; temLicenca: boolean }) {
  return (
    <section className="relative overflow-hidden rounded-xl border border-borda-suave bg-superficie">
      <div
        aria-hidden="true"
        className="brilho pointer-events-none absolute inset-0 opacity-70"
      />

      <div className="relative flex flex-wrap items-center justify-between gap-6 p-7">
        <div>
          <p className="text-sm text-texto-suave">Bem-vindo de volta</p>
          <h1 className="mt-1 text-3xl font-semibold tracking-tight">
            Ola, <span className="text-acento">{nome}</span>
          </h1>
          <p className="mt-2 max-w-md text-sm leading-relaxed text-texto-suave">
            {temLicenca
              ? "Sua assinatura, seu computador e o download do painel — tudo em um lugar so."
              : "Crie sua assinatura para liberar o download e autorizar o seu computador."}
          </p>
        </div>

        <div className="flex flex-wrap gap-3">
          {temLicenca ? (
            <>
              <BotaoLink href="/conta/download">
                <Icone nome="download" className="size-4" />
                Baixar o painel
              </BotaoLink>
              <BotaoLink href="/conta/assinatura" aparencia="secundario">
                Ver assinatura
              </BotaoLink>
            </>
          ) : (
            <BotaoLink href="/#planos">
              Ver os planos
              <Icone nome="seta" className="size-4" />
            </BotaoLink>
          )}
        </div>
      </div>
    </section>
  );
}

function CartaoDeResumo({
  icone,
  rotulo,
  valor,
  nota,
  selo,
}: {
  icone: IconePainel;
  rotulo: string;
  valor: string;
  nota: string;
  selo?: React.ReactNode;
}) {
  return (
    <Painel className="flex flex-col gap-3 p-5">
      <div className="flex items-start justify-between gap-3">
        <span className="text-sm text-texto-suave">{rotulo}</span>
        <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-superficie-2 text-texto-suave">
          <Icone nome={icone} className="size-4" />
        </span>
      </div>

      <div>
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-2xl font-semibold tracking-tight">{valor}</span>
          {selo}
        </div>
        <p className="mt-1 text-xs text-texto-suave">{nota}</p>
      </div>
    </Painel>
  );
}

function EstadoDaLicenca({
  status,
  validaAte,
}: {
  status: "ativa" | "inadimplente" | "suspensa";
  validaAte: Date;
}) {
  if (status === "suspensa") return <Selo tom="critico">encerrada</Selo>;

  // "inadimplente" e palavra dura para quem so teve um cartao recusado, e o app
  // continua funcionando nessa janela. O texto precisa refletir isso.
  if (status === "inadimplente") return <Selo tom="atencao">pagamento pendente</Selo>;

  const dias = diasAte(validaAte);

  return dias <= 7 ? (
    <Selo tom="atencao">vence em {Math.max(dias, 0)}d</Selo>
  ) : (
    <Selo tom="bom">ativa</Selo>
  );
}

function Atalho({
  href,
  icone,
  titulo,
  texto,
}: {
  href: string;
  icone: IconePainel;
  titulo: string;
  texto: string;
}) {
  return (
    <Link
      href={href}
      className="group flex items-center gap-3 rounded-xl border border-borda-suave bg-superficie p-4 transition-colors hover:border-borda hover:bg-superficie-2"
    >
      <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-acento-tenue text-acento">
        <Icone nome={icone} />
      </span>

      <span className="min-w-0 flex-1">
        <span className="block text-sm font-medium">{titulo}</span>
        <span className="block truncate text-xs text-texto-suave">{texto}</span>
      </span>

      <Icone
        nome="seta"
        className="size-4 shrink-0 text-texto-suave/50 transition-transform group-hover:translate-x-0.5"
      />
    </Link>
  );
}

/**
 * O que mudou nas ultimas versoes, resumido.
 *
 * <p>Fica na primeira tela por um motivo: quem abre o painel quer saber se vale a
 * pena atualizar, e essa resposta estava a dois cliques de distancia. Tres versoes e
 * duas linhas de cada - o resumo e para decidir, nao para ler.</p>
 */
function Novidades({ versoes }: { versoes: Awaited<ReturnType<typeof listarVersoes>> }) {
  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <Secao>Ultimas atualizacoes</Secao>
        <Link
          href="/conta/atualizacoes"
          className="text-xs text-acento transition-colors hover:text-acento/80"
        >
          Ver todas
        </Link>
      </div>

      {versoes.length === 0 ? (
        <Painel className="px-5 py-8 text-center text-sm text-texto-suave">
          Nenhuma versao publicada ainda. O que mudar aparece aqui.
        </Painel>
      ) : (
        <Painel className="divide-y divide-borda-suave">
          {versoes.map((v, i) => {
            const linhas = comoLista(v.notas);

            return (
              <div key={v.versao} className="flex flex-col gap-2 px-5 py-4">
                <div className="flex flex-wrap items-center gap-2">
                  <code className="rounded bg-acento-tenue px-2 py-0.5 font-mono text-[11px] text-acento">
                    {v.versao}
                  </code>
                  {i === 0 ? <Selo tom="bom">mais recente</Selo> : null}
                  <span className="ml-auto text-xs text-texto-suave">
                    {haQuantoTempo(v.publicadaEm)}
                  </span>
                </div>

                {linhas.length === 0 ? (
                  <p className="text-sm text-texto-suave">Publicada sem notas.</p>
                ) : (
                  <ul className="flex flex-col gap-1">
                    {linhas.slice(0, 2).map((linha, j) => (
                      <li key={j} className="flex gap-2 text-sm leading-relaxed">
                        <span className="mt-[7px] size-1 shrink-0 rounded-full bg-texto-suave/50" />
                        <span className="text-texto-suave">{linha}</span>
                      </li>
                    ))}

                    {linhas.length > 2 ? (
                      <li className="pl-4 text-xs text-texto-suave/70">
                        e mais {linhas.length - 2}{" "}
                        {linhas.length - 2 === 1 ? "mudanca" : "mudancas"}
                      </li>
                    ) : null}
                  </ul>
                )}
              </div>
            );
          })}
        </Painel>
      )}
    </div>
  );
}
