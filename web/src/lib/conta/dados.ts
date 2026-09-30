import { and, desc, eq, isNull } from "drizzle-orm";

import { ativacoes, db, licencas, versoes } from "@/lib/db";

/**
 * O que a area do cliente mostra.
 *
 * Fica separado das telas para poder ser lido de uma vez so: a pagina faz uma chamada
 * e recebe tudo, em vez de cada componente consultar o banco por conta. Com o banco em
 * outro continente, cada ida a mais aparece como pagina lenta.
 */

export interface MaquinaNaConta {
  id: string;
  apelido: string | null;
  impressaoDigital: string;
  primeiroAcesso: Date;
  ultimoAcesso: Date;
}

export interface LicencaNaConta {
  numero: string;
  plano: "mensal" | "anual";
  status: "ativa" | "inadimplente" | "suspensa";
  validaAte: Date;
  maxMaquinas: number;
  maquinas: MaquinaNaConta[];
}

export interface VersaoParaBaixar {
  versao: string;
  publicadaEm: Date;
  notas: string | null;
  tamanhoBytes: number;
}

export interface PainelDoCliente {
  licenca: LicencaNaConta | null;
  versao: VersaoParaBaixar | null;
}

export async function carregarPainel(usuarioId: string): Promise<PainelDoCliente> {
  const [linha] = await db
    .select()
    .from(licencas)
    .where(eq(licencas.usuarioId, usuarioId))
    // Mesma ordem do servico de licenca: a que vale mais tempo primeiro. Sem ordenacao
    // o Postgres devolve qualquer uma, e a tela mostraria uma licenca diferente da que
    // o app esta usando.
    .orderBy(desc(licencas.validaAte), desc(licencas.criadaEm))
    .limit(1);

  const [ultima] = await db
    .select()
    .from(versoes)
    .where(eq(versoes.canal, "estavel"))
    .orderBy(desc(versoes.publicadaEm))
    .limit(1);

  const versao = ultima
    ? {
        versao: ultima.versao,
        publicadaEm: ultima.publicadaEm,
        notas: ultima.notas,
        tamanhoBytes: ultima.tamanhoBytes,
      }
    : null;

  if (!linha) {
    return { licenca: null, versao };
  }

  const maquinas = await db
    .select()
    .from(ativacoes)
    .where(and(eq(ativacoes.licencaId, linha.id), isNull(ativacoes.soltaEm)))
    .orderBy(desc(ativacoes.ultimoAcesso));

  return {
    versao,
    licenca: {
      numero: linha.numero,
      plano: linha.plano,
      status: linha.status,
      validaAte: linha.validaAte,
      maxMaquinas: linha.maxMaquinas,
      maquinas: maquinas.map((m) => ({
        id: m.id,
        apelido: m.apelido,
        impressaoDigital: m.impressaoDigital,
        primeiroAcesso: m.primeiroAcesso,
        ultimoAcesso: m.ultimoAcesso,
      })),
    },
  };
}

/**
 * Solta uma maquina pela area do cliente.
 *
 * Confere o dono antes de mexer. Sem isso, trocar o identificador na requisicao
 * soltaria a maquina de outra pessoa - o tipo de falha que nao aparece em teste feliz
 * e so e descoberta por quem procura.
 */
export async function soltarMaquinaDaConta(
  usuarioId: string,
  ativacaoId: string,
  agora: Date = new Date(),
): Promise<boolean> {
  const [alvo] = await db
    .select({ id: ativacoes.id })
    .from(ativacoes)
    .innerJoin(licencas, eq(licencas.id, ativacoes.licencaId))
    .where(and(eq(ativacoes.id, ativacaoId), eq(licencas.usuarioId, usuarioId)))
    .limit(1);

  if (!alvo) {
    return false;
  }

  await db
    .update(ativacoes)
    // A credencial sai junto: maquina solta nao pode continuar revalidando.
    .set({ soltaEm: agora, tokenHash: null })
    .where(eq(ativacoes.id, alvo.id));

  return true;
}
