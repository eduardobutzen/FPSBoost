import { desc, eq, inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { ativacoes, db, licencas, registroAcoes, usuarios } from "@/lib/db";
import { guardavel, sortear } from "@/lib/license/segredos";

import {
  criarLicenca,
  editarUsuario,
  resetarHwid,
  estenderLicenca,
  fichaDoCliente,
  listarClientes,
  mudarEstadoDaLicenca,
  mudarVagas,
  soltarMaquina,
} from "./clientes";

/**
 * As acoes do administrador, contra o Postgres de verdade.
 *
 * <p>Duas propriedades valem mais que as outras aqui: a conta da extensao de validade
 * (errar nela da ou tira dias de quem pagou, calado) e o rastro (sem ele nao ha como
 * provar nada depois).</p>
 */

const PREFIXO = "teste-admin-";
const ADMIN = "00000000-0000-4000-8000-000000000000";

async function conta(papel: "cliente" | "admin" = "cliente") {
  const [u] = await db
    .insert(usuarios)
    .values({
      authId: crypto.randomUUID(),
      email: `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`,
      papel,
    })
    .returning();

  return u;
}

async function comLicenca(mudancas: Partial<typeof licencas.$inferInsert> = {}) {
  const usuario = await conta();

  const [l] = await db
    .insert(licencas)
    .values({
      usuarioId: usuario.id,
      numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
      plano: "mensal",
      maxMaquinas: 2,
      validaAte: new Date(Date.now() + 30 * 864e5),
      ...mudancas,
    })
    .returning();

  return { usuario, licenca: l };
}

/** O administrador que assina as acoes. Precisa existir: autorId e chave estrangeira. */
async function administrador() {
  const [existente] = await db.select().from(usuarios).where(eq(usuarios.id, ADMIN)).limit(1);

  if (existente) {
    return existente.id;
  }

  const [novo] = await db
    .insert(usuarios)
    .values({
      id: ADMIN,
      authId: crypto.randomUUID(),
      email: `${PREFIXO}dono@exemplo.invalido`,
      papel: "admin",
    })
    .returning();

  return novo.id;
}

async function ultimoRegistro(alvo: string) {
  const [linha] = await db
    .select()
    .from(registroAcoes)
    .where(eq(registroAcoes.alvo, alvo))
    .orderBy(desc(registroAcoes.em))
    .limit(1);

  return linha;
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
  await db.delete(registroAcoes).where(inArray(registroAcoes.autorId, doTeste));
  await db.delete(licencas).where(inArray(licencas.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("criar licenca", () => {
  it("cria ativa, com numero no formato que o cliente dita", async () => {
    const autor = await administrador();
    const usuario = await conta();

    const r = await criarLicenca(autor, usuario.id, {
      plano: "anual",
      maxMaquinas: 3,
      dias: 365,
    });

    expect(r.ok).toBe(true);

    if (!r.ok) return;

    // Sem I, L, O e U: o numero existe para ser ditado num chamado.
    expect(r.numero).toMatch(/^PB(-[0-9A-HJ-KM-NP-TV-Z]{4}){4}$/);

    const ficha = await fichaDoCliente(usuario.id);

    expect(ficha?.licenca?.status).toBe("ativa");
    expect(ficha?.licenca?.maxMaquinas).toBe(3);
    expect(ficha?.licenca?.vigente).toBe(true);

    const linha = await ultimoRegistro(r.numero);
    expect(linha.acao).toBe("licenca.criar");
  });

  /**
   * Duas licencas na mesma conta viram um numero na tela do cliente e outro no
   * chamado: a area dele mostra a de maior validade, e ninguem sabe qual e qual.
   */
  it("recusa a segunda licenca na mesma conta", async () => {
    const autor = await administrador();
    const { usuario } = await comLicenca();

    const r = await criarLicenca(autor, usuario.id, {
      plano: "anual",
      maxMaquinas: 2,
      dias: 365,
    });

    expect(r.ok).toBe(false);
    expect(!r.ok && r.motivo).toBe("ja-tem");
  });

  it("recusa numero de computadores e prazo absurdos", async () => {
    const autor = await administrador();
    const usuario = await conta();

    const base = { plano: "anual" as const, maxMaquinas: 2, dias: 365 };

    expect((await criarLicenca(autor, usuario.id, { ...base, maxMaquinas: 0 })).ok).toBe(false);
    expect((await criarLicenca(autor, usuario.id, { ...base, maxMaquinas: 99 })).ok).toBe(false);
    expect((await criarLicenca(autor, usuario.id, { ...base, dias: 0 })).ok).toBe(false);
    expect((await criarLicenca(autor, usuario.id, { ...base, dias: 99999 })).ok).toBe(false);

    // E nenhuma delas deixou licenca pela metade.
    expect((await fichaDoCliente(usuario.id))?.licenca).toBeNull();
  });

  it("conta que nao existe nao vira licenca orfa", async () => {
    const autor = await administrador();

    const r = await criarLicenca(autor, crypto.randomUUID(), {
      plano: "anual",
      maxMaquinas: 2,
      dias: 365,
    });

    expect(!r.ok && r.motivo).toBe("sem-conta");
  });
});

describe("estender a validade", () => {
  /**
   * O caso comum: a licenca ainda vale e o cliente ganha dias. Somar a partir de hoje
   * aqui engoliria o tempo que ele ja tinha pago.
   */
  it("licenca em vigor soma a partir do vencimento", async () => {
    const autor = await administrador();
    const vence = new Date("2027-01-10T12:00:00Z");
    const { licenca } = await comLicenca({ validaAte: vence });

    const nova = await estenderLicenca(autor, licenca.id, 7, new Date("2027-01-01T12:00:00Z"));

    expect(nova?.toISOString()).toBe("2027-01-17T12:00:00.000Z");
  });

  /**
   * O caso que engana: a licenca ja venceu ha meses. Somar a partir do vencimento
   * daria sete dias que ja passaram - o cliente pagaria e continuaria sem acesso.
   */
  it("licenca vencida soma a partir de hoje", async () => {
    const autor = await administrador();
    const agora = new Date("2027-06-01T12:00:00Z");
    const { licenca } = await comLicenca({ validaAte: new Date("2027-01-01T12:00:00Z") });

    const nova = await estenderLicenca(autor, licenca.id, 7, agora);

    expect(nova?.toISOString()).toBe("2027-06-08T12:00:00.000Z");
  });

  it("numero negativo encurta", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca({ validaAte: new Date("2027-01-10T12:00:00Z") });

    const nova = await estenderLicenca(autor, licenca.id, -3, new Date("2027-01-01T12:00:00Z"));

    expect(nova?.toISOString()).toBe("2027-01-07T12:00:00.000Z");
  });

  it("zero nao mexe em nada", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    expect(await estenderLicenca(autor, licenca.id, 0)).toBeNull();
  });

  it("guarda no registro de onde para onde foi", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca({ validaAte: new Date("2027-01-10T12:00:00Z") });

    await estenderLicenca(autor, licenca.id, 7, new Date("2027-01-01T12:00:00Z"));

    const linha = await ultimoRegistro(licenca.numero);
    const detalhe = linha.detalhe as { dias: number; de: string; para: string };

    expect(linha.acao).toBe("licenca.estender");
    expect(detalhe.dias).toBe(7);
    expect(detalhe.de).toBe("2027-01-10T12:00:00.000Z");
  });
});

describe("mudar o estado da licenca", () => {
  it("suspende e registra o estado anterior", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    expect(await mudarEstadoDaLicenca(autor, licenca.id, "suspensa")).toBe(true);

    const [depois] = await db.select().from(licencas).where(eq(licencas.id, licenca.id));
    expect(depois.status).toBe("suspensa");

    // Sem o "de", desfazer um engano exigiria adivinhar o que estava la antes.
    const linha = await ultimoRegistro(licenca.numero);
    expect(linha.acao).toBe("licenca.suspender");
    expect((linha.detalhe as { de: string }).de).toBe("ativa");
  });

  it("licenca que nao existe devolve false sem registrar nada", async () => {
    const autor = await administrador();

    expect(await mudarEstadoDaLicenca(autor, crypto.randomUUID(), "suspensa")).toBe(false);
  });
});

