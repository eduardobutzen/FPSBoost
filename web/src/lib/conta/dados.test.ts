import { eq, inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { ativacoes, db, licencas, usuarios } from "@/lib/db";
import { guardavel, sortear } from "@/lib/license/segredos";

import { carregarPainel, soltarMaquinaDaConta } from "./dados";

/**
 * A area do cliente, contra o Postgres de verdade.
 *
 * O teste que justifica este arquivo e o de dono: uma tela que solta maquina por
 * identificador precisa provar que o identificador de outra pessoa nao serve. Esse
 * tipo de falha nao aparece no caminho feliz - so quem procura encontra.
 */

const PREFIXO = "teste-conta-";

async function conta() {
  const [u] = await db
    .insert(usuarios)
    .values({
      authId: crypto.randomUUID(),
      email: `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`,
    })
    .returning();

  return u.id;
}

async function comLicenca(mudancas: Partial<typeof licencas.$inferInsert> = {}) {
  const usuarioId = await conta();

  const [l] = await db
    .insert(licencas)
    .values({
      usuarioId,
      numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
      plano: "anual",
      maxMaquinas: 2,
      validaAte: new Date(Date.now() + 90 * 864e5),
      ...mudancas,
    })
    .returning();

  return { usuarioId, licenca: l };
}

async function maquina(licencaId: string, apelido: string) {
  const [a] = await db
    .insert(ativacoes)
    .values({
      licencaId,
      impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
      apelido,
      tokenHash: guardavel(sortear()),
    })
    .returning();

  return a;
}

afterAll(async () => {
  const doTeste = db
    .select({ id: usuarios.id })
    .from(usuarios)
    .where(like(usuarios.email, `${PREFIXO}%`));

  const suas = db.select({ id: licencas.id }).from(licencas).where(inArray(licencas.usuarioId, doTeste));

  await db.delete(ativacoes).where(inArray(ativacoes.licencaId, suas));
  await db.delete(licencas).where(inArray(licencas.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("carregar o painel", () => {
  it("conta sem assinatura nao quebra a tela", async () => {
    const painel = await carregarPainel(await conta());

    expect(painel.licenca).toBeNull();
  });

  it("traz licenca e maquinas ativas", async () => {
    const { usuarioId, licenca } = await comLicenca();
    await maquina(licenca.id, "PC da sala");
    await maquina(licenca.id, "Notebook");

    const painel = await carregarPainel(usuarioId);

    expect(painel.licenca?.numero).toBe(licenca.numero);
    expect(painel.licenca?.maquinas).toHaveLength(2);
    expect(painel.licenca?.maquinas.map((m) => m.apelido)).toContain("PC da sala");
  });

  it("nao mostra maquina ja solta", async () => {
    const { usuarioId, licenca } = await comLicenca();
    const a = await maquina(licenca.id, "PC antigo");

    await db.update(ativacoes).set({ soltaEm: new Date() }).where(eq(ativacoes.id, a.id));

    expect((await carregarPainel(usuarioId)).licenca?.maquinas).toHaveLength(0);
  });

  /**
   * A mesma ordem do servico de licenca. Sem isso a tela mostraria uma licenca e o app
   * usaria outra, e o cliente veria numeros que nao batem.
   */
  it("com mais de uma licenca, escolhe a que vale mais tempo", async () => {
    const { usuarioId } = await comLicenca({ validaAte: new Date(Date.now() + 10 * 864e5) });

    const [longa] = await db
      .insert(licencas)
      .values({
        usuarioId,
        numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
        plano: "anual",
        maxMaquinas: 2,
        validaAte: new Date(Date.now() + 400 * 864e5),
      })
      .returning();

    expect((await carregarPainel(usuarioId)).licenca?.numero).toBe(longa.numero);
  });
});

describe("soltar maquina", () => {
  it("o dono solta a propria maquina", async () => {
    const { usuarioId, licenca } = await comLicenca();
    const a = await maquina(licenca.id, "PC da sala");

    expect(await soltarMaquinaDaConta(usuarioId, a.id)).toBe(true);
    expect((await carregarPainel(usuarioId)).licenca?.maquinas).toHaveLength(0);
  });

  /**
   * O teste que justifica este arquivo. O identificador da ativacao vai no formulario
   * e volta do navegador: se a checagem de dono nao existisse, trocar esse valor na
   * requisicao soltaria a maquina de qualquer cliente.
   */
  it("estranho NAO solta a maquina de outro", async () => {
    const vitima = await comLicenca();
    const atacante = await comLicenca();

    const alvo = await maquina(vitima.licenca.id, "PC da vitima");

    expect(await soltarMaquinaDaConta(atacante.usuarioId, alvo.id)).toBe(false);

    // E continua la, de verdade - nao basta a funcao devolver false.
    const painel = await carregarPainel(vitima.usuarioId);
    expect(painel.licenca?.maquinas).toHaveLength(1);
  });

  it("soltar tambem apaga a credencial da maquina", async () => {
    const { usuarioId, licenca } = await comLicenca();
    const a = await maquina(licenca.id, "PC da sala");

    await soltarMaquinaDaConta(usuarioId, a.id);

    const [depois] = await db.select().from(ativacoes).where(eq(ativacoes.id, a.id));

    // Sem isso a maquina solta continuaria revalidando com o token que ja tinha.
    expect(depois.tokenHash).toBeNull();
  });

  it("identificador inventado nao derruba nada", async () => {
    const { usuarioId } = await comLicenca();

    expect(await soltarMaquinaDaConta(usuarioId, crypto.randomUUID())).toBe(false);
  });
});
