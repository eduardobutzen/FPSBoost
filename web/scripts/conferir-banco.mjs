/**
 * Confere se o banco esta de pe e com o esquema aplicado.
 *
 * Existe para responder "funcionou?" olhando o banco, em vez de perguntar. Nao imprime
 * senha nem chave: so o host, para dar para ver a qual projeto conectou.
 */

import postgres from "postgres";

const url = process.env.DATABASE_URL;

if (!url) {
  console.log("  DATABASE_URL nao definida. Preencha o .env.local.");
  process.exit(1);
}

/**
 * Le o host sem passar a URL inteira por `new URL()`.
 *
 * Quando a senha tem caractere reservado, o construtor lanca - e a mensagem de erro
 * dele carrega a URL COMPLETA, senha inclusive, direto para o terminal e para qualquer
 * log que estiver capturando. Foi exatamente o que aconteceu aqui uma vez.
 */
function hostDe(conexao) {
  const m = /^postgresql:\/\/[^:]+:([^@]*)@([^/?]+)/.exec(conexao);

  if (!m) {
    return { host: null, senhaCrua: null };
  }

  return { host: m[2], senhaCrua: m[1] };
}

const { host, senhaCrua } = hostDe(url);

if (!host) {
  console.log("  DATABASE_URL nao esta no formato postgresql://usuario:senha@host/banco");
  process.exit(1);
}

// Caracteres reservados quebram a URL se nao forem codificados. Avisar qual e o
// problema vale mais que deixar a conexao falhar com "invalid URL".
const reservados = [...new Set([...(senhaCrua ?? "")].filter((c) => "?#@/:[]".includes(c)))];

if (reservados.length > 0) {
  console.log(`  A senha contem caractere reservado de URL: ${reservados.join(" ")}`);
  console.log("  Ou gere uma senha sem esses caracteres, ou troque cada um pelo codigo:");
  console.log("    ? = %3F    # = %23    @ = %40    / = %2F    : = %3A");
  process.exit(1);
}

console.log(`  conectando em ${host}`);

const sql = postgres(url, { max: 1, prepare: false, connect_timeout: 15 });

const ESPERADAS = [
  "assinaturas",
  "autorizacoes",
  "ativacoes",
  "cobrancas",
  "eventos_webhook",
  "licencas",
  "registro_acoes",
  "usuarios",
  "versoes",
];

try {
  const tabelas = await sql`
    SELECT table_name
    FROM information_schema.tables
    WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
    ORDER BY table_name
  `;

  const nomes = tabelas.map((t) => t.table_name);
  const faltando = ESPERADAS.filter((e) => !nomes.includes(e));
  const extras = nomes.filter((n) => !ESPERADAS.includes(n) && n !== "__drizzle_migrations");

  console.log(`  tabelas no banco: ${nomes.length}`);

  for (const nome of ESPERADAS) {
    console.log(`    ${nomes.includes(nome) ? "ok " : "FALTA"}  ${nome}`);
  }

  if (extras.length > 0) {
    console.log(`  outras: ${extras.join(", ")}`);
  }

  // Os tipos enumerados sao parte do esquema tanto quanto as tabelas: sem eles as
  // colunas de status nao existem e nada grava.
  const tipos = await sql`
    SELECT typname FROM pg_type
    WHERE typtype = 'e' AND typnamespace = 'public'::regnamespace
    ORDER BY typname
  `;

  console.log(`  tipos enumerados : ${tipos.length} (${tipos.map((t) => t.typname).join(", ")})`);

  console.log();
  console.log(`  [${faltando.length === 0 ? "OK  " : "FALHA"}] as ${ESPERADAS.length} tabelas existem`);
  console.log(`  [${tipos.length === 7 ? "OK  " : "FALHA"}] os sete tipos existem`);

  if (faltando.length > 0) {
    console.log(`  faltando: ${faltando.join(", ")} - rode \`npm run db:aplicar\``);
  }
} catch (erro) {
  console.log(`  FALHOU: ${erro.message}`);

  if (String(erro.message).includes("password")) {
    console.log("  Parece senha errada no .env.local (em DATABASE_URL e DIRECT_URL).");
  }
} finally {
  await sql.end({ timeout: 5 });
}