describe("limite de computadores", () => {
  /** Zero trancaria o cliente para fora da propria licenca, sem aviso nenhum. */
  it("recusa zero e numero negativo", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    expect(await mudarVagas(autor, licenca.id, 0)).toBe(false);
    expect(await mudarVagas(autor, licenca.id, -1)).toBe(false);

    const [depois] = await db.select().from(licencas).where(eq(licencas.id, licenca.id));
    expect(depois.maxMaquinas).toBe(2);
  });

  it("recusa numero absurdo", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    expect(await mudarVagas(autor, licenca.id, 500)).toBe(false);
  });

  it("aceita um valor razoavel e registra", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    expect(await mudarVagas(autor, licenca.id, 5)).toBe(true);

    const [depois] = await db.select().from(licencas).where(eq(licencas.id, licenca.id));
    expect(depois.maxMaquinas).toBe(5);

    const linha = await ultimoRegistro(licenca.numero);
    expect(linha.acao).toBe("licenca.vagas");
  });
});

describe("soltar maquina pelo admin", () => {
  it("solta e apaga a credencial", async () => {
    const autor = await administrador();
    const { licenca } = await comLicenca();

    const [m] = await db
      .insert(ativacoes)
      .values({
        licencaId: licenca.id,
        impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
        apelido: "PC do chamado",
        tokenHash: guardavel(sortear()),
      })
      .returning();

    expect(await soltarMaquina(autor, m.id)).toBe(true);

    const [depois] = await db.select().from(ativacoes).where(eq(ativacoes.id, m.id));

    expect(depois.soltaEm).not.toBeNull();
    // Sem isto a maquina solta continuaria revalidando com o token que ja tinha.
    expect(depois.tokenHash).toBeNull();
  });
});

