import { and, count, desc, eq, ilike, isNull, or, sql } from "drizzle-orm";

import { ativacoes, cobrancas, db, licencas, usuarios } from "@/lib/db";

import { anotar } from "./registro";

/**
 * Os clientes, do ponto de vista de quem administra.
 *
 * <p>A diferenca para `lib/conta` nao e so de tela: la toda consulta e presa ao
 * usuario da sessao, aqui nenhuma e. Por isso tudo o que escreve neste arquivo recebe
 * o <code>autorId</code> e grava o rastro - e por isso nada aqui pode ser chamado sem
 * passar antes por <code>exigirAdmin</code>.</p>
 */

export interface ClienteNaLista {
  id: string;
  email: string;
  nome: string | null;
  papel: "cliente" | "admin";
  criadoEm: Date;
  numero: string | null;
  plano: "mensal" | "anual" | null;
  status: "ativa" | "inadimplente" | "suspensa" | null;
  validaAte: Date | null;
  maquinas: number;
}

export const POR_PAGINA = 20;

export interface PaginaDeClientes {
  linhas: ClienteNaLista[];
  total: number;
  pagina: number;
  paginas: number;
  busca: string;
}

export async function listarClientes(busca = "", pagina = 1): Promise<PaginaDeClientes> {
  const termo = busca.trim();

  /**
   * Procura por e-mail, nome ou numero de licenca.
   *
   * O numero entra na busca porque e o que o cliente cita no chamado: ele diz "minha
   * licenca e a PB-TZGR" antes de lembrar com qual e-mail se cadastrou.
   */
  const filtro = termo
    ? or(
        ilike(usuarios.email, `%${termo}%`),
        ilike(usuarios.nome, `%${termo}%`),
        sql`exists (
          select 1 from ${licencas}
           where ${licencas.usuarioId} = ${usuarios.id}
             and ${licencas.numero} ilike ${`%${termo}%`}
        )`,
      )
    : undefined;

  const [{ total }] = await db.select({ total: count() }).from(usuarios).where(filtro);

  const paginas = Math.max(1, Math.ceil(total / POR_PAGINA));
  const atual = Math.min(Math.max(1, Math.trunc(pagina) || 1), paginas);

  const linhas = await db
    .select({
      id: usuarios.id,
      email: usuarios.email,
      nome: usuarios.nome,
      papel: usuarios.papel,
      criadoEm: usuarios.criadoEm,
      numero: licencas.numero,
      plano: licencas.plano,
      status: licencas.status,
      validaAte: licencas.validaAte,
      // Subconsulta em vez de join com group by: juntar as ativacoes aqui multiplicaria
      // as linhas do cliente por maquina e a paginacao passaria a contar errado.
      maquinas: sql<number>`(
        select count(*)::int from ${ativacoes}
         where ${ativacoes.licencaId} = ${licencas.id}
           and ${ativacoes.soltaEm} is null
      )`,
    })
    .from(usuarios)
    // A licenca que vale mais tempo, a mesma que o cliente ve na area dele. `lateral`
    // porque sem ele um cliente com duas licencas apareceria duas vezes na lista.
    .leftJoin(
      licencas,
      sql`${licencas.id} = (
        select l.id from ${licencas} l
         where l.usuario_id = ${usuarios.id}
         order by l.valida_ate desc, l.criada_em desc
         limit 1
      )`,
    )
    .where(filtro)
    .orderBy(desc(usuarios.criadoEm))
    .limit(POR_PAGINA)
    .offset((atual - 1) * POR_PAGINA);

  return { linhas, total, pagina: atual, paginas, busca: termo };
}

export interface FichaDoCliente {
  usuario: {
    id: string;
    email: string;
    nome: string | null;
    papel: "cliente" | "admin";
    criadoEm: Date;
  };
  licenca: {
    id: string;
    numero: string;
    plano: "mensal" | "anual";
    status: "ativa" | "inadimplente" | "suspensa";
    maxMaquinas: number;
    validaAte: Date;
    criadaEm: Date;
    /** Decidido aqui, e nao na tela: ler o relogio na renderizacao e impuro. */
    vigente: boolean;
  } | null;
  maquinas: {
    id: string;
    apelido: string | null;
    impressaoDigital: string;
    primeiroAcesso: Date;
    ultimoAcesso: Date;
  }[];
  cobrancas: {
    id: string;
    valorCentavos: number;
    moeda: string;
    status: "pendente" | "aprovada" | "recusada" | "estornada";
    provedor: "mercadopago" | "paypal";
    pagaEm: Date | null;
    criadaEm: Date;
  }[];
}

