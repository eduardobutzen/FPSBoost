import { inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { ativacoes, cobrancas, db, licencas, usuarios } from "@/lib/db";
import { sortear } from "@/lib/license/segredos";

import { carregarMetricas } from "./metricas";

/**
 * Os numeros da visao geral.
 *
 * <p>Este arquivo nasceu de um defeito: a versao anterior fazia doze consultas em
 * <code>Promise.all</code> e a pagina <b>travava para sempre</b> contra o pooler do
 * Supabase. Nenhum teste existia para pegar isso, e o sintoma no navegador era uma
 * tela que simplesmente nunca carregava.</p>
 *
 * <p>Agora existe: um teste que bate no banco de verdade com prazo curto falha se as
 * metricas voltarem a abrir muitas conexoes - travar e falhar, nao demorar.</p>
 */

const PREFIXO = "teste-metricas-";

afterAll(async () => {
  const doTeste = db
    .select({ id: usuarios.id })
    .from(usuarios)
    .where(like(usuarios.email, `${PREFIXO}%`));

  const suas = db
    .select({ id: licencas.id })
    .from(licencas)
    .where(inArray(licencas.usuarioId, doTeste));

  await db.delete(ativacoes).where(inArray(ativacoes.licencaId, suas));
  await db.delete(cobrancas).where(inArray(cobrancas.usuarioId, doTeste));
  await db.delete(licencas).where(inArray(licencas.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("as metricas do painel", () => {
  /**
   * O prazo e o teste.
   *
   * Dez segundos cobre a latencia de ida e volta ate o Oregon com folga de sobra. O
   * que ele nao cobre e uma tela que volte a espalhar consultas em paralelo - e era
   * exatamente isso que ninguem percebia.
   */
  it("responde rapido, sem espalhar consultas", async () => {
    const comecou = Date.now();
    const m = await carregarMetricas();

    expect(Date.now() - comecou).toBeLessThan(10_000);
    expect(m.receitaPorMes).toHaveLength(6);
  }, 15_000);

  it("conta o que foi criado", async () => {
    const antes = await carregarMetricas();

    const [u] = await db
      .insert(usuarios)
      .values({
        authId: crypto.randomUUID(),
        email: `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`,
      })
      .returning();

    const [l] = await db
      .insert(licencas)
      .values({
        usuarioId: u.id,
        numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
        plano: "mensal",
        maxMaquinas: 2,
        // Dentro da janela de sete dias: precisa aparecer no aviso de vencimento.
        validaAte: new Date(Date.now() + 3 * 864e5),
      })
      .returning();

    await db.insert(ativacoes).values({
      licencaId: l.id,
      impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
      apelido: "PC de teste",
    });

    await db.insert(cobrancas).values({
      usuarioId: u.id,
      provedor: "mercadopago",
      refExterna: `${PREFIXO}${crypto.randomUUID()}`,
      valorCentavos: 2990,
      moeda: "BRL",
      status: "aprovada",
      pagaEm: new Date(),
    });

    const depois = await carregarMetricas();

    expect(depois.clientes).toBe(antes.clientes + 1);
    expect(depois.clientesNovos30d).toBe(antes.clientesNovos30d + 1);
    expect(depois.licencasAtivas).toBe(antes.licencasAtivas + 1);
    expect(depois.vencendo7d).toBe(antes.vencendo7d + 1);
    expect(depois.maquinasAtivas).toBe(antes.maquinasAtivas + 1);
    expect(depois.receitaTotalCentavos).toBe(antes.receitaTotalCentavos + 2990);
    expect(depois.receita30dCentavos).toBe(antes.receita30dCentavos + 2990);
  }, 25_000);

  /** Mes sem venda precisa valer zero, nao sumir: a queda e o que se quer ver. */
  it("a serie traz os seis meses mesmo sem venda", async () => {
    const m = await carregarMetricas(new Date("2027-03-15T12:00:00Z"));

    expect(m.receitaPorMes.map((p) => p.mes)).toEqual([
      "2026-10",
      "2026-11",
      "2026-12",
      "2027-01",
      "2027-02",
      "2027-03",
    ]);
  }, 15_000);
});