describe("resetar o HWID", () => {
  async function comMaquina(licencaId: string, apelido: string) {
    const [m] = await db
      .insert(ativacoes)
      .values({
        licencaId,
        impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
        apelido,
        tokenHash: guardavel(sortear()),
      })
      .returning();

    return m;
  }

  /**
   * Solta todas de uma vez. Com uma vaga por conta, escolher qual linha e a antiga e
   * uma pergunta sem resposta para quem esta atendendo o chamado.
   */
  it("solta tudo e apaga as credenciais", async () => {
    const autor = await administrador();
    const { usuario, licenca } = await comLicenca({ maxMaquinas: 2 });

    const a = await comMaquina(licenca.id, "PC velho");
    const b = await comMaquina(licenca.id, "PC novo");

    expect(await resetarHwid(autor, usuario.id)).toBe(2);

    for (const m of [a, b]) {
      const [depois] = await db.select().from(ativacoes).where(eq(ativacoes.id, m.id));
      expect(depois.soltaEm).not.toBeNull();
      expect(depois.tokenHash).toBeNull();
    }

    const linha = await ultimoRegistro(licenca.numero);
    expect(linha.acao).toBe("hwid.resetar");
    expect((linha.detalhe as { maquinas: number }).maquinas).toBe(2);
  });

  /** Zero significa que a vaga ja estava livre - o problema do cliente e outro. */
  it("sem maquina autorizada devolve zero e nao registra nada", async () => {
    const autor = await administrador();
    const { usuario, licenca } = await comLicenca();

    expect(await resetarHwid(autor, usuario.id)).toBe(0);
    expect(await ultimoRegistro(licenca.numero)).toBeUndefined();
  });

  it("conta sem licenca nao quebra", async () => {
    const autor = await administrador();
    const usuario = await conta();

    expect(await resetarHwid(autor, usuario.id)).toBe(0);
  });
});

