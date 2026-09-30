import { webcrypto as crypto } from "node:crypto";

/**
 * Token de licenca offline.
 *
 * O app desktop guarda este token e, enquanto ele valer, abre sem internet. E o que
 * impede queda de conexao de derrubar quem pagou no meio de uma partida.
 *
 * Formato: JWS compacto com ES256 (ECDSA P-256 + SHA-256). A escolha nao foi de gosto:
 * o .NET 10 nao traz Ed25519 de fabrica, e usa-lo exigiria libsodium ou BouncyCastle
 * dentro do instalador - cada DLL nativa a mais e superficie de falso-positivo de
 * antivirus, que e o maior risco de conversao deste produto. ES256 e nativo nos dois
 * lados, sem pacote nenhum.
 */

/** Dias que o app funciona sem falar com o servidor. */
export const DIAS_OFFLINE = 7;

export type LicensePlan = "mensal" | "anual";

export interface LicenseClaims {
  /** Identificador da licenca. */
  sub: string;
  plan: LicensePlan;
  /** Impressao digital da maquina que ativou. */
  fp: string;
  /** Emitido em, em segundos desde 1970. */
  iat: number;
  /** Expira em. Depois disso o app exige revalidacao. */
  exp: number;
}

const enc = new TextEncoder();

function b64url(bytes: ArrayBuffer | Uint8Array): string {
  return Buffer.from(bytes as ArrayBuffer)
    .toString("base64")
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
}

function deB64url(valor: string): Buffer {
  return Buffer.from(valor.replace(/-/g, "+").replace(/_/g, "/"), "base64");
}

/**
 * Par de chaves novo. Roda uma vez, fora da aplicacao: a privada vai para o cofre de
 * variaveis de ambiente do servidor e a publica e embutida no app desktop.
 */
export async function gerarParDeChaves(): Promise<{ privada: string; publica: string }> {
  const par = await crypto.subtle.generateKey(
    { name: "ECDSA", namedCurve: "P-256" },
    true,
    ["sign", "verify"],
  );

  const [privada, publica] = await Promise.all([
    crypto.subtle.exportKey("pkcs8", par.privateKey),
    crypto.subtle.exportKey("spki", par.publicKey),
  ]);

  return {
    privada: Buffer.from(privada).toString("base64"),
    publica: Buffer.from(publica).toString("base64"),
  };
}

async function importarPrivada(pkcs8Base64: string) {
  return crypto.subtle.importKey(
    "pkcs8",
    Buffer.from(pkcs8Base64, "base64"),
    { name: "ECDSA", namedCurve: "P-256" },
    false,
    ["sign"],
  );
}

async function importarPublica(spkiBase64: string) {
  return crypto.subtle.importKey(
    "spki",
    Buffer.from(spkiBase64, "base64"),
    { name: "ECDSA", namedCurve: "P-256" },
    false,
    ["verify"],
  );
}

/** Assina o token. A chave privada nunca sai do servidor. */
export async function assinarToken(
  claims: Omit<LicenseClaims, "iat" | "exp">,
  pkcs8Base64: string,
  agora: Date = new Date(),
): Promise<string> {
  const emitidoEm = Math.floor(agora.getTime() / 1000);

  const corpo: LicenseClaims = {
    ...claims,
    iat: emitidoEm,
    exp: emitidoEm + DIAS_OFFLINE * 24 * 60 * 60,
  };

  const material =
    b64url(enc.encode(JSON.stringify({ alg: "ES256", typ: "JWT" }))) +
    "." +
    b64url(enc.encode(JSON.stringify(corpo)));

  const assinatura = await crypto.subtle.sign(
    { name: "ECDSA", hash: "SHA-256" },
    await importarPrivada(pkcs8Base64),
    enc.encode(material),
  );

  // O WebCrypto produz r||s cru, que e o que o JWS espera - e tambem o que o .NET le
  // com DSASignatureFormat.IeeeP1363FixedFieldConcatenation. Sem esse detalhe do lado
  // de la, toda assinatura e recusada em silencio.
  return material + "." + b64url(assinatura);
}

export type ResultadoDaConferencia =
  | { valido: true; claims: LicenseClaims }
  | { valido: false; motivo: "formato" | "assinatura" | "expirado" | "outra-maquina" };

/**
 * Confere um token. O mesmo algoritmo roda no app desktop; esta versao existe para o
 * servidor poder testar contra o cliente e para os testes fecharem os dois lados.
 */
export async function conferirToken(
  token: string,
  spkiBase64: string,
  opcoes: { fingerprint?: string; agora?: Date } = {},
): Promise<ResultadoDaConferencia> {
  const partes = token.split(".");

  if (partes.length !== 3) {
    return { valido: false, motivo: "formato" };
  }

  let claims: LicenseClaims;

  try {
    claims = JSON.parse(deB64url(partes[1]).toString("utf8"));
  } catch {
    return { valido: false, motivo: "formato" };
  }

  const confere = await crypto.subtle.verify(
    { name: "ECDSA", hash: "SHA-256" },
    await importarPublica(spkiBase64),
    deB64url(partes[2]),
    enc.encode(partes[0] + "." + partes[1]),
  );

  // A assinatura vem antes de tudo: sem ela, o conteudo do token nao vale nada e nem
  // deveria ser lido como verdade.
  if (!confere) {
    return { valido: false, motivo: "assinatura" };
  }

  const agora = Math.floor((opcoes.agora ?? new Date()).getTime() / 1000);

  if (claims.exp <= agora) {
    return { valido: false, motivo: "expirado" };
  }

  if (opcoes.fingerprint !== undefined && claims.fp !== opcoes.fingerprint) {
    return { valido: false, motivo: "outra-maquina" };
  }

  return { valido: true, claims };
}
