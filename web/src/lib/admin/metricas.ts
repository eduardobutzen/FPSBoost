import { sql } from "drizzle-orm";

import { db } from "@/lib/db";

/**
 * Os numeros da visao geral do administrador.
 *
 * <p>Tudo num <b>unico</b> SELECT, com subconsultas escalares. A primeira versao fazia
 * doze consultas em <code>Promise.all</code>, e isso produziu uma pagina que nunca
 * terminava de carregar - nao lenta: <i>travada</i>.</p>
 *
 * <p>Medido: com o pool do postgres.js em <code>max: N</code>, N consultas simultaneas
 * respondem em ~1,3 s; N+1 fica presa para sempre contra o pooler do Supabase. A fila
 * interna do postgres.js nao volta a andar. Com <code>max: 5</code>, cinco consultas
 * paralelas levam 1,4 s e oito nunca voltam - mesmo depois de o pool ja estar cheio e
 * saudavel.</p>
 *
 * <p>Uma consulta so e a resposta certa aqui de qualquer forma: o banco esta em outro
 * continente, e doze idas e voltas custariam mais que a conta inteira que elas fazem.
 * O limite do pool deixou de ser um detalhe de configuracao e virou um precipicio, e
 * codigo que chega perto dele nao deve existir.</p>
 */

export interface Metricas {
  clientes: number;
  clientesNovos30d: number;
  licencasAtivas: number;
  licencasPendentes: number;
  licencasSuspensas: number;
  vencendo7d: number;
  maquinasAtivas: number;
  receitaTotalCentavos: number;
  receita30dCentavos: number;
  cobrancasRecusadas30d: number;
  /** Pagamento que chegou e nunca virou licenca. Zero e o unico numero aceitavel. */
  webhooksTravados: number;
  receitaPorMes: { mes: string; centavos: number }[];
}

/** `db.execute` exige um tipo indexavel: e uma linha crua do Postgres, nao um modelo. */
interface LinhaCrua extends Record<string, unknown> {
  clientes: string;
  clientes_novos: string;
  lic_ativas: string;
  lic_pendentes: string;
  lic_suspensas: string;
  vencendo: string;
  maquinas: string;
  receita_total: string;
  receita_30d: string;
  recusadas_30d: string;
  webhooks_travados: string;
}

export async function carregarMetricas(agora: Date = new Date()): Promise<Metricas> {
  const quando = agora.toISOString();

  // Os valores saem como texto (count e bigint; sum de inteiro tambem) e viram numero
  // de proposito aqui, num lugar so - e nao espalhados por doze pontos da tela.
  const [linha] = await db.execute<LinhaCrua>(sql`
    select
      (select count(*) from usuarios where papel = 'cliente')::text as clientes,

      (select count(*) from usuarios
        where papel = 'cliente'
          and criado_em >= ${quando}::timestamptz - interval '30 days')::text as clientes_novos,

      (select count(*) from licencas where status = 'ativa')::text as lic_ativas,
      (select count(*) from licencas where status = 'inadimplente')::text as lic_pendentes,
      (select count(*) from licencas where status = 'suspensa')::text as lic_suspensas,

      (select count(*) from licencas
        where status = 'ativa'
          and valida_ate >= ${quando}::timestamptz
          and valida_ate < ${quando}::timestamptz + interval '7 days')::text as vencendo,

      (select count(*) from ativacoes where solta_em is null)::text as maquinas,

      (select coalesce(sum(valor_centavos), 0) from cobrancas
        where status = 'aprovada')::text as receita_total,

      (select coalesce(sum(valor_centavos), 0) from cobrancas
        where status = 'aprovada'
          and paga_em >= ${quando}::timestamptz - interval '30 days')::text as receita_30d,

      (select count(*) from cobrancas
        where status = 'recusada'
          and criada_em >= ${quando}::timestamptz - interval '30 days')::text as recusadas_30d,

      (select count(*) from eventos_webhook
        where processado_em is null
          and erro is not null)::text as webhooks_travados
  `);

  return {
    clientes: Number(linha.clientes),
    clientesNovos30d: Number(linha.clientes_novos),
    licencasAtivas: Number(linha.lic_ativas),
    licencasPendentes: Number(linha.lic_pendentes),
    licencasSuspensas: Number(linha.lic_suspensas),
    vencendo7d: Number(linha.vencendo),
    maquinasAtivas: Number(linha.maquinas),
    receitaTotalCentavos: Number(linha.receita_total),
    receita30dCentavos: Number(linha.receita_30d),
    cobrancasRecusadas30d: Number(linha.recusadas_30d),
    webhooksTravados: Number(linha.webhooks_travados),
    receitaPorMes: await receitaMensal(quando),
  };
}

/**
 * Receita aprovada dos ultimos seis meses.
 *
 * <p>Fica separada porque devolve seis linhas, e nao uma. Corre depois da outra, nao
 * em paralelo: duas consultas simultaneas estao longe do limite do pool, mas o ganho
 * seria de milissegundos e a regra "nenhuma tela abre varias conexoes" vale mais do
 * que o ganho.</p>
 *
 * <p>A serie vem do <code>generate_series</code> e nao do resultado das cobrancas: mes
 * sem venda precisa aparecer como zero. Se a lista saisse so das linhas existentes, um
 * mes ruim sumiria do grafico e a queda ficaria invisivel - que e exatamente o que se
 * quer enxergar.</p>
 */
async function receitaMensal(quando: string): Promise<{ mes: string; centavos: number }[]> {
  const linhas = await db.execute<{ mes: string; centavos: string }>(sql`
    with meses as (
      select generate_series(
        date_trunc('month', ${quando}::timestamptz) - interval '5 months',
        date_trunc('month', ${quando}::timestamptz),
        interval '1 month'
      ) as mes
    )
    select to_char(meses.mes, 'YYYY-MM') as mes,
           coalesce(sum(c.valor_centavos), 0)::text as centavos
      from meses
      left join cobrancas c
        on c.status = 'aprovada'
       and date_trunc('month', c.paga_em) = meses.mes
     group by meses.mes
     order by meses.mes
  `);

  return [...linhas].map((l) => ({ mes: l.mes, centavos: Number(l.centavos) }));
}
