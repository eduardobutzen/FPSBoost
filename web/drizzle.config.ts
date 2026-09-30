import { defineConfig } from "drizzle-kit";

/**
 * Migracoes sao geradas como SQL e ficam versionadas em `drizzle/`.
 *
 * Nada de aplicar mudanca de esquema direto no banco a partir do codigo: o arquivo SQL
 * pode ser lido antes de rodar, e num banco que guarda licenca e venda ler antes de
 * aplicar nao e preciosismo.
 */
export default defineConfig({
  schema: "./src/lib/db/schema.ts",
  out: "./drizzle",
  dialect: "postgresql",
  dbCredentials: {
    // Conexao direta, nao o pooler: migracao e DDL dentro de transacao com trava, e o
    // pooler em modo transacao nao mantem sessao entre comandos. Cai para DATABASE_URL
    // so para nao quebrar quem ainda nao separou as duas.
    url: process.env.DIRECT_URL ?? process.env.DATABASE_URL ?? "",
  },
  strict: true,
  verbose: true,
});