export async function fichaDoCliente(
  usuarioId: string,
  agora: Date = new Date(),
): Promise<FichaDoCliente | null> {
  const [usuario] = await db.select().from(usuarios).where(eq(usuarios.id, usuarioId)).limit(1);

  if (!usuario) {
    return null;
  }

  const [licenca] = await db
    .select()
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    .orderBy(desc(licencas.validaAte), desc(licencas.criadaEm))
    .limit(1);

  const [maquinas, pagamentos] = await Promise.all([
    licenca
      ? db
          .select()
          .from(ativacoes)
          .where(and(eq(ativacoes.licencaId, licenca.id), isNull(ativacoes.soltaEm)))
          .orderBy(desc(ativacoes.ultimoAcesso))
      : Promise.resolve([]),

    db
      .select()
      .from(cobrancas)
      .where(eq(cobrancas.usuarioId, usuarioId))
      .orderBy(desc(cobrancas.criadaEm))
      .limit(10),
  ]);

  return {
    usuario: {
      id: usuario.id,
      email: usuario.email,
      nome: usuario.nome,
      papel: usuario.papel,
      criadoEm: usuario.criadoEm,
    },
    licenca: licenca
      ? {
          id: licenca.id,
          numero: licenca.numero,
          plano: licenca.plano,
          status: licenca.status,
          maxMaquinas: licenca.maxMaquinas,
          validaAte: licenca.validaAte,
          criadaEm: licenca.criadaEm,
          vigente: licenca.validaAte > agora,
        }
      : null,
    maquinas: maquinas.map((m) => ({
      id: m.id,
      apelido: m.apelido,
      impressaoDigital: m.impressaoDigital,
      primeiroAcesso: m.primeiroAcesso,
      ultimoAcesso: m.ultimoAcesso,
    })),
    cobrancas: pagamentos.map((c) => ({
      id: c.id,
      valorCentavos: c.valorCentavos,
      moeda: c.moeda,
      status: c.status,
      provedor: c.provedor,
      pagaEm: c.pagaEm,
      criadaEm: c.criadaEm,
    })),
  };
}

// ------------------------------------------------------------------ escrita

/**
 * Alfabeto do numero de licenca, sem I, L, O e U.
 *
 * O numero existe para ser ditado num chamado: I vira 1, O vira 0, L vira barra e U
 * vira V em fonte estreita. Tirar as quatro letras custa pouca entropia e evita a
 * conversa de "e i de igreja ou um?".
 */
const ALFABETO = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

function numeroNovo(): string {
  const grupo = () =>
    Array.from(
      { length: 4 },
      () => ALFABETO[Math.floor(Math.random() * ALFABETO.length)],
    ).join("");

  return ["PB", grupo(), grupo(), grupo(), grupo()].join("-");
}

export type ResultadoDaCriacao =
  | { ok: true; numero: string }
  | { ok: false; motivo: "ja-tem" | "sem-conta" | "parametros" };

/**
 * Cria uma licenca para uma conta que ainda nao tem.
 *
 * <p>Existe porque, antes de o pagamento estar ligado, <b>toda venda e manual</b> - e
 * sem isto a unica forma de atender alguem que pagou por Pix na mao seria abrir o
 * banco. O painel nascera sabendo mexer em licenca e nao sabendo criar uma, que e o
 * caso mais comum nos primeiros clientes.</p>
 *
 * <p>Recusa quando ja existe licenca na conta em vez de criar a segunda: a area do
 * cliente mostra a de maior validade, e duas licencas na mesma conta viram um numero
 * na tela e outro no chamado. Para esticar o prazo de quem ja tem, o caminho e somar
 * dias.</p>
 */
