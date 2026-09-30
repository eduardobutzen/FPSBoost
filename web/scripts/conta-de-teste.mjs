/**
 * Cria uma conta de verdade no Supabase Auth e uma licenca ativa para ela.
 *
 * Serve para experimentar o fluxo inteiro sem passar por pagamento. Usa o mesmo
 * cadastro que o site usa, entao a conta funciona para entrar normalmente.
 *
 *   npm run conta:criar     cria e imprime e-mail e senha
 *   npm run conta:limpar    apaga as de teste
 */

import { createClient } from "@supabase/supabase-js";
import postgres from "postgres";

const PREFIXO = "teste-";
const ALFABETO = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

const supabase = createClient(
  process.env.NEXT_PUBLIC_SUPABASE_URL,
  // A chave de servico ignora as regras de acesso: precisa dela para criar usuario
  // sem passar por confirmacao de e-mail.
  process.env.SUPABASE_SERVICE_ROLE_KEY,
  { auth: { autoRefreshToken: false, persistSession: false } },
);

const sql = postgres(process.env.DATABASE_URL, { max: 1, prepare: false });

function numeroDeLicenca() {
  const grupos = [];

  for (let g = 0; g < 4; g++) {
    let bloco = "";
    for (let i = 0; i < 4; i++) bloco += ALFABETO[Math.floor(Math.random() * ALFABETO.length)];
    grupos.push(bloco);
  }

  return ["PB", ...grupos].join("-");
}

async function limpar() {
  const { data } = await supabase.auth.admin.listUsers({ perPage: 1000 });
  let apagados = 0;

  for (const u of data?.users ?? []) {
    if (!u.email?.startsWith(PREFIXO)) continue;

    const linhas = await sql`SELECT id FROM usuarios WHERE auth_id = ${u.id}`;

    for (const l of linhas) {
      const lics = await sql`SELECT id FROM licencas WHERE usuario_id = ${l.id}`;
      for (const lic of lics) await sql`DELETE FROM ativacoes WHERE licenca_id = ${lic.id}`;
      await sql`DELETE FROM autorizacoes WHERE usuario_id = ${l.id}`;
      await sql`DELETE FROM licencas WHERE usuario_id = ${l.id}`;
      await sql`DELETE FROM usuarios WHERE id = ${l.id}`;
    }

    await supabase.auth.admin.deleteUser(u.id);
    apagados++;
  }

  console.log(`  ${apagados} conta(s) de teste removida(s)`);
}

async function criar() {
  const email = `${PREFIXO}${Date.now().toString(36)}@exemplo.com`;
  const senha = "teste-" + Math.random().toString(36).slice(2, 10);

  const { data, error } = await supabase.auth.admin.createUser({
    email,
    password: senha,
    // Ja confirmado: esta conta e para teste e nao existe caixa de entrada para ela.
    email_confirm: true,
  });

  if (error) {
    console.log(`  falhou ao criar a conta: ${error.message}`);
    process.exit(1);
  }

  const [usuario] = await sql`
    INSERT INTO usuarios (auth_id, email, nome)
    VALUES (${data.user.id}, ${email}, 'Conta de teste')
    ON CONFLICT (auth_id) DO UPDATE SET email = EXCLUDED.email
    RETURNING id
  `;

  const numero = numeroDeLicenca();
  const umAno = new Date(Date.now() + 365 * 864e5);

  await sql`
    INSERT INTO licencas (usuario_id, numero, plano, status, max_maquinas, valida_ate)
    VALUES (${usuario.id}, ${numero}, 'anual', 'ativa', 2, ${umAno})
  `;

  console.log();
  console.log("  ENTRE COM ESTES DADOS:");
  console.log(`    e-mail: ${email}`);
  console.log(`    senha : ${senha}`);
  console.log();
  console.log(`  licenca: ${numero} (anual, 2 maquinas)`);
  console.log();
}

try {
  if (process.argv.includes("--limpar")) await limpar();
  else await criar();
} finally {
  await sql.end();
}
