/**
 * Gera os vetores de teste que os dois lados conferem.
 *
 * O token e assinado aqui, em TypeScript, e verificado tanto pelos testes deste
 * projeto quanto pelos testes em C# do app desktop. Sao duas implementacoes do mesmo
 * formato: sem um arquivo comum para as duas conferirem, elas divergem e o sintoma
 * chega ao usuario como "minha licenca nao funciona", sem erro nenhum em log.
 *
 * Rode com `npm run vetores` quando o formato do token mudar de proposito. O par de
 * chaves aqui e descartavel e existe so para teste - nunca use em producao.
 */

import { webcrypto as crypto } from "node:crypto";
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const AQUI = dirname(fileURLToPath(import.meta.url));
const DESTINOS = [
  join(AQUI, "..", "src", "lib", "license", "fixtures"),
  // Pasta do projeto .NET, que mantem a grafia antiga com N.
  join(AQUI, "..", "..", "tests", "PhantonBoost.Licensing.Tests", "fixtures"),
];

const b64url = (b) =>
  Buffer.from(b).toString("base64").replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");

const enc = new TextEncoder();

const par = await crypto.subtle.generateKey(
  { name: "ECDSA", namedCurve: "P-256" },
  true,
  ["sign", "verify"],
);

const publica = Buffer.from(await crypto.subtle.exportKey("spki", par.publicKey)).toString("base64");

async function assinar(corpo) {
  const material =
    b64url(enc.encode(JSON.stringify({ alg: "ES256", typ: "JWT" }))) +
    "." +
    b64url(enc.encode(JSON.stringify(corpo)));

  const assinatura = await crypto.subtle.sign(
    { name: "ECDSA", hash: "SHA-256" },
    par.privateKey,
    enc.encode(material),
  );

  return material + "." + b64url(assinatura);
}

// Momento fixo: os testes dos dois lados usam este "agora", entao o vetor nao vence
// sozinho com o passar do tempo e nao vira teste que quebra sem ninguem mexer em nada.
const AGORA = 1790000000;
const SETE_DIAS = 7 * 24 * 60 * 60;

const valido = await assinar({
  sub: "lic_vetor",
  plan: "anual",
  fp: "maquina-de-teste",
  iat: AGORA,
  exp: AGORA + SETE_DIAS,
});

const expirado = await assinar({
  sub: "lic_vetor",
  plan: "anual",
  fp: "maquina-de-teste",
  iat: AGORA - 10 * 24 * 60 * 60,
  exp: AGORA - 3 * 24 * 60 * 60,
});

// Adulterado: corpo trocado para um plano que ninguem vendeu, mantendo a assinatura
// original. E a tentativa mais obvia de fraude, e os dois lados precisam recusar.
const partes = valido.split(".");
const corpoFalso = JSON.parse(
  Buffer.from(partes[1].replace(/-/g, "+").replace(/_/g, "/"), "base64").toString("utf8"),
);
corpoFalso.plan = "vitalicio";

const adulterado = partes[0] + "." + b64url(enc.encode(JSON.stringify(corpoFalso))) + "." + partes[2];

const vetores = { publica, agora: AGORA, valido, adulterado, expirado };
const json = JSON.stringify(vetores, null, 2) + "\n";

for (const destino of DESTINOS) {
  mkdirSync(destino, { recursive: true });
  writeFileSync(join(destino, "vetores.json"), json);
  console.log("  gravado em", join(destino, "vetores.json"));
}
