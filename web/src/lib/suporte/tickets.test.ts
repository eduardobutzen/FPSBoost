import { eq, inArray, like } from "drizzle-orm";
import { afterAll, describe, expect, it } from "vitest";

import { db, mensagens, tickets, usuarios } from "@/lib/db";

import {
  abrirTicket,
  conversa,
  ehDono,
  filaDeTickets,
  listarMensagens,
  MAX_ABERTOS_POR_CLIENTE,
  mudarStatus,
  quantosAbertos,
  responder,
  ticketsDoCliente,
} from "./tickets";

/**
 * Os chamados, contra o Postgres de verdade.
 *
 * <p>O teste que justifica este arquivo e o de dono: a tela do cliente recebe o id do
 * chamado pela barra de enderecos, e trocar esse id nao pode abrir a conversa de
 * outra pessoa - que, num suporte, contem numero de licenca, e-mail e o que o cliente
 * contou de si.</p>
 */

const PREFIXO = "teste-ticket-";

async function conta(nome = "Cliente") {
  const [u] = await db
    .insert(usuarios)
    .values({
      authId: crypto.randomUUID(),
      email: `${PREFIXO}${crypto.randomUUID()}@exemplo.invalido`,
      nome,
    })
    .returning();

  return u;
}

async function comTicket(usuarioId: string, titulo = "Troquei a placa de video") {
  const r = await abrirTicket(usuarioId, "hardware", titulo, "Montei outra maquina.");

  if (!r.ok) {
    throw new Error(`nao abriu: ${r.motivo}`);
  }

  return r.id;
}

afterAll(async () => {
  const doTeste = db
    .select({ id: usuarios.id })
    .from(usuarios)
    .where(like(usuarios.email, `${PREFIXO}%`));

  const seus = db
    .select({ id: tickets.id })
    .from(tickets)
    .where(inArray(tickets.usuarioId, doTeste));

  await db.delete(mensagens).where(inArray(mensagens.ticketId, seus));
  await db.delete(tickets).where(inArray(tickets.usuarioId, doTeste));
  await db.delete(usuarios).where(like(usuarios.email, `${PREFIXO}%`));
});

describe("abrir um chamado", () => {
  it("nasce aberto e ja com a primeira mensagem", async () => {
    const u = await conta();
    const id = await comTicket(u.id);

    const c = await conversa(id, u.id);

    expect(c?.status).toBe("aberto");
    expect(c?.mensagens).toHaveLength(1);
    expect(c?.mensagens[0].deAdmin).toBe(false);
    expect(c?.mensagens[0].corpo).toBe("Montei outra maquina.");
  });

  it("titulo ou texto em branco nao vira chamado", async () => {
    const u = await conta();

    expect((await abrirTicket(u.id, "outro", "   ", "texto")).ok).toBe(false);
    expect((await abrirTicket(u.id, "outro", "titulo", "  \n ")).ok).toBe(false);
    expect(await ticketsDoCliente(u.id)).toHaveLength(0);
  });

  /**
   * Cinco conversas abertas em paralelo com a mesma pessoa viram cinco respostas pela
   * metade. O limite atende melhor quem pergunta.
   */
  it("limita quantos ficam abertos ao mesmo tempo", async () => {
    const u = await conta();

    for (let i = 0; i < MAX_ABERTOS_POR_CLIENTE; i++) {
      expect((await abrirTicket(u.id, "outro", `Chamado ${i}`, "texto")).ok).toBe(true);
    }

    const extra = await abrirTicket(u.id, "outro", "O sexto", "texto");

    expect(extra.ok).toBe(false);
    expect(!extra.ok && extra.motivo).toBe("demais");
  });

  it("chamado resolvido libera a vaga", async () => {
    const u = await conta();
    const ids: string[] = [];

    for (let i = 0; i < MAX_ABERTOS_POR_CLIENTE; i++) {
      const r = await abrirTicket(u.id, "outro", `Chamado ${i}`, "texto");
      if (r.ok) ids.push(r.id);
    }

    await mudarStatus(ids[0], "resolvido", u.id);

    expect((await abrirTicket(u.id, "outro", "Agora cabe", "texto")).ok).toBe(true);
  });
});

describe("quem pode ler o que", () => {
  /**
   * O teste que justifica este arquivo. A conversa carrega e-mail, numero de licenca
   * e o que o cliente contou - trocar o id na barra de enderecos nao pode abrir a de
   * outra pessoa.
   */
  it("cliente NAO abre o chamado de outro", async () => {
    const dono = await conta("Dono");
    const estranho = await conta("Estranho");
    const id = await comTicket(dono.id);

    expect(await conversa(id, estranho.id)).toBeNull();
    expect(await ehDono(id, estranho.id)).toBe(false);
    expect(await ehDono(id, dono.id)).toBe(true);
  });

  /** O administrador le qualquer um: e o unico caso em que usuarioId vai nulo. */
  it("administrador abre qualquer chamado", async () => {
    const dono = await conta();
    const id = await comTicket(dono.id);

    const c = await conversa(id, null);

    expect(c?.cliente.email).toBe(dono.email);
  });

  it("a lista do cliente so traz os dele", async () => {
    const a = await conta();
    const b = await conta();

    await comTicket(a.id, "Da pessoa A");
    await comTicket(b.id, "Da pessoa B");

    const lista = await ticketsDoCliente(a.id);

    expect(lista).toHaveLength(1);
    expect(lista[0].titulo).toBe("Da pessoa A");
  });
});

