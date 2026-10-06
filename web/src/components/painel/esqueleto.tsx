import type { ReactNode } from "react";

import { Cabecalho, Painel, Secao } from "./pecas";

/**
 * As pecas do esqueleto de carregamento.
 *
 * <p>Existem por causa de um numero: as telas de /admin e /conta sao todas dinamicas,
 * e o Next <b>nao busca rota dinamica antes do clique</b> a nao ser que ela tenha um
 * limite de carregamento. Sem os `loading.tsx` que usam estas pecas, cada troca de
 * pagina comecava do zero no clique - renovacao de sessao no proxy, consulta de papel
 * no layout, consultas da pagina - com a tela anterior congelada no lugar. Era o
 * travamento: nao demora demais, e que nada responde enquanto demora.</p>
 *
 * <p>Com o limite, o navegador ja traz a casca de antemao e o esqueleto entra no
 * clique. O tempo do servidor e o mesmo; o que muda e a tela deixar de mentir que
 * ninguem apertou nada.</p>
 *
 * <p>Cada esqueleto imita o <b>desenho da pagina que vai substituir</b>, e nao um
 * desenho generico. Esqueleto de forma diferente da pagina real produz um salto de
 * layout na troca, que custa a sensacao de velocidade que ele vinha comprar.</p>
 */

/** O retangulo que varre. A unidade de todo esqueleto daqui. */
export function Bloco({ className = "" }: { className?: string }) {
  return <span className={`esqueleto block rounded ${className}`} />;
}

/**
 * A moldura de toda tela de carregamento.
 *
 * <p>Anuncia a espera para quem usa leitor de tela. Sem isto, o esqueleto e um punhado
 * de caixas decorativas - a tela trocaria de conteudo sem nunca dizer que estava
 * carregando, e a pessoa ficaria no silencio.</p>
 */
export function Carregando({
  children,
  oQue,
}: {
  children: ReactNode;
  oQue: string;
}) {
  return (
    <div
      role="status"
      aria-live="polite"
      className="esqueleto-entra flex flex-col gap-6"
    >
      <span className="sr-only">Carregando {oQue}...</span>
      {children}
    </div>
  );
}

/**
 * O cabecalho, com o titulo de verdade.
 *
 * <p>O titulo nao depende de consulta nenhuma - "Clientes" e "Clientes" antes e depois
 * do banco responder - entao esconde-lo atras de um bloco cinza seria inventar uma
 * espera. Escrito, ele e a primeira coisa que confirma para quem clicou que o clique
 * pegou e que a pagina certa esta vindo: e o cabecalho real que vai ficar ali, no
 * mesmo lugar, quando o resto chegar.</p>
 *
 * <p>O subtitulo vira bloco porque esse, sim, e um numero que so o banco sabe.</p>
 *
 * <p>Sem <code>titulo</code> os dois viram bloco. E o caso de um `loading.tsx` que
 * atende varias telas de uma vez, ou de uma cujo titulo e o nome de uma pessoa.</p>
 */
export function EsqueletoDeCabecalho({ titulo }: { titulo?: string }) {
  if (!titulo) {
    return (
      <div className="flex flex-col gap-2.5">
        <Bloco className="h-9 w-56 max-w-full rounded-lg" />
        <Bloco className="h-4 w-72 max-w-full" />
      </div>
    );
  }

  return <Cabecalho titulo={titulo} sub={<Bloco className="h-4 w-56 max-w-full" />} />;
}

/** Um rotulo de secao de verdade com o conteudo dele ainda por vir. */
export function EsqueletoDeSecao({ titulo, children }: { titulo: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-3">
      <Secao>{titulo}</Secao>
      {children}
    </div>
  );
}

/** A fileira de numeros grandes do topo das telas. */
export function EsqueletoDeNumeros({
  quantos = 4,
  colunas = "sm:grid-cols-2 xl:grid-cols-4",
}: {
  quantos?: number;
  colunas?: string;
}) {
  return (
    <div className={`grid gap-3 ${colunas}`}>
      {Array.from({ length: quantos }, (_, i) => (
        <Painel key={i} className="flex items-start justify-between gap-4 p-5">
          <div className="min-w-0 flex-1">
            <Bloco className="h-4 w-24" />
            <Bloco className="mt-3 h-7 w-16 rounded-lg" />
            <Bloco className="mt-2 h-3 w-20" />
          </div>

          <Bloco className="size-9 shrink-0 rounded-lg" />
        </Painel>
      ))}
    </div>
  );
}

/**
 * A tabela.
 *
 * <p>O cabecalho vem com as palavras de verdade, nao com blocos: elas nao dependem de
 * consulta nenhuma, entao esconde-las seria fingir uma espera que nao existe - e e o
 * que diz a quem chegou que esta no lugar certo enquanto o resto carrega.</p>
 */
export function EsqueletoDeTabela({
  colunas,
  linhas = 8,
  comPaginas = true,
}: {
  colunas: string[];
  linhas?: number;
  /** O rodape de paginacao mora dentro do mesmo painel nas tabelas do admin. */
  comPaginas?: boolean;
}) {
  return (
    <Painel className="overflow-hidden">
      <div className="overflow-x-auto">
        <table className="w-full min-w-3xl border-collapse text-left text-sm">
          <thead>
            <tr className="border-b border-borda-suave">
              {colunas.map((c, i) => (
                <th
                  key={c}
                  className={`px-5 py-3 font-medium text-texto-suave ${
                    i === colunas.length - 1 ? "text-right" : ""
                  }`}
                >
                  {c}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {Array.from({ length: linhas }, (_, l) => (
              <tr key={l} className="border-b border-borda-suave last:border-0">
                {colunas.map((c, i) => (
                  <td key={c} className="px-5 py-3.5">
                    {/*
                      A primeira coluna e mais larga e tem duas linhas em toda tabela
                      do painel - e o nome com o e-mail embaixo. As outras recebem uma
                      barra so, com larguras alternadas para a grade nao virar um
                      padrao de listras que o olho le como tabela de verdade.
                    */}
                    {i === 0 ? (
                      <>
                        <Bloco className="h-4 w-40 max-w-full" />
                        <Bloco className="mt-1.5 h-3 w-28 max-w-full" />
                      </>
                    ) : (
                      <Bloco
                        className={`h-4 ${LARGURAS[(l + i) % LARGURAS.length]} ${
                          i === colunas.length - 1 ? "ml-auto" : ""
                        }`}
                      />
                    )}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {comPaginas ? (
        <div className="flex items-center justify-between border-t border-borda-suave px-5 py-3">
          <Bloco className="h-3 w-28" />
        </div>
      ) : null}
    </Painel>
  );
}

/** Larguras que se alternam, para a tabela vazia nao parecer um codigo de barras. */
const LARGURAS = ["w-20", "w-14", "w-24", "w-16"];

/** Uma lista de cartoes empilhados: chamados, maquinas, cobrancas. */
export function EsqueletoDeLista({ itens = 5 }: { itens?: number }) {
  return (
    <Painel className="divide-y divide-borda-suave">
      {Array.from({ length: itens }, (_, i) => (
        <div key={i} className="flex items-center gap-4 px-5 py-4">
          <div className="min-w-0 flex-1">
            <Bloco className="h-4 w-56 max-w-full" />
            <Bloco className="mt-2 h-3 w-36 max-w-full" />
          </div>

          <Bloco className="h-6 w-16 shrink-0 rounded-md" />
        </div>
      ))}
    </Painel>
  );
}
