/**
 * Promove ou rebaixa uma conta.
 *
 * O painel de administracao le a coluna `papel` da tabela `usuarios`. Nao ha tela para
 * mudar isso de proposito: a primeira promocao nao teria de onde sair (ninguem e
 * administrador ainda), e uma tela que cria administradores e a tela mais perigosa de
 * um sistema. Pela linha de comando, quem pode promover e quem ja tem a chave do
 * banco - que e a mesma pessoa.
 *
 *   npm run papel -- voce@exemplo.com admin
 *   npm run papel -- voce@exemplo.com cliente
 *   npm run papel -- --listar
 */

import postgres from "postgres";

const sql = postgres(process.env.DATABASE_URL, { max: 1, prepare: false });

try {
  if (process.argv.includes("--listar")) {
    const linhas = await sql`
      select email, papel, criado_em
        from usuarios
       order by papel desc, criado_em`;

    for (const l of linhas) {
      console.log(`${l.papel.padEnd(8)} ${l.email}`);
    }

    console.log(`\n${linhas.length} conta(s).`);
  } else {
    const email = process.argv.find((a) => a.includes("@"));
    const papel = process.argv.includes("cliente") ? "cliente" : "admin";

    if (!email) {
      throw new Error("Passe o e-mail da conta. Veja a lista com --listar.");
    }

    const [linha] = await sql`
      update usuarios set papel = ${papel}
       where email = ${email}
      returning email, papel`;

    if (!linha) {
      throw new Error(`Nao achei nenhuma conta com o e-mail ${email}.`);
    }

    console.log(`${linha.email} agora e ${linha.papel}.`);
  }
} finally {
  await sql.end();
}
