/**
 * Cria o .env.local com o que ja da para saber, e gera o par de chaves da licenca.
 *
 * Roda uma vez, por maquina. Nao sobrescreve um .env.local existente: se sobrescrevesse,
 * um `npm run` distraido apagaria a chave privada que assinou os tokens em circulacao e
 * derrubaria a licenca de todo mundo.
 */

import { webcrypto as crypto } from "node:crypto";
import { existsSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const DESTINO = join(dirname(fileURLToPath(import.meta.url)), "..", ".env.local");

if (existsSync(DESTINO)) {
  console.log("  .env.local ja existe - nada foi alterado.");
  console.log("  Apague o arquivo antes se quiser gerar um novo par de chaves.");
  process.exit(0);
}

const par = await crypto.subtle.generateKey(
  { name: "ECDSA", namedCurve: "P-256" },
  true,
  ["sign", "verify"],
);

const privada = Buffer.from(await crypto.subtle.exportKey("pkcs8", par.privateKey)).toString("base64");
const publica = Buffer.from(await crypto.subtle.exportKey("spki", par.publicKey)).toString("base64");

const projeto = process.env.SUPABASE_PROJECT_REF ?? "SEU_PROJETO";
const regiao = process.env.SUPABASE_REGION ?? "us-west-2";

writeFileSync(
  DESTINO,
  `# Gerado por \`npm run env\`. Preencha os campos marcados com <<<.
# Nunca vai para o repositorio: o .gitignore cobre .env*.

# ---------------------------------------------------------------- banco
# App em execucao: pooler, porta 6543.
DATABASE_URL="postgresql://postgres.${projeto}:SENHA@aws-0-${regiao}.pooler.supabase.com:6543/postgres"

# Migracoes: session pooler, porta 5432 - mesmo host de cima, porta diferente.
# Nao use db.PROJETO.supabase.co: o Supabase publica so AAAA para esse nome (IPv6
# puro) e cobra a parte pelo IPv4. Sem IPv6 que funcione, a migracao fica pendurada
# sem erro ate estourar o tempo, parecendo travada em vez de recusada.
DIRECT_URL="postgresql://postgres.${projeto}:SENHA@aws-0-${regiao}.pooler.supabase.com:5432/postgres"
# <<< troque as DUAS ocorrencias de SENHA pela senha do banco

# ---------------------------------------------------------------- autenticacao
NEXT_PUBLIC_SUPABASE_URL="https://${projeto}.supabase.co"

NEXT_PUBLIC_SUPABASE_ANON_KEY=""
# <<< Project Settings > API > anon public

SUPABASE_SERVICE_ROLE_KEY=""
# <<< Project Settings > API > service_role
#     Ignora as regras de acesso do banco: so no servidor, nunca em codigo que
#     chega ao navegador.

# ---------------------------------------------------------------- licenca
# Par ECDSA P-256 gerado agora, para desenvolvimento.
# Ao publicar, gere OUTRO par so para producao: chave que circulou em maquina de
# desenvolvimento nao deve assinar licenca de cliente pagante.
LICENSE_PRIVATE_KEY_PKCS8_B64="${privada}"
LICENSE_PUBLIC_KEY_SPKI_B64="${publica}"

# ---------------------------------------------------------------- pagamento
# Fase 2, depois do CNPJ.
MERCADOPAGO_ACCESS_TOKEN=""
MERCADOPAGO_WEBHOOK_SECRET=""
PAYPAL_CLIENT_ID=""
PAYPAL_CLIENT_SECRET=""
PAYPAL_WEBHOOK_ID=""
`,
  "utf8",
);

console.log("  .env.local criado.");
console.log("  Par de chaves da licenca ja preenchido.");
console.log("  Falta: a senha do banco (2 lugares) e as duas chaves da API.");
