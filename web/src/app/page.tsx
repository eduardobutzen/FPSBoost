import Link from "next/link";
import type { Metadata } from "next";

import { Baixar, Certo, Janelas, Seta, Simbolo } from "@/components/landing/icones";
import { PainelIlustrado } from "@/components/landing/painel";
import {
  CATEGORIAS,
  PERGUNTAS,
  PLANOS,
  RECURSOS,
  TOTAL_OTIMIZACOES,
  type Plano,
} from "@/lib/conteudo/produto";

export const metadata: Metadata = {
  title: "PhantonBoost - otimize o PC e veja o quanto ganhou",
  description:
    `${TOTAL_OTIMIZACOES} otimizacoes para CS2, Fortnite e GTA V, com medicao de FPS medio, ` +
    "1% low e frametime antes e depois. Tudo reversivel, sem injecao e sem driver de kernel.",
  openGraph: {
    type: "website",
    locale: "pt_BR",
    siteName: "PhantonBoost",
    title: "PhantonBoost - otimize o PC e veja o quanto ganhou",
    description: "O unico painel de otimizacao que mostra o antes e o depois do seu proprio PC.",
  },
};

const MENU = [
  { href: "#recursos", texto: "Recursos" },
  { href: "#jogos", texto: "Jogos" },
  { href: "#planos", texto: "Planos" },
  { href: "#perguntas", texto: "Perguntas" },
];

export default function Home() {
  return (
    <>
      <Topo />

      <main className="flex-1">
        <Capa />
        <Medicao />
        <Recursos />
        <Reversivel />
        <Jogos />
        <Incluido />
        <Planos />
        <Perguntas />
        <Chamada />
      </main>

      <Rodape />
    </>
  );
}

/* ============================== Topo ============================== */

