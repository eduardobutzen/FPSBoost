import { drizzle } from "drizzle-orm/postgres-js";
import postgres from "postgres";

import * as schema from "./schema";

/**
 * Conexao com o Postgres do Supabase.
 *
 * Use sempre a URL do <b>pooler</b> na porta 6543, nao a conexao direta na 5432. O
 * Next.js abre e fecha contextos o tempo todo, e a conexao direta do Supabase tem um
 * teto baixo de conexoes simultaneas - estourar esse teto derruba o site inteiro num
 * pico de acesso, que e justamente quando ele nao pode cair.
 */
function urlDoBanco(): string {
  const url = process.env.DATABASE_URL;

  if (!url) {
    throw new Error(
      "DATABASE_URL nao definida. Copie .env.example para .env.local e cole a URL de " +
        "conexao do Supabase (Project Settings > Database > Connection pooling).",
    );
  }

  return url;
}

// Uma conexao por processo. Em desenvolvimento o Next recarrega o modulo a cada
// alteracao, e sem guardar no globalThis cada recarga abriria um pool novo ate o
// banco recusar novas conexoes.
const global_ = globalThis as unknown as { __pg?: ReturnType<typeof postgres> };

const cliente =
  global_.__pg ??
  postgres(urlDoBanco(), {
    // O pooler ja multiplexa; mais que isso por processo so desperdica.
    max: 5,
    // prepare desligado e exigencia do pooler em modo transacao.
    prepare: false,
  });

if (process.env.NODE_ENV !== "production") {
  global_.__pg = cliente;
}

export const db = drizzle(cliente, { schema });

export * from "./schema";
