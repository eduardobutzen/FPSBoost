import { eq, inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { ativacoes, autorizacoes, db, licencas, usuarios } from "@/lib/db";

import { desafioDe, sortear } from "./segredos";
import {
  perfilDoDispositivo,
  registrarAutorizacao,
  revalidar,
  soltar,
  trocarAutorizacao,
} from "./servico";
import { conferirToken } from "./token";

/**
 * Ponta a ponta contra o Postgres de verdade.
 *
 * Banco falso nao pegaria restricao unica, upsert, fuso de data nem tipo de coluna. Em
 * troca, este arquivo precisa limpar o que cria: tudo leva o prefixo `teste-e2e-` no
 * e-mail, e a limpeza apaga por esse prefixo - inclusive sobras de uma execucao que
 * tenha morrido no meio.
 */

const PREFIXO = "teste-e2e-";
const publica = process.env.LICENSE_PUBLIC_KEY_SPKI_B64!;

const PC_1 = "a".repeat(32);
const PC_2 = "b".repeat(32);
const PC_3 = "c".repeat(32);

/**
 * Conta nova a cada caso.
 *
 * Compartilhar uma conta entre os testes fazia um gastar as vagas de maquina do outro,
 * e o resultado dependia da ordem de execucao - o pior tipo de teste, porque falha
 * junto sem apontar a causa.
 */
async function novaConta(): Promise<string> {
  const [linha] = await db
    .insert(usuarios)
    .values({
      authId: crypto.randomUUID(),
      email: `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`,
      nome: "Teste ponta a ponta",
    })
    .returning();

  return linha.id;
}

async function criarLicenca(mudancas: Partial<typeof licencas.$inferInsert> = {}) {
  const usuarioId = await novaConta();

  const [linha] = await db
    .insert(licencas)
    .values({
      usuarioId,
      numero: "PB-" + sortear().slice(0, 12).toUpperCase(),
      plano: "mensal",
      maxMaquinas: 2,
      validaAte: new Date(Date.now() + 30 * 864e5),
      ...mudancas,
    })
    .returning();

  return linha;
}

/** Faz o caminho que o navegador faria, e devolve o que o app receberia. */
async function autorizar(
  usuarioId: string,
  impressaoDigital: string,
  apelido: string | null = null,
) {
  const verificador = sortear();
  const codigo = await registrarAutorizacao(
    usuarioId, desafioDe(verificador), impressaoDigital, apelido);

  return { codigo, verificador };
}

async function ativar(usuarioId: string, impressaoDigital: string, apelido: string | null = null) {
  const { codigo, verificador } = await autorizar(usuarioId, impressaoDigital, apelido);

  return trocarAutorizacao(codigo, verificador, impressaoDigital);
}

/** O token do dispositivo, quando a ativacao deu certo. */
function tokenDe(r: Awaited<ReturnType<typeof ativar>>): string {
  if (!r.ok || !r.tokenDispositivo) {
    throw new Error("A ativacao nao devolveu token de dispositivo.");
  }

  return r.tokenDispositivo;
}

afterAll(async () => {
  // Em lote, com subconsulta: a versao anterior apagava conta por conta, e como agora
  // cada teste cria a sua, viraram dezenas de idas e voltas ate o banco - que fica em
  // outro continente. O gancho estourava o tempo antes de terminar.
  //
  // A ordem e explicita porque a chave estrangeira e restrict de proposito: ninguem
  // deve conseguir apagar um cliente que ainda tem licenca viva por acidente.
  const doTeste = db
    .select({ id: usuarios.id })
    .from(usuarios)
    .where(like(usuarios.email, `${PREFIXO}%`));

  const suasLicencas = db
    .select({ id: licencas.id })
    .from(licencas)
    .where(inArray(licencas.usuarioId, doTeste));

  await db.delete(ativacoes).where(inArray(ativacoes.licencaId, suasLicencas));
  await db.delete(autorizacoes).where(inArray(autorizacoes.usuarioId, doTeste));
  await db.delete(licencas).where(inArray(licencas.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("trocar a autorizacao", () => {
  it("entrega token offline e token do dispositivo", async () => {
    const licenca = await criarLicenca();
    const r = await ativar(licenca.usuarioId, PC_1, "PC da sala");

    expect(r.ok).toBe(true);

    if (!r.ok) return;

    expect(r.tokenDispositivo).toBeTruthy();
    expect((await conferirToken(r.token, publica, { fingerprint: PC_1 })).valido).toBe(true);
    expect(r.maquinasUsadas).toBe(1);
    expect(r.numero).toBe(licenca.numero);
  });

  it("conta sem assinatura nao ativa nada", async () => {
    const r = await ativar(await novaConta(), PC_1);

    expect(r.ok).toBe(false);
    expect(!r.ok && r.codigo).toBe("sem-licenca");
  });

  /** O codigo viaja pela barra de enderecos; sozinho, nao pode valer nada. */
  it("codigo sem o verificador certo nao serve", async () => {
    const licenca = await criarLicenca();
    const { codigo } = await autorizar(licenca.usuarioId, PC_1);

    const r = await trocarAutorizacao(codigo, sortear(), PC_1);

    expect(!r.ok && r.codigo).toBe("codigo-invalido");
  });

  /** Codigo capturado nao pode ativar outro PC. */
  it("codigo criado para uma maquina nao ativa outra", async () => {
    const licenca = await criarLicenca();
    const { codigo, verificador } = await autorizar(licenca.usuarioId, PC_1);

    const r = await trocarAutorizacao(codigo, verificador, PC_2);

    expect(!r.ok && r.codigo).toBe("outra-maquina");
  });

  it("codigo e de uso unico", async () => {
    const licenca = await criarLicenca();
    const { codigo, verificador } = await autorizar(licenca.usuarioId, PC_1);

    expect((await trocarAutorizacao(codigo, verificador, PC_1)).ok).toBe(true);

    const segunda = await trocarAutorizacao(codigo, verificador, PC_1);

    expect(!segunda.ok && segunda.codigo).toBe("codigo-usado");
  });

  it("codigo vencido nao serve", async () => {
    const licenca = await criarLicenca();
    const { codigo, verificador } = await autorizar(licenca.usuarioId, PC_1);

    const daquiUmaHora = new Date(Date.now() + 3600_000);
    const r = await trocarAutorizacao(codigo, verificador, PC_1, daquiUmaHora);

    expect(!r.ok && r.codigo).toBe("codigo-expirado");
  });

  it("codigo inventado nao serve", async () => {
    await criarLicenca();
    const r = await trocarAutorizacao(sortear(), sortear(), PC_1);

    expect(!r.ok && r.codigo).toBe("codigo-invalido");
  });

  it("recusa a terceira maquina", async () => {
    const licenca = await criarLicenca();

    await ativar(licenca.usuarioId, PC_1);
    await ativar(licenca.usuarioId, PC_2);

    const r = await ativar(licenca.usuarioId, PC_3);

    expect(!r.ok && r.codigo).toBe("sem-vagas");
  });

  /**
   * Recusa por falta de vaga nao queima o codigo: obrigar o cliente a refazer o
   * caminho pelo navegador depois de soltar uma maquina seria atrito gratuito.
   */
  it("recusa por falta de vaga nao gasta o codigo", async () => {
    const licenca = await criarLicenca();

    const primeira = await ativar(licenca.usuarioId, PC_1);
    await ativar(licenca.usuarioId, PC_2);

    const { codigo, verificador } = await autorizar(licenca.usuarioId, PC_3);
    expect((await trocarAutorizacao(codigo, verificador, PC_3)).ok).toBe(false);

    // O cliente solta uma e tenta de novo com o MESMO codigo.
    await soltar(tokenDe(primeira), PC_1);

    expect((await trocarAutorizacao(codigo, verificador, PC_3)).ok).toBe(true);
  });

  it("reautorizar a mesma maquina nao consome vaga", async () => {
    const licenca = await criarLicenca();

    await ativar(licenca.usuarioId, PC_1);
    const r = await ativar(licenca.usuarioId, PC_1);

    expect(r.ok && r.maquinasUsadas).toBe(1);
    expect(await db.select().from(ativacoes).where(eq(ativacoes.licencaId, licenca.id))).toHaveLength(1);
  });

  it("recusa licenca suspensa", async () => {
    const licenca = await criarLicenca({ status: "suspensa" });
    const r = await ativar(licenca.usuarioId, PC_1);

    expect(!r.ok && r.codigo).toBe("licenca-suspensa");
  });

  it("recusa licenca vencida", async () => {
    const licenca = await criarLicenca({ validaAte: new Date(Date.now() - 864e5) });
    const r = await ativar(licenca.usuarioId, PC_1);

    expect(!r.ok && r.codigo).toBe("licenca-vencida");
  });
});

describe("revalidar", () => {
  it("renova com o token do dispositivo", async () => {
    const licenca = await criarLicenca();
    const token = tokenDe(await ativar(licenca.usuarioId, PC_1));

    const r = await revalidar(token, PC_1);

    expect(r.ok).toBe(true);
    expect(r.ok && (await conferirToken(r.token, publica, { fingerprint: PC_1 })).valido).toBe(true);

    // A revalidacao nao devolve token de dispositivo: o app ja tem o dele.
    expect(r.ok && r.tokenDispositivo).toBeUndefined();
  });

  it("token inventado nao revalida", async () => {
    const licenca = await criarLicenca();
    await ativar(licenca.usuarioId, PC_1);

    const r = await revalidar(sortear(), PC_1);

    expect(!r.ok && r.codigo).toBe("maquina-desconhecida");
  });

  /** Token certo em outra maquina nao vale: ele e do par, nao do cliente. */
  it("token de uma maquina nao vale em outra", async () => {
    const licenca = await criarLicenca();
    const token = tokenDe(await ativar(licenca.usuarioId, PC_1));

    const r = await revalidar(token, PC_2);

    expect(!r.ok && r.codigo).toBe("maquina-desconhecida");
  });

  it("maquina solta para de revalidar", async () => {
    const licenca = await criarLicenca();
    const token = tokenDe(await ativar(licenca.usuarioId, PC_1));

    await soltar(token, PC_1);

    expect(!(await revalidar(token, PC_1)).ok).toBe(true);
  });
});

describe("soltar", () => {
  it("libera a vaga", async () => {
    const licenca = await criarLicenca();
    const token = tokenDe(await ativar(licenca.usuarioId, PC_1));
    await ativar(licenca.usuarioId, PC_2);

    const r = await soltar(token, PC_1);

    expect(r.ok && r.vagasLivres).toBe(1);
    expect((await ativar(licenca.usuarioId, PC_3)).ok).toBe(true);
  });

  it("soltar duas vezes nao e erro", async () => {
    const licenca = await criarLicenca();
    const token = tokenDe(await ativar(licenca.usuarioId, PC_1));

    await soltar(token, PC_1);

    expect((await soltar(token, PC_1)).ok).toBe(true);
  });
});

describe("o perfil que o app mostra", () => {
  it("devolve o nome e a foto do dono da maquina", async () => {
    const licenca = await criarLicenca();

    await db
      .update(usuarios)
      .set({ nome: "Eduardo", avatarUrl: "https://exemplo.invalido/foto.png" })
      .where(eq(usuarios.id, licenca.usuarioId));

    const r = await ativar(licenca.usuarioId, PC_1, "PC da sala");

    const perfil = await perfilDoDispositivo(tokenDe(r), PC_1);

    expect(perfil?.nome).toBe("Eduardo");
    expect(perfil?.avatarUrl).toBe("https://exemplo.invalido/foto.png");
  });

  /**
   * O que justifica este bloco. A impressao digital viaja no pedido e qualquer um
   * pode copia-la de uma captura de tela; o que prova a posse da maquina e o token.
   * Sem esta checagem, saber a impressao de alguem revelaria o nome e a foto dele.
   */
  it("token errado NAO devolve perfil", async () => {
    const licenca = await criarLicenca();
    const r = await ativar(licenca.usuarioId, PC_1);

    expect(tokenDe(r)).toBeTruthy();
    expect(await perfilDoDispositivo(sortear(), PC_1)).toBeNull();
  });

  it("maquina solta deixa de ter perfil", async () => {
    const licenca = await criarLicenca();
    const r = await ativar(licenca.usuarioId, PC_1);
    const token = tokenDe(r);

    expect(await perfilDoDispositivo(token, PC_1)).not.toBeNull();

    await soltar(token, PC_1);

    expect(await perfilDoDispositivo(token, PC_1)).toBeNull();
  });

  it("maquina que nunca foi autorizada nao existe", async () => {
    expect(await perfilDoDispositivo(sortear(), PC_3)).toBeNull();
  });
});
