import { and, desc, eq, isNull } from "drizzle-orm";
import { cache } from "react";

import { ativacoes, db, licencas } from "@/lib/db";

/**
 * A licenca e o computador, do ponto de vista do cliente.
 *
 * <p>Nao ha como soltar a maquina por aqui, e isso e decisao de produto: com uma
 * licenca por computador, um botao de liberar sozinho transforma a assinatura em
 * passe livre entre duas pessoas. A troca passa pelo suporte, onde da para ver que
 * ela e real - e quem solta e o administrador, em
 * <code>lib/admin/clientes.ts</code>.</p>
 *
 *
 * As leituras sao embrulhadas em <code>cache</code> porque o layout do painel e a
 * pagina aberta perguntam a mesma coisa na mesma requisicao - o selo de estado no topo
 * e o cartao no meio da tela saem da mesma linha. Sem isso seria uma ida a mais ao
 * banco, que fica em outro continente, em toda navegacao.
 */

export interface MaquinaNaConta {
  id: string;
  apelido: string | null;
  impressaoDigital: string;
  primeiroAcesso: Date;
  ultimoAcesso: Date;
  /**
   * O app esta aberto nessa maquina agora.
   *
   * Decidido aqui e nao na tela: e uma regra sobre o dado - quanto tempo sem
   * revalidar ainda conta como em uso - e nao sobre como desenhar o selo. Na tela
   * tambem seria uma leitura de relogio no meio da renderizacao, que e justamente o
   * tipo de coisa que faz duas renderizacoes da mesma pagina discordarem.
   */
  emUso: boolean;
}

/**
 * Quanto tempo sem revalidar ainda conta como "em uso".
 *
 * O app bate no servidor num intervalo bem menor que isto; a folga existe para que
 * internet ruim nao apague o selo de quem esta jogando.
 */
export const JANELA_EM_USO_MS = 3_600_000;

export interface LicencaNaConta {
  id: string;
  numero: string;
  plano: "mensal" | "anual";
  status: "ativa" | "inadimplente" | "suspensa";
  validaAte: Date;
  maxMaquinas: number;
  criadaEm: Date;
}

export const licencaAtual = cache(async function licencaAtual(
  usuarioId: string,
): Promise<LicencaNaConta | null> {
  const [linha] = await db
    .select()
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    // Mesma ordem do servico de licenca: a que vale mais tempo primeiro. Sem ordenacao
    // o Postgres devolve qualquer uma, e a tela mostraria uma licenca diferente da que
    // o app esta usando.
    .orderBy(desc(licencas.validaAte), desc(licencas.criadaEm))
    .limit(1);

  return linha ?? null;
});

/** So as maquinas ainda ativas. Quem foi solto sai da lista, nao vira linha apagada. */
export const maquinasDaConta = cache(async function maquinasDaConta(
  usuarioId: string,
  agora: Date = new Date(),
): Promise<MaquinaNaConta[]> {
  const licenca = await licencaAtual(usuarioId);

  if (!licenca) {
    return [];
  }

  const linhas = await db
    .select()
    .from(ativacoes)
    .where(and(eq(ativacoes.licencaId, licenca.id), isNull(ativacoes.soltaEm)))
    .orderBy(desc(ativacoes.ultimoAcesso));

  return linhas.map((m) => ({
    id: m.id,
    apelido: m.apelido,
    impressaoDigital: m.impressaoDigital,
    primeiroAcesso: m.primeiroAcesso,
    ultimoAcesso: m.ultimoAcesso,
    emUso: agora.getTime() - m.ultimoAcesso.getTime() < JANELA_EM_USO_MS,
  }));
});

/**
 * Quantos dias faltam, arredondado para cima.
 *
 * Para cima porque "vence hoje" e informacao diferente de "venceu": enquanto sobrar
 * qualquer fracao de dia o acesso ainda vale, e arredondar para baixo transformaria
 * as ultimas horas em zero na tela de quem ainda esta pagando.
 */
export function diasAte(quando: Date, agora: Date = new Date()): number {
  return Math.ceil((quando.getTime() - agora.getTime()) / 86_400_000);
}
