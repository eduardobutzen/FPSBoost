import { eq, inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { ativacoes, db, licencas, usuarios } from "@/lib/db";
import { guardavel, sortear } from "@/lib/license/segredos";

import { diasAte, licencaAtual, maquinasDaConta, soltarMaquinaDaConta } from "./dados";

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

async function maquina(
  licencaId: string,
  apelido: string,
  mudancas: Partial<typeof ativacoes.$inferInsert> = {},
) {
  const [a] = await db
    .insert(ativacoes)
    .values({
      licencaId,
      impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
      apelido,
      tokenHash: guardavel(sortear()),
      ...mudancas,
    })
    .returning();

  return a;
}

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
  await db.delete(licencas).where(inArray(licencas.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("a licenca do painel", () => {
  it("conta sem assinatura nao quebra a tela", async () => {
    expect(await licencaAtual(await conta())).toBeNull();
    expect(await maquinasDaConta(await conta())).toEqual([]);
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

    expect((await licencaAtual(usuarioId))?.numero).toBe(longa.numero);
  });
});

describe("os computadores", () => {
  it("traz as maquinas ativas da licenca", async () => {
    const { usuarioId, licenca } = await comLicenca();
    await maquina(licenca.id, "PC da sala");
    await maquina(licenca.id, "Notebook");

    const lista = await maquinasDaConta(usuarioId);

    expect(lista).toHaveLength(2);
    expect(lista.map((m) => m.apelido)).toContain("PC da sala");
  });

  it("nao mostra maquina ja solta", async () => {
    const { usuarioId, licenca } = await comLicenca();
    const a = await maquina(licenca.id, "PC antigo");

    await db.update(ativacoes).set({ soltaEm: new Date() }).where(eq(ativacoes.id, a.id));

    expect(await maquinasDaConta(usuarioId)).toHaveLength(0);
  });

  /**
   * O selo "em uso" decide se o cliente acha que o app esta rodando naquela maquina.
   * Errar para mais e pior que errar para menos: veria "em uso" num PC que vendeu.
   */
  it("marca em uso so quem revalidou ha pouco", async () => {
    const { usuarioId, licenca } = await comLicenca();

    await maquina(licenca.id, "Jogando agora", { ultimoAcesso: new Date() });
    await maquina(licenca.id, "Parado", {
      ultimoAcesso: new Date(Date.now() - 5 * 3600_000),
    });

    const lista = await maquinasDaConta(usuarioId);
    const porApelido = Object.fromEntries(lista.map((m) => [m.apelido, m.emUso]));

    expect(porApelido["Jogando agora"]).toBe(true);
    expect(porApelido["Parado"]).toBe(false);
  });
});

describe("soltar maquina", () => {
  it("o dono solta a propria maquina", async () => {
    const { usuarioId, licenca } = await comLicenca();
    const a = await maquina(licenca.id, "PC da sala");

    expect(await soltarMaquinaDaConta(usuarioId, a.id)).toBe(true);
    expect(await maquinasDaConta(usuarioId)).toHaveLength(0);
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
    expect(await maquinasDaConta(vitima.usuarioId)).toHaveLength(1);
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

describe("dias restantes", () => {
  const agora = new Date("2026-09-30T12:00:00Z");

  it("conta os dias inteiros que faltam", () => {
    expect(diasAte(new Date("2026-10-07T12:00:00Z"), agora)).toBe(7);
  });

  /**
   * Arredonda para cima de proposito: enquanto sobrar qualquer fracao de dia o acesso
   * ainda vale, e mostrar zero para quem ainda esta pagando e informacao errada.
   */
  it("fracao de dia ainda conta como um dia", () => {
    expect(diasAte(new Date("2026-09-30T23:00:00Z"), agora)).toBe(1);
  });

  it("vencida da numero negativo, nao zero", () => {
    expect(diasAte(new Date("2026-09-28T12:00:00Z"), agora)).toBeLessThan(0);
  });
});
