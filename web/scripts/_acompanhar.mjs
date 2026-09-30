import postgres from "postgres";
const sql = postgres(process.env.DATABASE_URL, { max: 1, prepare: false });

const aut = await sql`SELECT usado_em, expira_em, apelido FROM autorizacoes ORDER BY criado_em DESC LIMIT 3`;
console.log(`  autorizacoes pedidas: ${aut.length}`);
for (const a of aut) {
  console.log(`    ${a.apelido ?? "(sem nome)"}  ${a.usado_em ? "TROCADA" : "aguardando"}`);
}

const at = await sql`
  SELECT a.apelido, a.impressao_digital, a.ultimo_acesso, a.token_hash IS NOT NULL AS tem_token
  FROM ativacoes a WHERE a.solta_em IS NULL ORDER BY a.ultimo_acesso DESC`;
console.log(`  maquinas ativas: ${at.length}`);
for (const m of at) {
  console.log(`    ${m.apelido ?? "(sem nome)"}  fp=${m.impressao_digital.slice(0,10)}...  credencial=${m.tem_token ? "sim" : "NAO"}`);
}
await sql.end();
