import { and, desc, eq, isNull } from "drizzle-orm";

import { ativacoes, autorizacoes, db, licencas, usuarios } from "@/lib/db";

import { podeAtivar, validadeDoToken, type LicencaConhecida } from "./ativacao";
import { confere, desafioDe, guardavel, sortear } from "./segredos";
import { assinarToken, DIAS_OFFLINE } from "./token";

/**
 * As operacoes de licenca.
 *
 * O acesso e pela conta, nao por chave digitada. O app manda o cliente autorizar a
 * maquina no navegador, recebe um codigo de uso unico e o troca aqui por duas coisas:
 * o token offline, que vale poucos dias, e o token do dispositivo, que e duradouro e
 * serve para revalidar sozinho depois.
 */

/** Quanto tempo o codigo da URL de retorno vive. Curto: ele so precisa atravessar o clique. */
export const MINUTOS_DO_CODIGO = 5;

export type CodigoDeFalha =
  | "codigo-invalido"
  | "codigo-expirado"
  | "codigo-usado"
  | "outra-maquina"
  | "sem-licenca"
  | "licenca-suspensa"
  | "licenca-vencida"
  | "sem-vagas"
  | "maquina-desconhecida";

export type Falha = { ok: false; codigo: CodigoDeFalha; mensagem: string; http: 403 | 404 };

export type Sucesso = {
  ok: true;
  token: string;
  /** So volta na troca. Depois disso o app ja o tem guardado. */
  tokenDispositivo?: string;
  plano: "mensal" | "anual";
  numero: string;
  validoAte: string;
  maquinasUsadas: number;
  maxMaquinas: number;
};

export type Resultado = Sucesso | Falha;

function chavePrivada(): string {
  const chave = process.env.LICENSE_PRIVATE_KEY_PKCS8_B64;

  if (!chave) {
    throw new Error("LICENSE_PRIVATE_KEY_PKCS8_B64 nao definida.");
  }

  return chave;
}

function comoConhecida(linha: typeof licencas.$inferSelect): LicencaConhecida {
  return {
    id: linha.id,
    plano: linha.plano,
    status: linha.status,
    maxMaquinas: linha.maxMaquinas,
    validaAte: linha.validaAte,
  };
}

async function maquinasDe(licencaId: string) {
  return db.select().from(ativacoes).where(eq(ativacoes.licencaId, licencaId));
}

async function emitir(
  linha: typeof licencas.$inferSelect,
  impressaoDigital: string,
  agora: Date,
  tokenDispositivo?: string,
): Promise<Sucesso> {
  const validoAte = validadeDoToken(comoConhecida(linha), DIAS_OFFLINE, agora);

  const token = await assinarToken(
    { sub: linha.id, plan: linha.plano, fp: impressaoDigital },
    chavePrivada(),
    agora,
  );

  const ocupadas = (await maquinasDe(linha.id)).filter((m) => m.soltaEm === null).length;

  return {
    ok: true,
    token,
    tokenDispositivo,
    plano: linha.plano,
    numero: linha.numero,
    validoAte: validoAte.toISOString(),
    maquinasUsadas: ocupadas,
    maxMaquinas: linha.maxMaquinas,
  };
}

/**
 * A licenca que vale para esta conta.
 * <p>
 * Hoje uma conta tem uma licenca, mas isso muda no dia que existir upgrade de plano ou
 * uma cortesia somada a uma assinatura. Por isso a ordem e explicita: a que vale mais
 * tempo primeiro, desempatando pela mais recente. Sem ordenacao, o Postgres devolve
 * qualquer uma - e "qualquer uma" vira, em producao, a errada de vez em quando, num
 * defeito que nao da para reproduzir.
 */
async function licencaDe(usuarioId: string) {
  const [linha] = await db
    .select()
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    .orderBy(desc(licencas.validaAte), desc(licencas.criadaEm))
    .limit(1);

  return linha ?? null;
}

/**
 * Registra a autorizacao que o cliente acabou de dar no navegador e devolve o codigo
 * que o site precisa mandar de volta ao app.
 */
