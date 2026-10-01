/**
 * Enche a conta de teste com dados plausiveis, para poder ver as telas cheias.
 *
 * As telas mais trabalhosas do painel - o cartao de versao com a soma de verificacao,
 * a lista de computadores, a tabela de pedidos com paginacao - so existem quando ha
 * linha no banco. Sem isto, verificar o painel e verificar seis estados vazios.
 *
 * Tudo que entra leva marca de teste e sai no `--limpar`. As versoes sao globais (nao
 * pertencem a um usuario), entao deixar sobra aqui apareceria para todo mundo: rode a
 * limpeza assim que terminar de olhar.
 *
 *   npm run conta:encher
 *   npm run conta:encher -- --limpar
 */

import postgres from "postgres";

const MARCA = "teste-painel";
const sql = postgres(process.env.DATABASE_URL, { max: 1, prepare: false });

const dias = (n) => new Date(Date.now() - n * 864e5);

async function limpar() {
  const versoes = await sql`delete from versoes where versao like ${MARCA + "%"} returning 1`;
  const cobrancas = await sql`delete from cobrancas where ref_externa like ${MARCA + "%"} returning 1`;
  const ativacoes = await sql`
    delete from ativacoes
     where impressao_digital like ${MARCA + "%"}
    returning 1`;

  console.log(
    `limpo: ${versoes.length} versoes, ${cobrancas.length} cobrancas, ${ativacoes.length} ativacoes`,
  );
}

async function encher(email) {
  const [usuario] = await sql`select id from usuarios where email = ${email}`;

  if (!usuario) {
    throw new Error(`Nao achei a conta ${email}. Rode npm run conta:criar antes.`);
  }

  const [licenca] = await sql`
    select id from licencas
     where usuario_id = ${usuario.id}
     order by valida_ate desc
     limit 1`;

  if (!licenca) {
    throw new Error("A conta nao tem licenca.");
  }

  // ---------------------------------------------------------------- maquinas
  const maquinas = [
    ["PC da sala", 0.02],
    ["Notebook do trabalho", 3],
  ];

  for (const [apelido, diasAtras] of maquinas) {
    await sql`
      insert into ativacoes
        (licenca_id, impressao_digital, apelido, token_hash, primeiro_acesso, ultimo_acesso)
      values (
        ${licenca.id},
        ${MARCA + "-" + apelido.toLowerCase().replace(/\W+/g, "")},
        ${apelido},
        ${MARCA + "-hash"},
        ${dias(40)},
        ${dias(diasAtras)}
      )
      on conflict do nothing`;
  }

  // ---------------------------------------------------------------- versoes
  const versoes = [
    [
      "1.2.0",
      2,
      [
        "Trinta otimizacoes novas: agendamento, rede, disco e privacidade.",
        "As categorias do filtro foram refeitas - Privacidade, Entrada e Interface sairam de dentro de Sistema.",
        "Corrigido o congelamento de 1,4 s ao abrir a aba de otimizacoes.",
      ],
    ],
    [
      "1.1.0",
      21,
      [
        "Aba Backup: pontos de restauracao do Windows e reversao item por item.",
        "Aba Debloat com desinstalacao de apps do Windows e programas de inicializacao.",
        "Os icones dos aplicativos agora aparecem na lista de desinstalacao.",
      ],
    ],
    [
      "1.0.0",
      48,
      [
        "Primeira versao publica.",
        "Medicao de FPS medio, 1% low e frametime com o PresentMon.",
        "Perfis de driver para Counter-Strike 2, Fortnite e GTA V.",
      ],
    ],
  ];

  for (const [versao, diasAtras, notas] of versoes) {
    await sql`
      insert into versoes (versao, canal, arquivo, sha256, tamanho_bytes, notas, publicada_em)
      values (
        ${MARCA + "-" + versao},
        'estavel',
        ${"https://exemplo.invalido/PhantomBoost-" + versao + ".exe"},
        ${[...crypto.getRandomValues(new Uint8Array(32))]
          .map((b) => b.toString(16).padStart(2, "0"))
          .join("")},
        ${58 * 1024 * 1024 + Math.round(Math.random() * 4e6)},
        ${notas.join("\n")},
        ${dias(diasAtras)}
      )
      on conflict do nothing`;
  }

  // ---------------------------------------------------------------- cobrancas
  // Onze para a tabela passar de uma pagina: a paginacao so e verificavel quando
  // existe uma segunda pagina para onde ir.
  const estados = [
    "aprovada", "aprovada", "aprovada", "recusada", "aprovada",
    "aprovada", "estornada", "aprovada", "aprovada", "recusada", "pendente",
  ];

  for (const [i, status] of estados.entries()) {
    const quando = dias(i * 30 + 2);

    await sql`
      insert into cobrancas
        (usuario_id, provedor, ref_externa, valor_centavos, moeda, status, paga_em, criada_em)
      values (
        ${usuario.id},
        ${i % 4 === 3 ? "paypal" : "mercadopago"},
        ${MARCA + "-" + i},
        ${2990},
        'BRL',
        ${status},
        ${status === "aprovada" ? quando : null},
        ${quando}
      )
      on conflict do nothing`;
  }

  console.log(`cheia: ${maquinas.length} maquinas, ${versoes.length} versoes, ${estados.length} cobrancas`);
}

try {
  if (process.argv.includes("--limpar")) {
    await limpar();
  } else {
    const email = process.argv.find((a) => a.includes("@"));

    if (!email) {
      throw new Error("Passe o e-mail da conta de teste.");
    }

    await encher(email);
  }
} finally {
  await sql.end();
}