function Topo() {
  return (
    <header className="sticky top-0 z-50 border-b border-borda-suave bg-fundo/80 backdrop-blur-md">
      <div className="mx-auto flex h-14 w-full max-w-6xl items-center gap-6 px-5">
        <Link href="/" className="flex shrink-0 items-center gap-2.5">
          <span className="grid size-7 place-items-center rounded-md bg-acento text-sm font-bold text-acento-escuro">
            P
          </span>
          <span className="font-semibold tracking-tight">PhantonBoost</span>
        </Link>

        <nav className="hidden flex-1 items-center gap-1 md:flex">
          {MENU.map((item) => (
            <a
              key={item.href}
              href={item.href}
              className="rounded-md px-3 py-1.5 text-sm text-texto-suave transition-colors hover:bg-superficie hover:text-texto"
            >
              {item.texto}
            </a>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-2 md:ml-0">
          <Link
            href="/entrar"
            className="rounded-lg px-3 py-1.5 text-sm text-texto-suave transition-colors hover:text-texto"
          >
            Entrar
          </Link>

          <a
            href="#planos"
            className="rounded-lg bg-acento px-3.5 py-1.5 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
          >
            Assinar
          </a>

          {/*
            Menu do celular em <details>: abre sem JavaScript e sem transformar o
            cabecalho inteiro em componente de cliente por causa de quatro ancoras.
          */}
          <details className="relative md:hidden">
            <summary className="grid size-8 cursor-pointer list-none place-items-center rounded-lg border border-borda text-texto-suave">
              <svg
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.8"
                strokeLinecap="round"
                className="size-4"
                aria-hidden="true"
              >
                <path d="M4 7h16M4 12h16M4 17h16" />
              </svg>
              <span className="sr-only">Abrir o menu</span>
            </summary>

            <nav className="absolute right-0 top-10 flex w-44 flex-col rounded-lg border border-borda bg-superficie p-1.5 shadow-xl shadow-black/50">
              {MENU.map((item) => (
                <a
                  key={item.href}
                  href={item.href}
                  className="rounded-md px-3 py-2 text-sm text-texto-suave hover:bg-superficie-2 hover:text-texto"
                >
                  {item.texto}
                </a>
              ))}
            </nav>
          </details>
        </div>
      </div>
    </header>
  );
}

/* ============================== Capa ============================== */

function Capa() {
  return (
    <section className="relative overflow-hidden">
      <div className="pointer-events-none absolute inset-0 -z-10">
        <div className="malha absolute inset-0 opacity-[0.55] [mask-image:radial-gradient(70%_60%_at_50%_0%,black,transparent)]" />
        <div className="brilho absolute inset-x-0 top-0 h-[520px]" />
      </div>

      <div className="mx-auto w-full max-w-6xl px-5 pb-16 pt-16 sm:pt-24">
        <div className="mx-auto flex max-w-3xl flex-col items-center text-center">
          <span className="inline-flex items-center gap-2 rounded-full border border-borda bg-superficie/70 px-3 py-1 text-xs text-texto-suave">
            <span className="size-1.5 rounded-full bg-bom" />
            {TOTAL_OTIMIZACOES} otimizacoes, todas reversiveis
          </span>

          <h1 className="mt-6 text-4xl font-semibold leading-[1.08] tracking-tight text-balance sm:text-6xl">
            Otimize o PC e veja, <span className="text-acento">em numero</span>, o quanto ganhou
          </h1>

          <p className="mt-5 max-w-xl text-base leading-relaxed text-texto-suave text-balance sm:text-lg">
            Painel de desempenho para Counter-Strike 2, Fortnite e GTA V. Ele mede o FPS do seu PC
            antes, aplica as otimizacoes, mede de novo e mostra a diferenca. Se nao melhorou, voce
            desfaz com um clique.
          </p>

          <div className="mt-8 flex flex-col gap-3 sm:flex-row">
            <a
              href="#planos"
              className="inline-flex items-center justify-center gap-2 rounded-lg bg-acento px-5 py-3 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
            >
              <Baixar />
              Comecar agora
            </a>

            <a
              href="#medicao"
              className="inline-flex items-center justify-center gap-2 rounded-lg border border-borda px-5 py-3 text-sm font-medium transition-colors hover:bg-superficie"
            >
              Como a medicao funciona
              <Seta />
            </a>
          </div>

          <ul className="mt-8 flex flex-wrap items-center justify-center gap-x-6 gap-y-2 text-xs text-texto-suave">
            <li className="inline-flex items-center gap-1.5">
              <Janelas className="size-3.5" />
              Windows 10 e 11, 64 bits
            </li>
            <li className="inline-flex items-center gap-1.5">
              <Certo className="size-3.5 text-bom" />
              Sem injecao e sem driver de kernel
            </li>
            <li className="inline-flex items-center gap-1.5">
              <Certo className="size-3.5 text-bom" />
              Desfaz tudo quando voce quiser
            </li>
          </ul>
        </div>

        {/*
          Sem `revelar` aqui de proposito. O efeito depende de o elemento atravessar a
          janela; o que ja nasce meio visivel na primeira tela para no meio da animacao
          e fica translucido ate alguem rolar - justo na imagem que precisa convencer.
        */}
        <div className="mx-auto mt-14 max-w-4xl">
          <PainelIlustrado />
          <p className="mt-3 text-center text-xs text-texto-suave/70">
            Reproducao da tela de otimizacoes. Os itens e os textos sao os do catalogo.
          </p>
        </div>
      </div>
    </section>
  );
}

/* ============================== Secoes ============================== */

function Faixa({
  numero,
  titulo,
  chapeu,
  texto,
  children,
  id,
  fundo = false,
}: {
  numero: string;
  titulo: React.ReactNode;
  chapeu: string;
  texto?: React.ReactNode;
  children: React.ReactNode;
  id?: string;
  fundo?: boolean;
}) {
  return (
    <section
      id={id}
      // scroll-mt: o cabecalho e fixo, e sem isso a ancora para com o titulo escondido
      // atras dele.
      className={`scroll-mt-16 border-t border-borda-suave py-20 ${fundo ? "bg-superficie/30" : ""}`}
    >
      <div className="mx-auto w-full max-w-6xl px-5">
        <div className="revelar max-w-2xl">
          <div className="flex items-center gap-3">
            <span className="font-mono text-xs text-acento">{numero}</span>
            <span className="h-px flex-1 bg-borda" />
            <span className="text-[11px] uppercase tracking-[0.12em] text-texto-suave">
              {chapeu}
            </span>
          </div>

          <h2 className="mt-5 text-3xl font-semibold tracking-tight text-balance sm:text-4xl">
            {titulo}
          </h2>

          {texto ? (
            <p className="mt-4 text-base leading-relaxed text-texto-suave">{texto}</p>
          ) : null}
        </div>

        <div className="revelar mt-12">{children}</div>
      </div>
    </section>
  );
}

/* ============================== 01 Medicao ============================== */

const METRICAS = [
  {
    nome: "FPS medio",
    texto: "Quantos quadros por segundo o jogo entregou no trecho medido.",
  },
  {
    nome: "1% low",
    texto:
      "A media do 1% de quadros mais lentos. E o numero que explica a travada que o FPS medio esconde.",
  },
  {
    nome: "Frametime",
    texto:
      "Quanto tempo cada quadro levou. Regular e o que faz o jogo parecer liso, mesmo com FPS menor.",
  },
];

function Medicao() {
  return (
    <Faixa
      id="medicao"
      numero="01"
      chapeu="O diferencial"
      titulo={
        <>
          Medido no seu PC, <span className="text-acento">nao prometido</span> no site
        </>
      }
      texto={
        <>
          Todo programa desse tipo promete um numero. Nenhum mostra o seu. O PhantonBoost captura o
          desempenho pelo PresentMon - a mesma ferramenta da Intel que os sites de analise usam -
          antes e depois de cada perfil aplicado. O jogo nao e tocado: a captura le eventos do
          proprio Windows.
        </>
      }
    >
      <div className="grid gap-5 lg:grid-cols-[1fr_1.15fr]">
        <div className="flex flex-col gap-3">
          {METRICAS.map((m) => (
            <div key={m.nome} className="rounded-xl border border-borda-suave bg-superficie p-5">
              <h3 className="font-mono text-sm text-acento">{m.nome}</h3>
              <p className="mt-2 text-sm leading-relaxed text-texto-suave">{m.texto}</p>
            </div>
          ))}
        </div>

        <ComparacaoEmBranco />
      </div>
    </Faixa>
  );
}

/**
 * A tela de comparacao, vazia de proposito.
 *
 * Aqui e onde todo concorrente coloca "+180 FPS" em fonte grande. Numero de exemplo
 * nesta pagina seria numero do PC de outra pessoa - e o produto inteiro se apoia em
 * dizer que o unico numero que vale e o seu. Preencher esta caixa com um valor
 * inventado contradiria em pixel o que o texto ao lado promete.
 */
function ComparacaoEmBranco() {
  return (
    <div className="flex flex-col rounded-xl border border-borda bg-superficie p-6">
      <div className="flex items-center justify-between">
        <h3 className="text-sm font-semibold">Comparacao</h3>
        <span className="rounded-md bg-superficie-2 px-2 py-0.5 text-[11px] text-texto-suave">
          aguardando medicao
        </span>
      </div>

      {/*
        A seta vem no meio da ordem do DOM, e nao posicionada por col-start depois das
        duas colunas: o posicionamento automatico do grid coloca o que sobra na proxima
        linha livre, e ela acabava embaixo em vez de entre as colunas.
      */}
      <div className="mt-5 grid grid-cols-[1fr_auto_1fr] items-center gap-4">
        <ColunaDeMetricas quando="Antes" />

        <Seta className="size-5 text-texto-suave/30" />

        <ColunaDeMetricas quando="Depois" />
      </div>

      <p className="mt-6 border-t border-borda-suave pt-4 text-sm leading-relaxed text-texto-suave">
        Esta caixa fica vazia porque o numero dela e o do seu computador. Um PC com placa de video
        sobrando e processador sufocado ganha muito; um PC ja bem configurado ganha pouco. Qualquer
        valor que a gente escrevesse aqui seria o resultado de outra maquina - e e exatamente esse o
        truque que o resto do mercado usa.
      </p>
    </div>
  );
}

function ColunaDeMetricas({ quando }: { quando: string }) {
  return (
    <div>
      <p className="text-[11px] uppercase tracking-[0.1em] text-texto-suave">{quando}</p>

      <div className="mt-3 flex flex-col gap-3">
        {METRICAS.map((m) => (
          <div key={m.nome}>
            <span className="font-mono text-3xl text-texto-suave/25">--</span>
            <p className="text-[11px] text-texto-suave/70">{m.nome}</p>
          </div>
        ))}
      </div>
    </div>
  );
}

/* ============================== 02 Recursos ============================== */

function Recursos() {
  return (
    <Faixa
      id="recursos"
      numero="02"
      chapeu="O que tem dentro"
      fundo
      titulo={<>Um painel, {TOTAL_OTIMIZACOES} otimizacoes</>}
      texto={
        <>
          Cada uma traz o que faz, o ganho esperado e o nivel de risco escrito na propria linha - e
          as que nao servem para o seu hardware nem aparecem, em vez de virarem botao que nao muda
          nada.
        </>
      }
    >
      <div className="grid gap-px overflow-hidden rounded-xl border border-borda bg-borda sm:grid-cols-2 lg:grid-cols-3">
        {RECURSOS.map((recurso) => (
          <div
            key={recurso.nome}
            className="group flex flex-col gap-3 bg-fundo p-5 transition-colors hover:bg-superficie"
          >
            <span className="grid size-9 place-items-center rounded-lg bg-acento-tenue text-acento">
              <Simbolo nome={recurso.icone} />
            </span>

            <div>
              <h3 className="text-sm font-medium">{recurso.nome}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-texto-suave">{recurso.texto}</p>
            </div>
          </div>
        ))}

        {/*
          Ocupa a linha inteira em vez de uma celula. O grid usa gap de 1px sobre um
          fundo de borda para parecer uma folha quadriculada, e nesse arranjo qualquer
          celula que sobra vira um retangulo cinza no fim - o cartao largo fecha a
          folha em qualquer largura.
        */}
        <div className="flex flex-col justify-center gap-2 bg-acento-tenue/40 p-5 sm:col-span-2 lg:col-span-3">
          <span className="font-mono text-3xl text-acento">
            {TOTAL_OTIMIZACOES - RECURSOS.length}+
          </span>
          <p className="max-w-lg text-sm leading-relaxed text-texto-suave">
            outras otimizacoes no catalogo, divididas em {CATEGORIAS.length} categorias. A lista
            completa esta logo abaixo.
          </p>
        </div>
      </div>
    </Faixa>
  );
}

/* ============================== 03 Reversivel ============================== */

const PASSOS = [
  {
    numero: "1",
    titulo: "Guarda o que estava la",
    texto:
      "Antes de escrever qualquer valor, o painel grava o estado anterior num arquivo com data e hora. Arquivo de configuracao de jogo e copiado inteiro.",
  },
  {
    numero: "2",
    titulo: "Cria um ponto de restauracao",
    texto:
      "Quando o perfil inclui algo avancado, o Windows ganha um ponto de restauracao antes de o primeiro ajuste rodar. Se a Protecao do Sistema estiver desligada, o painel avisa.",
  },
  {
    numero: "3",
    titulo: "Desfaz item por item",
    texto:
      "A aba Historico lista tudo o que foi aplicado, quando, e com um botao para reverter aquela otimizacao sozinha - ou todas de uma vez.",
  },
];

function Reversivel() {
  return (
    <Faixa
      numero="03"
      chapeu="Seguranca"
      titulo={<>Nada aqui e caminho sem volta</>}
      texto={
        <>
          O medo legitimo de quem ja rodou um arquivo .bat de tweaks e ficar com um Windows quebrado
          e sem saber o que mudou. Por isso reverter nao e um recurso deste painel: e a condicao
          para uma otimizacao entrar nele.
        </>
      }
    >
      <div className="grid gap-5 lg:grid-cols-3">
        {PASSOS.map((passo) => (
          <div
            key={passo.numero}
            className="rounded-xl border border-borda-suave bg-superficie p-6"
          >
            <span className="grid size-8 place-items-center rounded-lg bg-acento-tenue font-mono text-sm text-acento">
              {passo.numero}
            </span>
            <h3 className="mt-4 font-medium">{passo.titulo}</h3>
            <p className="mt-2 text-sm leading-relaxed text-texto-suave">{passo.texto}</p>
          </div>
        ))}
      </div>

      <div className="mt-5 rounded-xl border border-bom/25 bg-bom/5 p-6">
        <div className="flex items-start gap-4">
          <span className="mt-0.5 grid size-9 shrink-0 place-items-center rounded-lg bg-bom/15 text-bom">
            <Simbolo nome="escudo" />
          </span>

          <div>
            <h3 className="font-medium">E sobre o anti-cheat</h3>
            <p className="mt-2 max-w-3xl text-sm leading-relaxed text-texto-suave">
              O painel nunca le nem escreve memoria de processo de jogo, nunca injeta DLL e nunca
              instala driver de kernel proprio - as tres coisas que VAC, EAC e BattlEye procuram.
              Ele mexe em configuracao do Windows, em configuracao do driver de video pela API
              oficial da NVIDIA, e nos arquivos de configuracao que os proprios jogos criam. E a
              mesma coisa que voce faria a mao, so que sem errar o caminho do registro.
            </p>
          </div>
        </div>
      </div>
    </Faixa>
  );
}

/* ============================== 04 Jogos ============================== */

const PERFIS = [
  {
    jogo: "Counter-Strike 2",
    arquivo: "cs2_video.txt, autoexec.cfg, opcoes de inicializacao",
    itens: [
      "Perfil de driver so para o cs2.exe",
      "Opcoes de inicializacao enxutas, sem lixo de forum",
      "Contraste de jogador ligado, que nao custa FPS",
      "Resolucao 4:3 esticada como escolha, com o custo visual explicado",
    ],
  },
  {
    jogo: "Fortnite",
    arquivo: "GameUserSettings.ini",
    itens: [
      "Performance Mode ou DX12 conforme a placa detectada",
      "Resolucao 3D, distancia de visao e pos-processamento",
      "Cache de shader grande, que corta a travada de compilacao",
      "Sincronizacao vertical desligada",
    ],
  },
  {
    jogo: "GTA V Enhanced",
    arquivo: "settings.xml, commandline.txt",
    itens: [
      "DLSS ou FSR em Qualidade, o maior ganho unico do jogo",
      "MSAA desligado, que e o que mais custa nessa engine",
      "Populacao e distancia de desenho ajustadas ao hardware",
      "Reflex quando a placa de video for o gargalo",
    ],
  },
];

function Jogos() {
  return (
    <Faixa
      id="jogos"
      numero="04"
      chapeu="Perfis prontos"
      fundo
      titulo={<>Tres jogos testados a fundo</>}
      texto={
        <>
          As otimizacoes de Windows e de driver valem para qualquer jogo. Estes tres tem perfil
          proprio porque alguem sentou, testou e mediu cada ajuste - e o arquivo original e copiado
          antes de qualquer edicao.
        </>
      }
    >
      <div className="grid gap-5 lg:grid-cols-3">
        {PERFIS.map((perfil) => (
          <div
            key={perfil.jogo}
            className="flex flex-col rounded-xl border border-borda-suave bg-superficie p-6"
          >
            <h3 className="text-lg font-semibold tracking-tight">{perfil.jogo}</h3>
            <code className="mt-1.5 font-mono text-[11px] text-texto-suave/70">
              {perfil.arquivo}
            </code>

            <ul className="mt-5 flex flex-col gap-2.5">
              {perfil.itens.map((item) => (
                <li key={item} className="flex gap-2.5 text-sm text-texto-suave">
                  <Certo className="mt-0.5 size-3.5 shrink-0 text-acento" />
                  <span className="leading-relaxed">{item}</span>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
    </Faixa>
  );
}

/* ============================== 05 Incluido ============================== */

function Incluido() {
  return (
    <Faixa
      numero="05"
      chapeu="O catalogo"
      titulo={<>Tudo o que o painel mexe, sem letra miuda</>}
      texto={
        <>
          Nenhuma otimizacao entra sem ganho demonstravel e sem caminho de volta. As categorias
          existem para dar listas de tamanho util na hora de filtrar.
        </>
      }
    >
      {/*
        A tabela nao cabe num celular e rola dentro da propria caixa. O degrade na
        borda direita e o que avisa disso - sem ele o texto so aparece cortado, e
        cortado parece defeito, nao convite para arrastar. Some a partir de md, onde a
        tabela ja cabe inteira e a sombra viraria enfeite sem funcao.
      */}
      <div className="relative">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-y-px right-px z-10 w-12 rounded-r-xl bg-linear-to-l from-fundo to-transparent md:hidden"
        />

        <div className="overflow-x-auto rounded-xl border border-borda">
          <table className="w-full min-w-2xl border-collapse text-left text-sm">
            <thead>
              <tr className="border-b border-borda bg-superficie">
                <th className="px-5 py-3 font-medium">Categoria</th>
                <th className="px-5 py-3 font-medium">O que abrange</th>
                <th className="px-5 py-3 font-medium">Exemplos</th>
              </tr>
            </thead>

            <tbody>
              {CATEGORIAS.map((categoria) => (
                <tr key={categoria.nome} className="border-b border-borda-suave last:border-0">
                  <th scope="row" className="whitespace-nowrap px-5 py-3.5 font-medium">
                    {categoria.nome}
                  </th>
                  <td className="px-5 py-3.5 text-texto-suave">{categoria.texto}</td>
                  <td className="px-5 py-3.5">
                    <div className="flex flex-wrap gap-1.5">
                      {categoria.exemplos.map((exemplo) => (
                        <span
                          key={exemplo}
                          className="rounded-md bg-superficie-2 px-2 py-0.5 font-mono text-[11px] text-texto-suave"
                        >
                          {exemplo}
                        </span>
                      ))}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <p className="mt-4 text-sm text-texto-suave">
        Fora do catalogo por decisao, nao por preguica: desativar o Defender, remover componentes do
        Windows e mexer em afinidade de interrupcao. Ganho marginal, risco de tela azul, e um
        suporte inteiro so para isso.
      </p>
    </Faixa>
  );
}

/* ============================== Planos ============================== */

function Planos() {
  return (
    <Faixa
      id="planos"
      numero="06"
      chapeu="Assinatura"
      fundo
      titulo={<>Um preco, o painel inteiro</>}
      texto={
        <>
          Sem versao capada, sem otimizacao presa atras de um plano mais caro. A diferenca entre os
          planos e quanto tempo voce paga de uma vez e em quantos computadores pode usar.
        </>
      }
    >
      <div className="grid gap-5 lg:grid-cols-2">
        {PLANOS.map((plano) => (
          <CartaoDePlano key={plano.id} plano={plano} />
        ))}
      </div>

      <p className="mt-6 text-center text-sm text-texto-suave">
        Cancele quando quiser, pela sua conta. A assinatura vale ate o fim do periodo pago.
      </p>
    </Faixa>
  );
}

function CartaoDePlano({ plano }: { plano: Plano }) {
  const definido = plano.centavos !== null;

  return (
    <div
      className={`relative flex flex-col rounded-xl border p-7 ${
        plano.destaque ? "border-acento/40 bg-superficie" : "border-borda-suave bg-superficie/60"
      }`}
    >
      {plano.destaque ? (
        <span className="absolute -top-2.5 left-7 rounded-md bg-acento px-2 py-0.5 text-[11px] font-medium text-acento-escuro">
          Melhor custo
        </span>
      ) : null}

      <h3 className="text-lg font-semibold">{plano.nome}</h3>
      <p className="mt-1 text-sm text-texto-suave">{plano.chamada}</p>

      <div className="mt-6 flex items-end gap-2">
        {definido ? (
          <>
            <span className="font-mono text-4xl font-semibold">
              R$ {(plano.centavos! / 100).toFixed(2).replace(".", ",")}
            </span>
            <span className="pb-1.5 text-sm text-texto-suave">{plano.periodo}</span>
          </>
        ) : (
          <span className="text-2xl font-medium text-texto-suave/60">Preco em definicao</span>
        )}
      </div>

      <ul className="mt-7 flex flex-1 flex-col gap-3">
        {plano.inclui.map((item) => (
          <li key={item} className="flex gap-2.5 text-sm">
            <Certo className="mt-0.5 size-3.5 shrink-0 text-acento" />
            <span className="text-texto-suave">{item}</span>
          </li>
        ))}
      </ul>

      <Link
        href="/entrar"
        className={`mt-7 inline-flex items-center justify-center gap-2 rounded-lg px-5 py-3 text-sm font-medium transition-colors ${
          plano.destaque
            ? "bg-acento text-acento-escuro hover:bg-acento/90"
            : "border border-borda hover:bg-superficie-2"
        }`}
      >
        {definido ? "Assinar" : "Criar conta e ser avisado"}
        <Seta />
      </Link>

      <p className="mt-3 text-xs leading-relaxed text-texto-suave/70">
        {plano.observacao ??
          (definido
            ? "Pix e cartao pelo Mercado Pago."
            : "Crie a conta agora: voce recebe o aviso quando o preco e o download abrirem.")}
      </p>
    </div>
  );
}

/* ============================== Perguntas ============================== */

function Perguntas() {
  return (
    <Faixa
      id="perguntas"
      numero="07"
      chapeu="Duvidas"
      titulo={<>O que perguntam antes de assinar</>}
    >
      <div className="mx-auto flex max-w-3xl flex-col gap-2">
        {PERGUNTAS.map((item, i) => (
          <details
            key={item.pergunta}
            // A primeira ja aberta: e a pergunta que trouxe a pessoa ate aqui, e
            // esconder a resposta atras de um clique e desperdicar a unica chance.
            open={i === 0}
            className="pergunta group rounded-xl border border-borda-suave bg-superficie open:border-borda"
          >
            <summary className="flex cursor-pointer list-none items-center justify-between gap-4 px-5 py-4 text-sm font-medium">
              {item.pergunta}

              <svg
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.8"
                strokeLinecap="round"
                strokeLinejoin="round"
                className="size-4 shrink-0 text-texto-suave transition-transform group-open:rotate-45"
                aria-hidden="true"
              >
                <path d="M12 5v14M5 12h14" />
              </svg>
            </summary>

            <p className="px-5 pb-5 text-sm leading-relaxed text-texto-suave">{item.resposta}</p>
          </details>
        ))}
      </div>
    </Faixa>
  );
}

/* ============================== Chamada final ============================== */

function Chamada() {
  return (
    <section className="relative overflow-hidden border-t border-borda-suave">
      <div className="brilho pointer-events-none absolute inset-x-0 bottom-0 h-105 rotate-180" />

      <div className="revelar mx-auto flex w-full max-w-3xl flex-col items-center px-5 py-24 text-center">
        <h2 className="text-3xl font-semibold tracking-tight text-balance sm:text-4xl">
          Descubra quanto o seu PC tem sobrando
        </h2>

        <p className="mt-4 max-w-xl text-base leading-relaxed text-texto-suave">
          Crie a conta, autorize o computador pelo navegador e rode a primeira medicao. O numero que
          aparecer e o seu.
        </p>

        <Link
          href="/entrar"
          className="mt-8 inline-flex items-center justify-center gap-2 rounded-lg bg-acento px-6 py-3 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
        >
          Criar conta
          <Seta />
        </Link>
      </div>
    </section>
  );
}

/* ============================== Rodape ============================== */

const RODAPE = [
  {
    titulo: "Produto",
    itens: [
      { texto: "Recursos", href: "#recursos" },
      { texto: "Jogos", href: "#jogos" },
      { texto: "Planos", href: "#planos" },
      { texto: "Sua conta", href: "/conta" },
    ],
  },
  {
    titulo: "Ajuda",
    itens: [
      { texto: "Perguntas frequentes", href: "#perguntas" },
      { texto: "Como a medicao funciona", href: "#medicao" },
      { texto: "Entrar", href: "/entrar" },
    ],
  },
];

function Rodape() {
  return (
    <footer className="border-t border-borda-suave bg-superficie/30">
      <div className="mx-auto grid w-full max-w-6xl gap-10 px-5 py-14 sm:grid-cols-2 lg:grid-cols-4">
        <div className="lg:col-span-2">
          <div className="flex items-center gap-2.5">
            <span className="grid size-7 place-items-center rounded-md bg-acento text-sm font-bold text-acento-escuro">
              P
            </span>
            <span className="font-semibold tracking-tight">PhantonBoost</span>
          </div>

          <p className="mt-4 max-w-sm text-sm leading-relaxed text-texto-suave">
            Painel de desempenho para Windows que mede o antes e o depois do seu proprio computador
            - e desfaz tudo quando voce quiser.
          </p>
        </div>

        {RODAPE.map((coluna) => (
          <nav key={coluna.titulo} className="flex flex-col gap-3">
            <h3 className="text-[11px] font-medium uppercase tracking-[0.12em] text-texto-suave">
              {coluna.titulo}
            </h3>

            {coluna.itens.map((item) => (
              <a
                key={item.texto}
                href={item.href}
                className="text-sm text-texto-suave transition-colors hover:text-texto"
              >
                {item.texto}
              </a>
            ))}
          </nav>
        ))}
      </div>

      <div className="border-t border-borda-suave">
        <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center justify-between gap-3 px-5 py-6 text-xs text-texto-suave">
          <span>&copy; {new Date().getFullYear()} PhantonBoost</span>
          <span>
            Nao somos afiliados a Valve, a Epic Games nem a Rockstar Games. CS2, Fortnite e GTA V
            sao marcas dos seus respectivos donos.
          </span>
        </div>
      </div>
    </footer>
  );
}