export async function registrarAutorizacao(
  usuarioId: string,
  desafio: string,
  impressaoDigital: string,
  apelido: string | null,
  agora: Date = new Date(),
): Promise<string> {
  const codigo = sortear();

  await db.insert(autorizacoes).values({
    codigoHash: guardavel(codigo),
    usuarioId,
    desafio,
    impressaoDigital,
    apelido,
    expiraEm: new Date(agora.getTime() + MINUTOS_DO_CODIGO * 60_000),
  });

  return codigo;
}

/**
 * Troca o codigo pelo acesso.
 *
 * Confere quatro coisas, nessa ordem: o codigo existe, nao venceu, nao foi usado, e
 * quem esta trocando e quem pediu - essa ultima e o verificador, que nunca passou pela
 * barra de enderecos.
 */
export async function trocarAutorizacao(
  codigo: string,
  verificador: string,
  impressaoDigital: string,
  agora: Date = new Date(),
): Promise<Resultado> {
  const [pedido] = await db
    .select()
    .from(autorizacoes)
    .where(eq(autorizacoes.codigoHash, guardavel(codigo)))
    .limit(1);

  if (!pedido) {
    return { ok: false, codigo: "codigo-invalido", mensagem: "Autorizacao invalida.", http: 403 };
  }

  if (pedido.usadoEm !== null) {
    return {
      ok: false,
      codigo: "codigo-usado",
      mensagem: "Esta autorizacao ja foi usada. Autorize a maquina de novo.",
      http: 403,
    };
  }

  if (pedido.expiraEm <= agora) {
    return {
      ok: false,
      codigo: "codigo-expirado",
      mensagem: "A autorizacao expirou. Tente de novo pelo app.",
      http: 403,
    };
  }

  if (!confere(desafioDe(verificador), pedido.desafio)) {
    return { ok: false, codigo: "codigo-invalido", mensagem: "Autorizacao invalida.", http: 403 };
  }

  // A maquina que troca tem que ser a mesma que pediu: sem isso, um codigo capturado
  // serviria para ativar qualquer outro PC.
  if (pedido.impressaoDigital !== impressaoDigital) {
    return {
      ok: false,
      codigo: "outra-maquina",
      mensagem: "Esta autorizacao foi criada para outro computador.",
      http: 403,
    };
  }

  const licenca = await licencaDe(pedido.usuarioId);

  if (!licenca) {
    return {
      ok: false,
      codigo: "sem-licenca",
      mensagem: "Sua conta ainda nao tem uma assinatura ativa.",
      http: 403,
    };
  }

  const decisao = podeAtivar(
    comoConhecida(licenca), await maquinasDe(licenca.id), impressaoDigital, agora);

  if (!decisao.permite) {
    // Nao marca como usado: a recusa nao e culpa do codigo, e obrigar o cliente a
    // refazer o caminho pelo navegador depois de soltar uma maquina seria gratuito.
    return { ok: false, codigo: decisao.motivo, mensagem: decisao.mensagem, http: 403 };
  }

  const tokenDispositivo = sortear();

  await db
    .insert(ativacoes)
    .values({
      licencaId: licenca.id,
      impressaoDigital,
      apelido: pedido.apelido,
      tokenHash: guardavel(tokenDispositivo),
      ultimoAcesso: agora,
    })
    .onConflictDoUpdate({
      target: [ativacoes.licencaId, ativacoes.impressaoDigital],
      set: {
        ultimoAcesso: agora,
        soltaEm: null,
        apelido: pedido.apelido,
        tokenHash: guardavel(tokenDispositivo),
      },
    });

  await db.update(autorizacoes).set({ usadoEm: agora }).where(eq(autorizacoes.id, pedido.id));

  return emitir(licenca, impressaoDigital, agora, tokenDispositivo);
}

/** Acha a ativacao dona deste token de dispositivo, se ela ainda estiver de pe. */
async function ativacaoPorToken(tokenDispositivo: string, impressaoDigital: string) {
  const [linha] = await db
    .select()
    .from(ativacoes)
    .where(
      and(
        eq(ativacoes.tokenHash, guardavel(tokenDispositivo)),
        eq(ativacoes.impressaoDigital, impressaoDigital),
        isNull(ativacoes.soltaEm),
      ),
    )
    .limit(1);

  return linha ?? null;
}

