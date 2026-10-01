/**
 * Envia um pacote do app para o armazenamento e publica a versao.
 *
 * Faz o que a tela de Versoes faz, mas com o arquivo junto: a tela recebe um endereco
 * pronto, e alguem precisa colocar o arquivo em algum lugar antes. Enquanto nao houver
 * instalador assinado e pagina de release, esse lugar e o balde do Supabase.
 *
 *   npm run app:publicar -- C:\caminho\PhantomBoost-1.0.0.zip 1.0.0 --notas notas.txt
 */

import { createHash } from "node:crypto";
import { readFileSync, statSync } from "node:fs";
import { basename } from "node:path";

import { createClient } from "@supabase/supabase-js";
import postgres from "postgres";

const BALDE = "aplicativo";

function opcao(nome) {
  const i = process.argv.indexOf(`--${nome}`);

  return i >= 0 ? process.argv[i + 1] : undefined;
}

const caminho = process.argv[2];
const versao = process.argv[3];

if (!caminho || !/^\d+\.\d+\.\d+$/.test(versao ?? "")) {
  console.log("uso: npm run app:publicar -- <arquivo> <1.2.3> [--notas notas.txt] [--canal beta]");
  process.exit(1);
}

const bytes = readFileSync(caminho);
const tamanho = statSync(caminho).size;
const sha256 = createHash("sha256").update(bytes).digest("hex");
const canal = opcao("canal") === "beta" ? "beta" : "estavel";
const notas = opcao("notas") ? readFileSync(opcao("notas"), "utf8").trim() : null;

const supabase = createClient(
  process.env.NEXT_PUBLIC_SUPABASE_URL,
  process.env.SUPABASE_SERVICE_ROLE_KEY,
  { auth: { autoRefreshToken: false, persistSession: false } },
);

// O caminho carrega a versao: assim um pacote publicado nunca e sobrescrito por
// outro, e quem baixou a 1.0.0 continua podendo baixar exatamente aquele arquivo.
const destino = `${versao}/${basename(caminho)}`;

/*
 * O tipo sai da extensao. Mandar um instalador como application/zip faz o navegador
 * salvar com o nome certo e o conteudo certo, mas alguns antivirus e proxies olham o
 * cabecalho antes do nome - e um .exe anunciado como zip e exatamente o padrao que
 * eles tratam como tentativa de disfarce.
 */
const TIPOS = {
  zip: "application/zip",
  exe: "application/vnd.microsoft.portable-executable",
  msi: "application/x-msi",
};

const extensao = caminho.split(".").pop().toLowerCase();

const { error: erroEnvio } = await supabase.storage
  .from(BALDE)
  .upload(destino, bytes, {
    contentType: TIPOS[extensao] ?? "application/octet-stream",
    upsert: true,
  });

if (erroEnvio) {
  console.log("falhou o envio:", erroEnvio.message);
  process.exit(1);
}

const { data } = supabase.storage.from(BALDE).getPublicUrl(destino);

const sql = postgres(process.env.DATABASE_URL, { max: 2, prepare: false });

try {
  await sql`
    insert into versoes (versao, canal, arquivo, sha256, tamanho_bytes, notas)
    values (${versao}, ${canal}, ${data.publicUrl}, ${sha256}, ${tamanho}, ${notas})
    on conflict (canal, versao) do update
      set arquivo = excluded.arquivo,
          sha256 = excluded.sha256,
          tamanho_bytes = excluded.tamanho_bytes,
          notas = excluded.notas`;

  console.log(`publicada ${versao} (${canal})`);
  console.log(`  endereco : ${data.publicUrl}`);
  console.log(`  tamanho  : ${(tamanho / 1024 / 1024).toFixed(1)} MB`);
  console.log(`  sha256   : ${sha256}`);
} finally {
  await sql.end();
}
