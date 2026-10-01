import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";

import { economiaDoAnual, PERGUNTAS, PLANOS, RECURSOS, TOTAL_OTIMIZACOES } from "./produto";

/**
 * O numero da propaganda contra o codigo que o cliente baixa.
 *
 * A landing afirma uma quantidade de otimizacoes. Esse tipo de numero envelhece calado:
 * alguem adiciona uma otimizacao no app, ninguem lembra da pagina, e o site passa a
 * dizer menos - ou, pior, mais - do que o produto entrega. Este teste le o catalogo em
 * C# e falha no dia em que os dois divergirem.
 */

/*
 * Os projetos .NET ainda se chamam `PhantonBoost.*`, com N - a grafia antiga. Renomear
 * pasta, projeto e namespace e um trabalho mecanico grande e sem efeito nenhum para
 * quem usa, entao fica para quando houver motivo. O que o cliente le ja diz Phantom.
 */
const CATALOGO = new URL("../../../../src/PhantonBoost.Tweaks/TweakCatalog.cs", import.meta.url);
const PERFIS = new URL("../../../../src/PhantonBoost.Gpu/GameProfileSpec.cs", import.meta.url);

/**
 * Conta o que o app registra de verdade.
 *
 * Contar classes `ITweak` no projeto inteiro daria outro numero: existe classe escrita
 * que nao entrou na lista. O que vale e o que o `Build` devolve.
 */
function otimizacoesDoApp(): number {
  const catalogo = readFileSync(CATALOGO, "utf8");
  const diretas = catalogo.match(/new\s+\w+Tweak\s*\(/g) ?? [];

  // Os perfis de driver entram por um spread sobre GameProfiles.All, entao aquele unico
  // `new NvidiaGameProfileTweak(...)` no texto vale por um perfil de cada jogo.
  const spread = /GameProfiles\.All\s*\.Select\(\s*\w+\s*=>\s*new\s+NvidiaGameProfileTweak/;
  expect(catalogo).toMatch(spread);

  const lista = readFileSync(PERFIS, "utf8").match(/All\s*\{\s*get;\s*}\s*=\s*\[([^\]]*)\]/);

  if (!lista) {
    throw new Error("Nao achei GameProfiles.All. O formato do arquivo mudou.");
  }

  const jogos = lista[1].split(",").filter((p) => p.trim().length > 0).length;

  expect(jogos).toBeGreaterThan(0);

  return diretas.length - 1 + jogos;
}

describe("o que a pagina afirma", () => {
  it("a quantidade de otimizacoes bate com o catalogo do app", () => {
    expect(TOTAL_OTIMIZACOES).toBe(otimizacoesDoApp());
  });

  /**
   * Preco inventado e o erro caro desta pagina: o que estiver escrito aqui e o que o
   * cliente vai cobrar na hora do pagamento. Enquanto nao houver preco definido, o
   * campo precisa continuar nulo - a tela sabe lidar com isso.
   */
  it("nenhum plano carrega preco chutado", () => {
    for (const plano of PLANOS) {
      expect(plano.centavos === null || plano.centavos > 0).toBe(true);
    }
  });

  it("a primeira pergunta e a de ban", () => {
    expect(PERGUNTAS[0].pergunta.toLowerCase()).toContain("ban");
  });

  it("nao ha recurso repetido no grid", () => {
    expect(new Set(RECURSOS.map((r) => r.nome)).size).toBe(RECURSOS.length);
  });

  /**
   * O grid dos recursos e uma folha quadriculada: as celulas ficam coladas e o fundo
   * aparece como linha de 1 px entre elas. Quando a quantidade nao fecha a ultima
   * fileira, o que sobra vira um retangulo cinza no canto - defeito que ninguem nota
   * ao adicionar um recurso, porque so aparece numa das duas larguras.
   */
  it("os recursos fecham a ultima fileira em duas e em tres colunas", () => {
    expect(RECURSOS.length % 6).toBe(0);
  });
});

describe("os precos", () => {
  it("os dois planos tem preco", () => {
    for (const plano of PLANOS) {
      expect(plano.centavos).toBeGreaterThan(0);
    }
  });

  /**
   * O selo de desconto sai da conta, nao de um texto fixo. Se um dia o anual passar
   * a custar mais que doze mensais, o selo tem de sumir em vez de anunciar
   * economia negativa.
   */
  it("a economia do anual bate com os precos", () => {
    const mensal = PLANOS.find((p) => p.id === "mensal")!.centavos!;
    const anual = PLANOS.find((p) => p.id === "anual")!.centavos!;

    expect(economiaDoAnual()).toBe(Math.round((1 - anual / (mensal * 12)) * 100));
    expect(economiaDoAnual()).toBeGreaterThan(0);
  });

  /** O que o cartao do anual promete por mes precisa bater com o que se paga. */
  it("o anual por mes confere com o total", () => {
    const anual = PLANOS.find((p) => p.id === "anual")!;
    const porMes = (anual.centavos! / 12 / 100).toFixed(2).replace(".", ",");

    expect(anual.inclui.some((l) => l.includes(porMes))).toBe(true);
  });
});