describe("responder", () => {
  it("resposta do administrador passa a bola para o cliente", async () => {
    const u = await conta();
    const admin = await conta("Dono do site");
    const id = await comTicket(u.id);

    expect(await responder(id, admin.id, true, "Liberei a sua maquina nova.")).toBe(true);

    const c = await conversa(id, u.id);

    expect(c?.status).toBe("respondido");
    expect(c?.mensagens).toHaveLength(2);
    expect(c?.mensagens[1].deAdmin).toBe(true);
  });

  it("resposta do cliente devolve a bola para nos", async () => {
    const u = await conta();
    const admin = await conta("Dono do site");
    const id = await comTicket(u.id);

    await responder(id, admin.id, true, "Pode me mandar a nova impressao?");
    await responder(id, u.id, false, "Mandei por mensagem.");

    expect((await conversa(id, u.id))?.status).toBe("aberto");
  });

  /** Voltar a escrever reabre, em vez de obrigar a contar a historia de novo. */
  it("cliente escrevendo num chamado resolvido reabre", async () => {
    const u = await conta();
    const id = await comTicket(u.id);

    await mudarStatus(id, "resolvido", u.id);
    expect((await conversa(id, u.id))?.status).toBe("resolvido");

    await responder(id, u.id, false, "Voltou a acontecer.");

    const c = await conversa(id, u.id);

    expect(c?.status).toBe("aberto");
    expect(c?.resolvidoEm ?? null).toBeNull();
  });

  it("cliente NAO responde no chamado de outro", async () => {
    const dono = await conta();
    const estranho = await conta();
    const id = await comTicket(dono.id);

    expect(await responder(id, estranho.id, false, "oi")).toBe(false);
    expect((await conversa(id, dono.id))?.mensagens).toHaveLength(1);
  });

  it("mensagem vazia nao entra", async () => {
    const u = await conta();
    const id = await comTicket(u.id);

    expect(await responder(id, u.id, false, "   \n  ")).toBe(false);
  });
});

describe("a fila do administrador", () => {
  /**
   * Abertos antes de respondidos, e dentro deles o mais antigo no topo. Ordenar tudo
   * por data recente poria um ja respondido na frente de quem espera ha tres dias -
   * a forma de atendimento em que ninguem nunca e atendido.
   */
  it("poe o que espera ha mais tempo no topo", async () => {
    const u = await conta();
    const admin = await conta("Dono do site");

    const antigo = await comTicket(u.id, `${PREFIXO}antigo`);
    await comTicket(u.id, `${PREFIXO}novo`);
    const respondido = await comTicket(u.id, `${PREFIXO}respondido`);

    await responder(respondido, admin.id, true, "ja respondi");

    // O "antigo" precisa ser mesmo o mais antigo: os tres nascem no mesmo segundo.
    await db
      .update(tickets)
      .set({ atualizadoEm: new Date(Date.now() - 3 * 864e5) })
      .where(eq(tickets.id, antigo));

    const fila = await filaDeTickets();
    const meus = fila.filter((t) => t.titulo.startsWith(PREFIXO)).map((t) => t.titulo);

    expect(meus).toEqual([`${PREFIXO}antigo`, `${PREFIXO}novo`, `${PREFIXO}respondido`]);
  });

  it("resolvido sai da fila, mas aparece quando pedido", async () => {
    const u = await conta();
    const id = await comTicket(u.id, `${PREFIXO}fechado`);

    await mudarStatus(id, "resolvido", null);

    expect((await filaDeTickets()).map((t) => t.id)).not.toContain(id);
    expect((await filaDeTickets(true)).map((t) => t.id)).toContain(id);
  });

  it("conta quantos esperam resposta", async () => {
    const antes = await quantosAbertos();
    const u = await conta();

    await comTicket(u.id);

    expect(await quantosAbertos()).toBe(antes + 1);
  });
});

describe("o chat", () => {
  /**
   * O endereco que o chat consulta de segundo em segundo precisa devolver so o que
   * chegou depois - senao cada batida arrasta a conversa inteira pela rede.
   */
  /**
   * O corte e por id, nao por horario. Com horario, o Date do JavaScript perde os
   * microssegundos do Postgres e a ultima mensagem voltava em toda batida - a
   * conversa ficaria repetindo a ultima linha sozinha.
   */
  it("so traz o que chegou depois do corte", async () => {
    const u = await conta();
    const admin = await conta("Dono do site");
    const id = await comTicket(u.id);

    const primeiras = await listarMensagens(id);
    const corte = primeiras[primeiras.length - 1].id;

    expect(await listarMensagens(id, corte)).toHaveLength(0);

    await responder(id, admin.id, true, "Resposta nova");

    const novas = await listarMensagens(id, corte);

    expect(novas).toHaveLength(1);
    expect(novas[0].corpo).toBe("Resposta nova");
  });
});
