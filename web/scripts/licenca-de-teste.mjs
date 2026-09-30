/**
 * Cria uma conta com licenca ativa, para testar sem passar por pagamento.
 *
 * O acesso e pela conta, entao o que importa aqui e o e-mail: e com ele que voce
 * entra no site e autoriza a maquina. O numero da licenca so serve para conferencia.
 * Marca com `dev-` no e-mail para dar para reconhecer e apagar depois.
 *
 *   npm run licenca:criar          cria a conta e imprime os dados
 *   npm run licenca:limpar         apaga todas as de desenvolvimento
 */

import { randomUUID } from "node:crypto";
import postgres from "postgres";

const PREFIXO = "dev-";
const ALFABETO = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

const sql = postgres(process.env.DATABASE_URL, { max: 1, prepare: false });

function numeroDeLicenca() {
  const grupos = [];

  for (let g = 0; g < 4; g++) {
    let bloco = "";

    for (let i = 0; i < 4; i++) {
      bloco += ALFABETO[Math.floor(Math.random() * ALFABETO.length)];
    }

    grupos.push(bloco);
  }

  return ["PB", ...grupos].join("-");
}

async function limpar() {
  const usuarios = await sql`SELECT id FROM usuarios WHERE email LIKE ${PREFIXO + "%"}`;

  for (const u of usuarios) {
    const licencas = await sql`SELECT id FROM licencas WHERE usuario_id = ${u.id}`;

    for (const l of licencas) {
      await sql`DELETE FROM ativacoes WHERE licenca_id = ${l.id}`;
    }

    await sql`DELETE FROM autorizacoes WHERE usuario_id = ${u.id}`;
    await sql`DELETE FROM licencas WHERE usuario_id = ${u.id}`;
    await sql`DELETE FROM usuarios WHERE id = ${u.id}`;
  }

  console.log(`  ${usuarios.length} usuario(s) de desenvolvimento removido(s)`);
}

async function criar() {
  const email = `${PREFIXO}${randomUUID().slice(0, 8)}@exemplo.invalido`;

  const [usuario] = await sql`
    INSERT INTO usuarios (auth_id, email, nome)
    VALUES (${randomUUID()}, ${email}, 'Licenca de desenvolvimento')
    RETURNING id
  `;

  const numero = numeroDeLicenca();
  const umAno = new Date(Date.now() + 365 * 864e5);

  await sql`
    INSERT INTO licencas (usuario_id, numero, plano, status, max_maquinas, valida_ate)
    VALUES (${usuario.id}, ${numero}, 'anual', 'ativa', 2, ${umAno})
  `;

  console.log();
  console.log(`  conta  : ${email}`);
  console.log(`  licenca: ${numero}`);
  console.log(`  plano  : anual, 2 maquinas, valida ate ${umAno.toISOString().slice(0, 10)}`);
  console.log();
  console.log("  Esta conta existe so na tabela usuarios. Para entrar no site ela");
  console.log("  precisara tambem existir no Supabase Auth - isso vem com a tela de login.");
  console.log();
}

try {
  if (process.argv.includes("--limpar")) {
    await limpar();
  } else {
    await criar();
  }
} finally {
  await sql.end();
}