export async function criarLicenca(
  autorId: string,
  usuarioId: string,
  opcoes: { plano: "mensal" | "anual"; maxMaquinas: number; dias: number },
  agora: Date = new Date(),
): Promise<ResultadoDaCriacao> {
  const maxMaquinas = Math.trunc(opcoes.maxMaquinas);
  const dias = Math.trunc(opcoes.dias);

  if (!Number.isFinite(maxMaquinas) || maxMaquinas < 1 || maxMaquinas > 20) {
    return { ok: false, motivo: "parametros" };
  }

  if (!Number.isFinite(dias) || dias < 1 || dias > 3650) {
    return { ok: false, motivo: "parametros" };
  }

  const [conta] = await db
    .select({ id: usuarios.id })
    .from(usuarios)
    .where(eq(usuarios.id, usuarioId))
    .limit(1);

  if (!conta) {
    return { ok: false, motivo: "sem-conta" };
  }

  const [existente] = await db
    .select({ id: licencas.id })
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    .limit(1);

  if (existente) {
    return { ok: false, motivo: "ja-tem" };
  }

  const numero = numeroNovo();

  await db.insert(licencas).values({
    usuarioId,
    numero,
    plano: opcoes.plano,
    status: "ativa",
    maxMaquinas,
    validaAte: new Date(agora.getTime() + dias * 86_400_000),
  });

  await anotar(autorId, "licenca.criar", numero, { plano: opcoes.plano, dias, maxMaquinas });

  return { ok: true, numero };
}

/**
 * Muda o estado de uma licenca.
 *
 * Suspender e a acao mais pesada do painel inteiro: tira o acesso de quem pagou. Por
 * isso ela grava o estado anterior no rastro - desfazer um engano exige saber o que
 * estava la antes, e "estava ativa, eu acho" nao serve.
 */
export async function mudarEstadoDaLicenca(
  autorId: string,
  licencaId: string,
  novo: "ativa" | "inadimplente" | "suspensa",
): Promise<boolean> {
  const [antes] = await db.select().from(licencas).where(eq(licencas.id, licencaId)).limit(1);

  if (!antes) {
    return false;
  }

  await db.update(licencas).set({ status: novo }).where(eq(licencas.id, licencaId));

  await anotar(
    autorId,
    novo === "suspensa" ? "licenca.suspender" : "licenca.reativar",
    antes.numero,
    { de: antes.status, para: novo },
  );

  return true;
}

/**
 * Soma dias a validade.
 *
 * Soma a partir de hoje quando a licenca ja venceu, e a partir do vencimento quando
 * ainda vale. Somar sempre a partir do vencimento daria a quem voltou depois de meses
 * um presente retroativo que ja nasce vencido.
 */
export async function estenderLicenca(
  autorId: string,
  licencaId: string,
  dias: number,
  agora: Date = new Date(),
): Promise<Date | null> {
  if (!Number.isFinite(dias) || dias === 0) {
    return null;
  }

  const [antes] = await db.select().from(licencas).where(eq(licencas.id, licencaId)).limit(1);

  if (!antes) {
    return null;
  }

  const base = antes.validaAte > agora ? antes.validaAte : agora;
  const nova = new Date(base.getTime() + dias * 86_400_000);

  await db.update(licencas).set({ validaAte: nova }).where(eq(licencas.id, licencaId));

  await anotar(autorId, "licenca.estender", antes.numero, {
    dias,
    de: antes.validaAte.toISOString(),
    para: nova.toISOString(),
  });

  return nova;
}

/** Muda o limite de computadores. Nunca abaixo de um: zero trancaria todo mundo fora. */
export async function mudarVagas(
  autorId: string,
  licencaId: string,
  vagas: number,
): Promise<boolean> {
  const limite = Math.trunc(vagas);

  if (!Number.isFinite(limite) || limite < 1 || limite > 20) {
    return false;
  }

  const [antes] = await db.select().from(licencas).where(eq(licencas.id, licencaId)).limit(1);

  if (!antes) {
    return false;
  }

  await db.update(licencas).set({ maxMaquinas: limite }).where(eq(licencas.id, licencaId));

  await anotar(autorId, "licenca.vagas", antes.numero, {
    de: antes.maxMaquinas,
    para: limite,
  });

  return true;
}

/** Solta uma maquina pelo painel do administrador, para destravar um chamado. */
export async function soltarMaquina(
  autorId: string,
  ativacaoId: string,
  agora: Date = new Date(),
): Promise<boolean> {
  const [alvo] = await db
    .select({ id: ativacoes.id, apelido: ativacoes.apelido, numero: licencas.numero })
    .from(ativacoes)
    .innerJoin(licencas, eq(licencas.id, ativacoes.licencaId))
    .where(eq(ativacoes.id, ativacaoId))
    .limit(1);

  if (!alvo) {
    return false;
  }

  await db
    .update(ativacoes)
    .set({ soltaEm: agora, tokenHash: null })
    .where(eq(ativacoes.id, alvo.id));

  await anotar(autorId, "maquina.soltar", alvo.numero, { apelido: alvo.apelido });

  return true;
}

