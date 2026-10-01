import { Simbolo as SimboloDaMarca } from "@/components/marca";

import { Simbolo } from "./icones";
import type { Icone } from "@/lib/conteudo/produto";

/**
 * O painel desenhado em HTML, no lugar de uma captura de tela.
 *
 * Captura de tela de app WPF chega aqui como PNG de 1320 px: pesa, serrilha em tela
 * retina, nao acompanha o tamanho do celular e envelhece a cada mudanca da interface.
 * Esta reproducao usa a mesma paleta do Theme.xaml, fica nitida em qualquer densidade
 * e se reflui sozinha. Nao e o app - e a promessa visual dele, e e por isso que a
 * legenda embaixo diz exatamente isso.
 */

const ABAS: { nome: string; icone: Icone }[] = [
  { nome: "Painel", icone: "grafico" },
  { nome: "Otimizacoes", icone: "raio" },
  { nome: "Debloat", icone: "faisca" },
  { nome: "Jogos", icone: "controle" },
  { nome: "Benchmark", icone: "alvo" },
  { nome: "Historico", icone: "relogio" },
  { nome: "Backup", icone: "voltar" },
];

const LINHAS: { nome: string; ganho: string; risco: "Seguro" | "Avancado"; ligado: boolean }[] = [
  {
    nome: "Plano de energia de alto desempenho",
    ganho: "Tira o throttle e o micro-stutter",
    risco: "Seguro",
    ligado: true,
  },
  {
    nome: "Modo Jogo do Windows",
    ganho: "Frametime cerca de 12% mais estavel",
    risco: "Seguro",
    ligado: true,
  },
  {
    nome: "Gravacao em segundo plano desligada",
    ganho: "2 a 5% de FPS, mais em CPU modesta",
    risco: "Seguro",
    ligado: true,
  },
  {
    nome: "Integridade de memoria (VBS/HVCI)",
    ganho: "5 a 15% de FPS. Leia o aviso antes",
    risco: "Avancado",
    ligado: false,
  },
  {
    nome: "Taxa de atualizacao no maximo",
    ganho: "Seu monitor de 144 Hz esta em 60 Hz",
    risco: "Seguro",
    ligado: false,
  },
];

export function PainelIlustrado() {
  return (
    <div className="overflow-hidden rounded-xl border border-borda bg-fundo shadow-2xl shadow-black/60">
      {/* Barra de titulo: o app usa moldura propria, e sem ela a imagem nao parece janela. */}
      <div className="flex items-center gap-2 border-b border-borda-suave bg-superficie px-3 py-2">
        <span className="size-2.5 rounded-full bg-critico/70" />
        <span className="size-2.5 rounded-full bg-atencao/70" />
        <span className="size-2.5 rounded-full bg-bom/70" />
        <span className="ml-2 text-[11px] text-texto-suave">PhantomBoost</span>
      </div>

      <div className="flex">
        {/* Trilha de icones, igual a do app: 74 px de largura fixa. */}
        <nav className="hidden w-[58px] shrink-0 flex-col items-center gap-1.5 bg-superficie py-3 sm:flex">
          <span className="mb-3 grid size-8 place-items-center">
            <SimboloDaMarca tamanho={22} />
          </span>

          {ABAS.map((aba, i) => (
            <span
              key={aba.nome}
              className={`grid size-8 place-items-center rounded-md ${
                i === 1 ? "bg-acento-tenue text-acento" : "text-texto-suave/60"
              }`}
              title={aba.nome}
            >
              <Simbolo nome={aba.icone} className="size-4" />
            </span>
          ))}
        </nav>

        <div className="min-w-0 flex-1 p-4 sm:p-5">
          <div className="flex flex-wrap items-end justify-between gap-3">
            <div>
              <h3 className="text-base font-semibold">Otimizacoes</h3>
              <p className="text-xs text-texto-suave">
                54 no catalogo &middot; 38 compativeis com este PC
              </p>
            </div>

            <div className="flex gap-1.5 text-[11px]">
              <span className="rounded-md bg-acento-tenue px-2 py-1 text-acento">Todas</span>
              <span className="rounded-md bg-superficie-2 px-2 py-1 text-texto-suave">Seguras</span>
              <span className="hidden rounded-md bg-superficie-2 px-2 py-1 text-texto-suave sm:inline">
                Avancadas
              </span>
            </div>
          </div>

          <ul className="mt-4 flex flex-col gap-2">
            {LINHAS.map((linha) => (
              <li
                key={linha.nome}
                className="flex items-center gap-3 rounded-lg border border-borda-suave bg-superficie px-3 py-2.5"
              >
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2">
                    <span className="truncate text-[13px] font-medium">{linha.nome}</span>
                    <span
                      className={`shrink-0 rounded px-1.5 py-0.5 text-[10px] ${
                        linha.risco === "Seguro"
                          ? "bg-bom/15 text-bom"
                          : "bg-atencao/15 text-atencao"
                      }`}
                    >
                      {linha.risco}
                    </span>
                  </div>
                  <p className="truncate text-[11px] text-texto-suave">{linha.ganho}</p>
                </div>

                <span
                  className={`relative h-[18px] w-8 shrink-0 rounded-full transition-colors ${
                    linha.ligado ? "bg-acento" : "bg-superficie-2 ring-1 ring-borda ring-inset"
                  }`}
                >
                  <span
                    className={`absolute top-[3px] size-3 rounded-full ${
                      linha.ligado ? "left-[17px] bg-acento-escuro" : "left-[3px] bg-texto-suave/60"
                    }`}
                  />
                </span>
              </li>
            ))}
          </ul>

          {/* O mesmo degrade que o app usa no fim das listas, avisando que ha mais abaixo. */}
          <div className="-mt-8 h-8 bg-linear-to-t from-fundo to-transparent" />
        </div>
      </div>
    </div>
  );
}
