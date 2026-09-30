import { createHash, randomBytes, timingSafeEqual } from "node:crypto";

/**
 * Os segredos do fluxo de autorizacao pelo navegador.
 *
 * Sao tres coisas diferentes e vale nao confundi-las:
 *
 * - <b>verificador</b>: sorteado pelo app e nunca sai dele ate a hora da troca.
 * - <b>desafio</b>: o hash do verificador, que viaja pela URL e fica no banco.
 * - <b>codigo</b>: o que o navegador devolve ao app, de uso unico.
 *
 * Por que os dois primeiros existem: o codigo volta pela barra de enderecos, que e um
 * lugar barulhento - fica no historico, pode aparecer em log de extensao. Sozinho ele
 * nao serve para nada, porque a troca tambem exige o verificador, que nunca esteve la.
 */

const TAMANHO = 32;

export function sortear(): string {
  return randomBytes(TAMANHO).toString("base64url");
}

export function desafioDe(verificador: string): string {
  return createHash("sha256").update(verificador).digest("base64url");
}

/**
 * Guarda em hash, nunca em claro.
 * <p>
 * O codigo de autorizacao e o token do dispositivo sao credenciais: se o banco vazar,
 * o que esta nele nao pode servir para entrar. E o mesmo raciocinio de senha.
 */
export function guardavel(segredo: string): string {
  return createHash("sha256").update(segredo).digest("hex");
}

/**
 * Compara em tempo constante.
 * <p>
 * Comparacao comum vaza, pelo tempo que leva, quantos caracteres iniciais batem. Com
 * muitas tentativas isso permite descobrir um segredo caractere a caractere.
 */
export function confere(a: string, b: string): boolean {
  const x = Buffer.from(a);
  const y = Buffer.from(b);

  // timingSafeEqual exige mesmo tamanho; tamanhos diferentes ja sao diferentes.
  return x.length === y.length && timingSafeEqual(x, y);
}
