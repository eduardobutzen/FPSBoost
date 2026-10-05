import { and, count, desc, eq, gt, gte, ilike, isNull, lte, ne, or, sql } from "drizzle-orm";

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
  /** Preciso para as acoes rapidas da lista: suspender e somar dias pedem a licenca. */
  licencaId: string | null;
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
      licencaId: licencas.id,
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

// ------------------------------------------------------------------ lote

/**
 * Dias para muita gente de uma vez.
 *
 * <p>Existe para um caso so, e e um caso que acontece: o servidor de licenca caiu
 * numa sexta, ninguem conseguiu abrir o app no fim de semana, e a resposta decente e
 * devolver os dias para quem perdeu. Fazer isso de um em um por quinhentas contas
 * nao e trabalho, e a desistencia de compensar - e o cliente percebe.</p>
 */

/** A quem o lote atinge. Os tres recortes que o atendimento realmente precisa. */
export interface AlvoDoLote {
  quais:
    /** Quem tem licenca valendo agora. O caso de "caiu e todo mundo perdeu o dia". */
    | "em-vigor"
    /** Toda licenca, vencida ou nao, de qualquer idade. */
    | "todas"
    /** Venceu, mas ha pouco tempo - quem talvez tenha desistido por causa da falha. */
    | "vencidas";
  /** Só para <code>vencidas</code>: ha no maximo quantos dias a licenca venceu. */
  desdeDias?: number;
}

/**
 * Limites do lote, e por que sao estreitos.
 *
 * <p>O lote e a unica acao do painel que <b>nao tem desfazer</b>. Todas as outras tem
 * o oposto na mesma tela, mas aqui o conjunto muda com o relogio: "vencidas nos
 * ultimos 7 dias" nao e o mesmo conjunto meia hora depois, e rodar de novo com o
 * sinal trocado nao atinge as mesmas licencas.</p>
 *
 * <p>Daí só somar, e só até um ano: um <code>-300</code> digitado por engano aqui
 * tiraria dez meses de todos os clientes pagantes de uma vez, e ninguem confere a
 * validade da propria licenca todo dia para reclamar em tempo.</p>
 */
export const DIAS_MAXIMOS_EM_LOTE = 365;
export const JANELA_MAXIMA_EM_LOTE = 365;

function alvoValido(alvo: AlvoDoLote): AlvoDoLote | null {
  if (alvo.quais === "em-vigor" || alvo.quais === "todas") {
    return { quais: alvo.quais };
  }

  if (alvo.quais !== "vencidas") {
    return null;
  }

  const janela = Math.trunc(alvo.desdeDias ?? 0);

  if (!Number.isFinite(janela) || janela < 1 || janela > JANELA_MAXIMA_EM_LOTE) {
    return null;
  }

  return { quais: "vencidas", desdeDias: janela };
}

/**
 * O recorte em SQL.
 *
 * <p>Licenca suspensa nunca entra, em nenhum dos tres alvos. Suspender e cancelamento
 * ou estorno, e <code>podeAtivar</code> nega antes de olhar a validade - dias a mais
 * ali nao devolvem acesso a ninguem, so inflam a conta de "quantas foram atendidas" e
 * dao a quem pediu estorno um prazo que ele nao tem.</p>
 */
function filtroDoLote(alvo: AlvoDoLote, agora: Date) {
  const naoSuspensa = ne(licencas.status, "suspensa");

  if (alvo.quais === "em-vigor") {
    return and(naoSuspensa, gt(licencas.validaAte, agora));
  }

  if (alvo.quais === "vencidas") {
    const limite = new Date(agora.getTime() - alvo.desdeDias! * 86_400_000);

    return and(naoSuspensa, lte(licencas.validaAte, agora), gte(licencas.validaAte, limite));
  }

  return naoSuspensa;
}

/**
 * Quantas licencas o alvo pega, sem escrever nada.
 *
 * <p>E a metade mais importante deste recurso. O painel pergunta antes de aplicar -
 * "vai somar 3 dias em 82 licencas, confirma?" - porque a diferenca entre acertar e
 * errar aqui e um radio marcado errado, e sem o numero na frente ninguem percebe que
 * marcou "todas" quando queria "em vigor".</p>
 *
 * <p>Devolve <code>null</code> quando o alvo nao faz sentido, para a tela nao
 * confundir "nao pude contar" com "nao pega ninguem".</p>
 */
export async function contarAlvoDoLote(
  alvo: AlvoDoLote,
  agora: Date = new Date(),
): Promise<number | null> {
  const pedido = alvoValido(alvo);

  if (!pedido) {
    return null;
  }

  const [{ total }] = await db
    .select({ total: count() })
    .from(licencas)
    .where(filtroDoLote(pedido, agora));

  return total;
}

export interface ResumoDoLote {
  /** Quantas licencas receberam os dias. Zero e resposta valida: o alvo estava vazio. */
  licencas: number;
  dias: number;
}

export type ResultadoDoLote =
  | { ok: true; resumo: ResumoDoLote }
  | { ok: false; motivo: "parametros" };

/**
 * Soma os dias em todas as licencas do alvo.
 *
 * <p>Uma consulta, nao uma por licenca: a conta de <code>estenderLicenca</code> -
 * somar a partir do vencimento quando ainda vale, e a partir de hoje quando ja venceu
 * - cabe num <code>greatest</code> e vai para o banco. Em cem contas a diferenca e de
 * tempo; em mil e de integridade, porque um laco que morre no meio deixa metade dos
 * clientes compensados e a outra metade nao, sem registro de onde parou.</p>
 *
 * <p>Nao mexe em <code>status</code>: quem estava inadimplente continua, e e o certo.
 * O lote compensa uma falha nossa, nao perdoa uma fatura.</p>
 */
export async function somarDiasEmLote(
  autorId: string,
  dias: number,
  alvo: AlvoDoLote,
  agora: Date = new Date(),
): Promise<ResultadoDoLote> {
  const quantos = Math.trunc(dias);
  const pedido = alvoValido(alvo);

  if (!pedido || !Number.isFinite(quantos) || quantos < 1 || quantos > DIAS_MAXIMOS_EM_LOTE) {
    return { ok: false, motivo: "parametros" };
  }

  const tocadas = await db
    .update(licencas)
    .set({
      validaAte: sql`greatest(${licencas.validaAte}, ${agora.toISOString()}::timestamptz)
                     + (${quantos}::int * interval '1 day')`,
    })
    .where(filtroDoLote(pedido, agora))
    .returning({ numero: licencas.numero });

  if (tocadas.length > 0) {
    await anotar(autorId, "licenca.lote", `${tocadas.length} licencas`, {
      dias: quantos,
      alvo: pedido.quais,
      desdeDias: pedido.desdeDias,
      // Quais, e nao so quantas. "A minha nao recebeu" e "a minha recebeu duas vezes"
      // sao chamados que chegam depois de um lote, e a unica resposta que serve e a
      // lista dos numeros - ela cabe num jsonb e vale mais que o total.
      numeros: tocadas.map((l) => l.numero),
    });
  }

  return { ok: true, resumo: { licencas: tocadas.length, dias: quantos } };
}
