/**
 * Concede uma licenca a uma conta que ja existe.
 *
 * Enquanto o pagamento nao esta ligado, toda venda e manual - e a primeira de todas e
 * a sua propria, que precisa existir antes de haver painel de administracao para
 * criar as outras. Depois que o Mercado Pago entrar, quem escreve nesta tabela e o
 * webhook, e este script continua servindo para cortesia, reposicao e teste.
 *
 *   npm run licenca -- voce@exemplo.com
 *   npm run licenca -- voce@exemplo.com --plano mensal --maquinas 3 --dias 30
 */

import postgres from "postgres";

const sql = postgres(process.env.DATABASE_URL, { max: 2, prepare: false });

/**
 * Alfabeto sem I, L, O e U.
 *
 * I e 1, O e 0 e L e | sao confundidos por quem le em voz alta num chamado, e U vira
 * V em fonte estreita. O numero existe justamente para ser ditado.
 */
const ALFABETO = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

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

function opcao(nome, padrao) {
  const i = process.argv.indexOf(`--${nome}`);

  return i >= 0 && process.argv[i + 1] ? process.argv[i + 1] : padrao;
}

try {
  const email = process.argv.find((a) => a.includes("@"));

  if (!email) {
    throw new Error("Passe o e-mail da conta. Ela precisa ja ter entrado no site uma vez.");
  }

  const plano = opcao("plano", "anual") === "mensal" ? "mensal" : "anual";
  const maquinas = Math.max(1, Math.min(20, Number(opcao("maquinas", 3))));
  const dias = Number(opcao("dias", plano === "anual" ? 365 : 30));

  const [usuario] = await sql`select id, email from usuarios where email = ${email}`;

  if (!usuario) {
    throw new Error(
      `Nao achei a conta ${email}. Ela so aparece na tabela depois do primeiro login ` +
        "no site - entre uma vez em /entrar e rode de novo.",
    );
  }

  // Se ja houver licenca, renova em vez de criar uma segunda: duas licencas na mesma
  // conta confundem a area do cliente, que mostra a de maior validade.
  const [existente] = await sql`
    select id, numero from licencas
     where usuario_id = ${usuario.id}
     order by valida_ate desc
     limit 1`;

  const ate = new Date(Date.now() + dias * 864e5);

  if (existente) {
    await sql`
      update licencas
         set status = 'ativa', plano = ${plano}, max_maquinas = ${maquinas}, valida_ate = ${ate}
       where id = ${existente.id}`;

    console.log(`licenca ${existente.numero} renovada`);
  } else {
    const numero = numeroDeLicenca();

    await sql`
      insert into licencas (usuario_id, numero, plano, status, max_maquinas, valida_ate)
      values (${usuario.id}, ${numero}, ${plano}, 'ativa', ${maquinas}, ${ate})`;

    console.log(`licenca ${numero} criada`);
  }

  console.log(`  conta    : ${usuario.email}`);
  console.log(`  plano    : ${plano}`);
  console.log(`  maquinas : ${maquinas}`);
  console.log(`  vale ate : ${ate.toLocaleDateString("pt-BR")}`);
} finally {
  await sql.end();
}