describe("editar os dados de um usuario", () => {
  it("salva nome, e-mail e papel", async () => {
    const autor = await administrador();
    const alvo = await conta();
    const novo = `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`;

    const r = await editarUsuario(
      autor,
      alvo.id,
      { nome: "Nome Novo", email: novo, papel: "admin" },
      async () => true,
    );

    expect(r.ok).toBe(true);

    const [depois] = await db.select().from(usuarios).where(eq(usuarios.id, alvo.id));

    expect(depois.nome).toBe("Nome Novo");
    expect(depois.email).toBe(novo);
    expect(depois.papel).toBe("admin");
  });

  /**
   * O e-mail e o login. Se o servico de autenticacao recusar a troca, a nossa coluna
   * nao pode mudar: a pessoa entraria com um endereco e apareceria com outro.
   */
  it("login recusado deixa tudo como estava", async () => {
    const autor = await administrador();
    const alvo = await conta();

    const r = await editarUsuario(
      autor,
      alvo.id,
      { nome: "Tentativa", email: `${PREFIXO}outro@exemplo.invalido`, papel: "cliente" },
      async () => false,
    );

    expect(!r.ok && r.motivo).toBe("login");

    const [depois] = await db.select().from(usuarios).where(eq(usuarios.id, alvo.id));

    expect(depois.email).toBe(alvo.email);
    expect(depois.nome).toBe(alvo.nome);
  });

  /**
   * Um administrador que se rebaixa perde o painel na mesma requisicao. Se for o
   * unico, a recuperacao passaria a exigir abrir o banco na mao.
   */
  it("administrador NAO tira o proprio papel", async () => {
    const autor = await administrador();

    const r = await editarUsuario(
      autor,
      autor,
      { nome: "Dono", email: `${PREFIXO}dono@exemplo.invalido`, papel: "cliente" },
      async () => true,
    );

    expect(!r.ok && r.motivo).toBe("ultimo-admin");

    const [depois] = await db.select().from(usuarios).where(eq(usuarios.id, autor));
    expect(depois.papel).toBe("admin");
  });

  it("recusa e-mail sem cara de e-mail e nome em branco", async () => {
    const autor = await administrador();
    const alvo = await conta();

    const base = { nome: "Alguem", email: alvo.email, papel: "cliente" as const };

    expect((await editarUsuario(autor, alvo.id, { ...base, email: "sem-arroba" })).ok).toBe(false);
    expect((await editarUsuario(autor, alvo.id, { ...base, email: "a@b" })).ok).toBe(false);
    expect((await editarUsuario(autor, alvo.id, { ...base, nome: "   " })).ok).toBe(false);
  });

  it("conta que nao existe devolve sem-conta", async () => {
    const autor = await administrador();

    const r = await editarUsuario(autor, crypto.randomUUID(), {
      nome: "X",
      email: "x@exemplo.invalido",
      papel: "cliente",
    });

    expect(!r.ok && r.motivo).toBe("sem-conta");
  });
});

describe("a lista de clientes", () => {
  /**
   * Um cliente com duas licencas aparecia duas vezes antes do filtro por id na juncao
   * - e a paginacao passava a contar errado junto.
   */
  it("cliente com duas licencas aparece uma vez so", async () => {
    const { usuario, licenca } = await comLicenca({
      validaAte: new Date(Date.now() + 10 * 864e5),
    });

    await db.insert(licencas).values({
      usuarioId: usuario.id,
      numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
      plano: "anual",
      maxMaquinas: 3,
      validaAte: new Date(Date.now() + 400 * 864e5),
    });

    const pagina = await listarClientes(usuario.email);
    const minhas = pagina.linhas.filter((l) => l.id === usuario.id);

    expect(minhas).toHaveLength(1);
    // E a que vale mais tempo, a mesma que o cliente ve na area dele.
    expect(minhas[0].numero).not.toBe(licenca.numero);
  });

  it("acha pelo numero da licenca, que e o que o cliente cita", async () => {
    const { usuario, licenca } = await comLicenca();

    const pagina = await listarClientes(licenca.numero);

    expect(pagina.linhas.map((l) => l.id)).toContain(usuario.id);
  });

  it("conta sem licenca aparece na lista", async () => {
    const usuario = await conta();

    const pagina = await listarClientes(usuario.email);

    expect(pagina.linhas).toHaveLength(1);
    expect(pagina.linhas[0].numero).toBeNull();
  });
});

describe("a ficha do cliente", () => {
  it("traz licenca, maquinas e cobrancas", async () => {
    const { usuario, licenca } = await comLicenca();

    await db.insert(ativacoes).values({
      licencaId: licenca.id,
      impressaoDigital: crypto.randomUUID().replace(/-/g, "").slice(0, 32),
      apelido: "PC da sala",
      tokenHash: guardavel(sortear()),
    });

    const ficha = await fichaDoCliente(usuario.id);

    expect(ficha?.licenca?.numero).toBe(licenca.numero);
    expect(ficha?.maquinas).toHaveLength(1);
    expect(ficha?.cobrancas).toEqual([]);
  });

  it("identificador inventado devolve nulo em vez de quebrar", async () => {
    expect(await fichaDoCliente(crypto.randomUUID())).toBeNull();
  });
});
