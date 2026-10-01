import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  Aviso,
  BotaoLink,
  Cabecalho,
  Painel,
  Rotulo,
  Secao,
  Selo,
  Vazio,
  dataLonga,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { licencaAtual } from "@/lib/conta/dados";
import { emMegabytes, listarVersoes, ultimaVersao } from "@/lib/conta/versoes";

export const metadata = { title: "Download - PhantomBoost" };

const PASSOS = [
  {
    titulo: "Baixe e instale",
    texto:
      "O instalador pede permissao de administrador: sem ela nao da para mexer em plano de energia nem no registro do Windows.",
  },
  {
    titulo: "Autorize o computador",
    texto:
      "Na primeira abertura o painel abre o navegador nesta conta. Voce confirma, e ele volta sozinho — nao existe senha digitada dentro do app.",
  },
  {
    titulo: "Meca antes de mexer",
    texto:
      "Rode a medicao com o jogo aberto antes de aplicar qualquer coisa. Sem o antes, o depois nao quer dizer nada.",
  },
];

export default async function Download() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/download");
  }

  const [licenca, atual, anteriores] = await Promise.all([
    licencaAtual(eu.usuarioId),
    ultimaVersao(),
    listarVersoes(6),
  ]);

  if (!licenca) {
    return (
      <div className="flex flex-col gap-6">
        <Cabecalho titulo="Download" />
        <Vazio
          icone="chave"
          titulo="O download abre com a assinatura"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          O instalador fica disponivel aqui assim que sua assinatura estiver ativa.
        </Vazio>
      </div>
    );
  }

  const bloqueado = licenca.status === "suspensa";

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho titulo="Download" sub="Instalador do painel e as versoes anteriores." />

      {bloqueado ? (
        <Aviso tom="critico">
          Sua assinatura foi encerrada, entao o download esta fechado. Assine de novo
          para liberar — seus computadores continuam registrados.
        </Aviso>
      ) : null}

      {atual ? (
        <VersaoAtual versao={atual} bloqueado={bloqueado} />
      ) : (
        <Vazio icone="download" titulo="Nenhuma versao publicada ainda">
          A primeira versao aparece aqui assim que sair. Sua assinatura ja esta ativa e
          nao comeca a contar antes disso.
        </Vazio>
      )}

      <div className="flex flex-col gap-3">
        <Secao>Depois de instalar</Secao>

        <div className="grid gap-3 sm:grid-cols-3">
          {PASSOS.map((passo, i) => (
            <Painel key={passo.titulo} className="p-5">
              <span className="grid size-7 place-items-center rounded-lg bg-acento-tenue font-mono text-xs text-acento">
                {i + 1}
              </span>
              <h3 className="mt-3 text-sm font-medium">{passo.titulo}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-texto-suave">{passo.texto}</p>
            </Painel>
          ))}
        </div>
      </div>

      {anteriores.length > 1 ? (
        <div className="flex flex-col gap-3">
          <Secao>Versoes anteriores</Secao>

          <Painel className="divide-y divide-borda-suave">
            {anteriores.slice(1).map((v) => (
              <div key={v.versao} className="flex flex-wrap items-center gap-4 px-5 py-3.5">
                <code className="font-mono text-sm">{v.versao}</code>

                <span className="flex-1 text-xs text-texto-suave">
                  {dataLonga(v.publicadaEm)} · {emMegabytes(v.tamanhoBytes)}
                </span>

                {bloqueado ? (
                  <Selo>indisponivel</Selo>
                ) : (
                  <a
                    href={v.arquivo}
                    className="text-xs text-acento transition-colors hover:text-acento/80"
                  >
                    Baixar
                  </a>
                )}
              </div>
            ))}
          </Painel>

          <p className="text-xs leading-relaxed text-texto-suave">
            Versao antiga fica aqui por um motivo pratico: se uma atualizacao quebrar
            algo no seu PC, voltar nao deve depender de abrir chamado.
          </p>
        </div>
      ) : null}
    </div>
  );
}

function VersaoAtual({
  versao,
  bloqueado,
}: {
  versao: NonNullable<Awaited<ReturnType<typeof ultimaVersao>>>;
  bloqueado: boolean;
}) {
  /*
   * O nome do arquivo sai do proprio endereco. Escrito a mao, ele ficou errado no dia
   * em que o pacote virou instalador - e um comando de conferencia que nao roda e
   * pior que nenhum: quem tenta conferir conclui que o download veio corrompido.
   */
  const arquivo = decodeURIComponent(versao.arquivo.split("/").pop() ?? "PhantomBoost.exe");

  return (
    <Painel destaque className="overflow-hidden">
      <div className="relative">
        <div aria-hidden="true" className="brilho pointer-events-none absolute inset-0 opacity-60" />

        <div className="relative flex flex-wrap items-center justify-between gap-6 p-6">
          <div className="flex items-center gap-4">
            <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-acento text-acento-escuro">
              <Icone nome="download" className="size-5" />
            </span>

            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="text-xl font-semibold tracking-tight">
                  PhantomBoost {versao.versao}
                </h2>
                <Selo tom="acento">mais recente</Selo>
              </div>

              <p className="mt-1 text-sm text-texto-suave">
                {emMegabytes(versao.tamanhoBytes)} · publicada em{" "}
                {dataLonga(versao.publicadaEm)} · Windows 10 e 11, 64 bits
              </p>
            </div>
          </div>

          {bloqueado ? (
            <BotaoLink href="/#planos">Reativar assinatura</BotaoLink>
          ) : (
            <BotaoLink href={versao.arquivo}>
              <Icone nome="download" className="size-4" />
              Baixar instalador
            </BotaoLink>
          )}
        </div>
      </div>

      {/*
        O SHA-256 nao e enfeite: e como o cliente confere que o arquivo que baixou e o
        que publicamos. Vale mais aqui do que em qualquer outro lugar, porque software
        que mexe no Windows e exatamente o tipo de coisa que aparece reempacotado com
        brinde em site de terceiro.
      */}
      <div className="border-t border-borda-suave p-6">
        <Rotulo>Confira o arquivo</Rotulo>

        <p className="mt-2 text-sm leading-relaxed text-texto-suave">
          No PowerShell, rode{" "}
          <code className="rounded bg-superficie-2 px-1.5 py-0.5 font-mono text-xs">
            {`Get-FileHash .\\${arquivo}`}
          </code>{" "}
          e compare com o valor abaixo. Se nao bater, o arquivo nao veio daqui.
        </p>

        <code className="mt-3 block overflow-x-auto rounded-lg bg-superficie-2 px-3 py-2.5 font-mono text-[11px] text-texto-suave">
          {versao.sha256}
        </code>
      </div>
    </Painel>
  );
}
