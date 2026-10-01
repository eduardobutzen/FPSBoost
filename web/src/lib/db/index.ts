import { drizzle } from "drizzle-orm/postgres-js";
import postgres from "postgres";

import * as schema from "./schema";

/**
 * Conexao com o Postgres.
 *
 * A conexao e criada na PRIMEIRA CONSULTA, nao ao importar o modulo. A diferenca
 * importa mais do que parece: o `next build` avalia os modulos das paginas, e se a
 * conexao nascesse aqui, faltar uma variavel de ambiente derrubaria a compilacao
 * inteira - com o sintoma sendo um site publicado vazio, sem pagina nenhuma, que e o
 * tipo de falha que custa horas para diagnosticar porque nada aponta para o banco.
 *
 * Compilar nao precisa de banco. Atender pedido precisa.
 */

/**
 * Use sempre a URL do <b>pooler</b>, porta 6543. A conexao direta do Supabase tem teto
 * baixo de conexoes simultaneas, e o Next abre e fecha contextos o tempo todo - o teto
 * estoura justamente num pico de acesso, que e quando o site nao pode cair.
 */
function conectar() {
  const url = process.env.DATABASE_URL;

  if (!url) {
    throw new Error(
      "DATABASE_URL nao definida. Em desenvolvimento, copie .env.example para " +
        ".env.local; na Vercel, defina em Settings > Environment Variables.",
    );
  }

  return postgres(url, {
    /*
     * Este numero nao e um ajuste fino: e um precipicio, e esta aqui com folga de
     * proposito.
     *
     * Medido contra o pooler do Supabase: com `max: N`, N consultas simultaneas
     * respondem em ~1,3 s e N+1 NUNCA VOLTA. Nao fica lenta - a fila interna do
     * postgres.js nao volta a andar, e a funcao na Vercel gasta o tempo limite
     * inteiro esperando. Reproduzido com max 5 (5 ok em 1,4 s, 8 travadas aos 20 s,
     * inclusive com o pool ja cheio e saudavel) e com max 12 (12 em 1,3 s, e rodadas
     * seguintes em 220 ms).
     *
     * A regra que vale: nenhuma pagina pode disparar mais consultas simultaneas do
     * que este numero. Dez da folga sobre o maior leque que existe hoje, que e quatro.
     * Se um dia faltar, a correcao certa e juntar consultas - nao subir este valor.
     */
    max: 10,
    // prepare desligado e exigencia do pooler em modo transacao.
    prepare: false,
  });
}

// Uma conexao por processo. Em desenvolvimento o Next recarrega o modulo a cada
// alteracao, e sem guardar no globalThis cada recarga abriria um pool novo ate o
// banco recusar novas conexoes.
const global_ = globalThis as unknown as {
  __pg?: ReturnType<typeof postgres>;
  __db?: ReturnType<typeof drizzle<typeof schema>>;
};

function instancia() {
  if (!global_.__db) {
    global_.__pg ??= conectar();
    global_.__db = drizzle(global_.__pg, { schema });
  }

  return global_.__db;
}

/**
 * O acesso ao banco.
 *
 * E um Proxy para que `instancia()` so rode quando alguem realmente consultar algo -
 * importar este modulo continua sendo de graca, inclusive durante a compilacao.
 */
export const db = new Proxy({} as ReturnType<typeof drizzle<typeof schema>>, {
  get: (_alvo, propriedade) => Reflect.get(instancia(), propriedade),
});

export * from "./schema";