/**
 * Reseta a impressao de hardware do cliente.
 *
 * <p>E o pedido mais comum do suporte: trocou de placa-mae ou formatou, a impressao
 * mudou, o app parou de abrir. Soltar <b>todas</b> as maquinas de uma vez em vez de
 * escolher uma e o que o caso exige - quem esta do outro lado nao sabe qual das
 * linhas e a antiga, e com uma vaga por conta a resposta e sempre "limpa tudo".</p>
 *
 * <p>Devolve quantas soltou: zero significa que a vaga ja estava livre, e o problema
 * do cliente e outro.</p>
 */
export async function resetarHwid(
  autorId: string,
  usuarioId: string,
  agora: Date = new Date(),
): Promise<number> {
  const [licenca] = await db
    .select({ id: licencas.id, numero: licencas.numero })
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    .orderBy(desc(licencas.validaAte), desc(licencas.criadaEm))
    .limit(1);

  if (!licenca) {
    return 0;
  }

  const soltas = await db
    .update(ativacoes)
    .set({ soltaEm: agora, tokenHash: null })
    .where(and(eq(ativacoes.licencaId, licenca.id), isNull(ativacoes.soltaEm)))
    .returning({ id: ativacoes.id });

  if (soltas.length > 0) {
    await anotar(autorId, "hwid.resetar", licenca.numero, { maquinas: soltas.length });
  }

  return soltas.length;
}

export type ResultadoDaEdicao =
  | { ok: true }
  | { ok: false; motivo: "sem-conta" | "email" | "nome" | "ultimo-admin" | "login" };

/**
 * Edita os dados de um cliente.
 *
 * <p>O e-mail e o unico campo que nao mora so aqui: ele <b>e</b> o login, e vive no
 * servico de autenticacao. Trocar so a nossa coluna deixaria a pessoa entrando com um
 * endereco e aparecendo no painel com outro - entao a troca vai para os dois lados, e
 * se o lado de la recusar, o nosso nao muda.</p>
 */
export async function editarUsuario(
  autorId: string,
  usuarioId: string,
  campos: { nome: string; email: string; papel: "cliente" | "admin" },
  trocarLogin?: (authId: string, email: string) => Promise<boolean>,
): Promise<ResultadoDaEdicao> {
  const nome = campos.nome.trim().slice(0, 60);
  const email = campos.email.trim().toLowerCase();

  if (nome.length === 0) {
    return { ok: false, motivo: "nome" };
  }

  // Validacao de e-mail suficiente para pegar erro de digitacao. A prova de que o
  // endereco existe e o login funcionar - nenhuma expressao regular da essa garantia.
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email)) {
    return { ok: false, motivo: "email" };
  }

  const [antes] = await db.select().from(usuarios).where(eq(usuarios.id, usuarioId)).limit(1);

  if (!antes) {
    return { ok: false, motivo: "sem-conta" };
  }

  /*
   * Ninguem se rebaixa sozinho.
   *
   * Um administrador que se tira o papel perde o painel na mesma requisicao, e se for
   * o unico nao sobra quem devolva - a recuperacao passaria a exigir abrir o banco.
   */
  if (antes.papel === "admin" && campos.papel !== "admin" && usuarioId === autorId) {
    return { ok: false, motivo: "ultimo-admin" };
  }

  if (email !== antes.email && trocarLogin) {
    if (!(await trocarLogin(antes.authId, email))) {
      return { ok: false, motivo: "login" };
    }
  }

  await db
    .update(usuarios)
    .set({ nome, email, papel: campos.papel })
    .where(eq(usuarios.id, usuarioId));

  await anotar(autorId, "usuario.editar", antes.email, {
    nome: antes.nome !== nome ? `${antes.nome ?? "-"} -> ${nome}` : undefined,
    email: antes.email !== email ? `${antes.email} -> ${email}` : undefined,
    papel: antes.papel !== campos.papel ? `${antes.papel} -> ${campos.papel}` : undefined,
  });

  return { ok: true };
}
