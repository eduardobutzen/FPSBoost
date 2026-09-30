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
import { emMegabytes, ultimaVersao } from "@/lib/conta/versoes";

export const metadata = { title: "Visao geral - PhantonBoost" };

export default async function VisaoGeral() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta");
  }

  // Em paralelo: sao quatro consultas independentes e o banco esta em outro
  // continente. Uma atras da outra somaria quatro idas antes de a tela pintar.
  const [licenca, maquinas, assinatura, versao] = await Promise.all([
    licencaAtual(eu.usuarioId),
    maquinasDaConta(eu.usuarioId),
    assinaturaDe(eu.usuarioId),
    ultimaVersao(),
  ]);

  const primeiroNome = (eu.nome ?? eu.email).split(/[\s@]/)[0];

  return (
    <div className="flex flex-col gap-6">
      <Boasvindas nome={primeiroNome} temLicenca={licenca !== null} />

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
                rotulo="Computadores"
                valor={`${maquinas.length} de ${licenca.maxMaquinas}`}
                nota={
                  maquinas.length >= licenca.maxMaquinas
                    ? "Sem vaga. Solte um para liberar."
                    : `${licenca.maxMaquinas - maquinas.length} vaga(s) livre(s)`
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
                href="/conta/computadores"
                icone="computadores"
                titulo="Computadores"
                texto={`${maquinas.length} de ${licenca.maxMaquinas} em uso`}
              />
              <Atalho
                href="/conta/assinatura"
                icone="assinatura"
                titulo="Assinatura"
                texto="Plano e datas"
              />
              <Atalho
                href="/conta/atualizacoes"
                icone="novidades"
                titulo="Atualizacoes"
                texto="O que mudou"
              />
            </div>
          </div>

          <UltimosComputadores
            maquinas={maquinas}
            maximo={licenca.maxMaquinas}
            numero={licenca.numero}
          />
        </>
      ) : (
        <Vazio
          icone="chave"
          titulo="Sua conta ainda nao tem assinatura"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          Assim que voce assinar, o download, a licenca e a lista de computadores
          aparecem aqui.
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
              ? "Sua assinatura, seus computadores e o download do painel — tudo em um lugar so."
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

function UltimosComputadores({
  maquinas,
  maximo,
  numero,
}: {
  maquinas: Awaited<ReturnType<typeof maquinasDaConta>>;
  maximo: number;
  numero: string;
}) {
  return (
    <div className="flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <Secao>Seus computadores</Secao>
        <Link
          href="/conta/computadores"
          className="text-xs text-acento transition-colors hover:text-acento/80"
        >
          Ver todos
        </Link>
      </div>

      <Painel className="divide-y divide-borda-suave">
        {maquinas.length === 0 ? (
          <div className="px-5 py-8 text-center text-sm text-texto-suave">
            Nenhum computador autorizado ainda. Abra o painel no PC e clique em
            autorizar — o navegador faz o resto.
          </div>
        ) : (
          maquinas.slice(0, 3).map((m) => (
            <div key={m.id} className="flex items-center gap-4 px-5 py-4">
              <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-superficie-2 text-texto-suave">
                <Icone nome="computadores" className="size-4" />
              </span>

              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium">
                  {m.apelido ?? "Computador sem apelido"}
                </p>
                <p className="truncate font-mono text-[11px] text-texto-suave">
                  {m.impressaoDigital.slice(0, 16)}
                </p>
              </div>

              <span
                className="shrink-0 text-xs text-texto-suave"
                title={m.ultimoAcesso.toLocaleString("pt-BR")}
              >
                {haQuantoTempo(m.ultimoAcesso)}
              </span>
            </div>
          ))
        )}

        <div className="flex flex-wrap items-center justify-between gap-2 px-5 py-3 text-xs text-texto-suave">
          <span>
            {maquinas.length} de {maximo} vagas em uso
          </span>
          <span className="flex items-center gap-2">
            Licenca
            <code className="font-mono text-texto-suave">{numero}</code>
          </span>
        </div>
      </Painel>
    </div>
  );
}