const MAQUINA_DESCONHECIDA: Falha = {
  ok: false,
  codigo: "maquina-desconhecida",
  mensagem: "Esta maquina nao esta mais na sua licenca. Autorize de novo pelo app.",
  http: 403,
};

/** Revalidacao diaria, autenticada pelo token do dispositivo. */
export async function revalidar(
  tokenDispositivo: string,
  impressaoDigital: string,
  agora: Date = new Date(),
): Promise<Resultado> {
  const ativacao = await ativacaoPorToken(tokenDispositivo, impressaoDigital);

  if (!ativacao) {
    return MAQUINA_DESCONHECIDA;
  }

  const [licenca] = await db
    .select()
    .from(licencas)
    .where(eq(licencas.id, ativacao.licencaId))
    .limit(1);

  if (!licenca) {
    return MAQUINA_DESCONHECIDA;
  }

  const decisao = podeAtivar(
    comoConhecida(licenca), await maquinasDe(licenca.id), impressaoDigital, agora);

  if (!decisao.permite) {
    return { ok: false, codigo: decisao.motivo, mensagem: decisao.mensagem, http: 403 };
  }

  await db.update(ativacoes).set({ ultimoAcesso: agora }).where(eq(ativacoes.id, ativacao.id));

  return emitir(licenca, impressaoDigital, agora);
}

/** Solta esta maquina. Pode ser chamada pelo app ou pela area do cliente. */
export async function soltar(
  tokenDispositivo: string,
  impressaoDigital: string,
  agora: Date = new Date(),
): Promise<{ ok: true; vagasLivres: number } | Falha> {
  const ativacao = await ativacaoPorToken(tokenDispositivo, impressaoDigital);

  if (!ativacao) {
    // Ja solta, ou token que nao vale mais. Para quem chamou o resultado e o mesmo, e
    // dizer "nao encontrei" so geraria duvida.
    return { ok: true, vagasLivres: 0 };
  }

  await db
    .update(ativacoes)
    // O token sai junto: uma maquina solta nao pode continuar revalidando.
    .set({ soltaEm: agora, tokenHash: null })
    .where(eq(ativacoes.id, ativacao.id));

  const [licenca] = await db
    .select({ maxMaquinas: licencas.maxMaquinas })
    .from(licencas)
    .where(eq(licencas.id, ativacao.licencaId))
    .limit(1);

  const ocupadas = (await maquinasDe(ativacao.licencaId)).filter((m) => m.soltaEm === null).length;

  return { ok: true, vagasLivres: (licenca?.maxMaquinas ?? 0) - ocupadas };
}

/**
 * Quem e o dono deste dispositivo.
 *
 * <p>Serve ao app, para mostrar o nome e a foto de quem esta logado sem nunca pedir
 * senha nem guardar sessao de navegador. A credencial e a mesma do batimento: o token
 * do dispositivo, que ja prova a posse da maquina.</p>
 *
 * <p>Usa <code>ativacaoPorToken</code>, a mesma busca do batimento, e nao uma propria.
 * A primeira versao procurava a ativacao <b>pela impressao digital</b> e conferia o
 * token depois - e um teste mostrou por que isso esta errado: a impressao e unica por
 * licenca, nao no sistema inteiro. Duas licencas com a mesma impressao faziam o
 * <code>limit 1</code> trazer a ativacao de outra pessoa, e o perfil vinha vazio.
 * Procurar pelo hash do token acha a linha certa de primeira.</p>
 *
 * <p>Devolve so o que o app desenha. E-mail, numero de licenca e validade ficam de
 * fora de proposito - e a mesma janela, no PC do cliente, onde um atendente pediria
 * "manda um print".</p>
 */
export async function perfilDoDispositivo(
  tokenDispositivo: string,
  impressaoDigital: string,
): Promise<{ nome: string | null; avatarUrl: string | null } | null> {
  const ativacao = await ativacaoPorToken(tokenDispositivo, impressaoDigital);

  if (!ativacao) {
    return null;
  }

  const [linha] = await db
    .select({ nome: usuarios.nome, avatarUrl: usuarios.avatarUrl })
    .from(licencas)
    .innerJoin(usuarios, eq(usuarios.id, licencas.usuarioId))
    .where(eq(licencas.id, ativacao.licencaId))
    .limit(1);

  return linha ?? null;
}
