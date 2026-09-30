/**
 * Para onde o navegador volta depois de o cliente autorizar.
 *
 * Fica fora do arquivo de acoes de proposito: num modulo marcado com "use server"
 * toda exportacao precisa ser funcao assincrona, e esta e uma funcao pura que existe
 * para ser testada sozinha. Descobri isso no build de producao - em desenvolvimento
 * passava.
 */

/** Faixa de portas que o sistema entrega a quem pede uma porta livre. */
const PORTA_MINIMA = 1024;
const PORTA_MAXIMA = 65535;

/**
 * O destino do retorno e sempre a maquina local, nunca um endereco arbitrario.
 *
 * Sem esta checagem, o parametro de porta viraria um redirecionamento aberto: bastava
 * um link com destino trocado para o seu dominio devolver um codigo de autorizacao a
 * outro servidor, com a barra de enderecos dizendo que a origem era voce.
 */
export function enderecoDeRetorno(porta: number, codigo: string, estado: string): string {
  if (!Number.isInteger(porta) || porta < PORTA_MINIMA || porta > PORTA_MAXIMA) {
    throw new Error("Porta invalida.");
  }

  const url = new URL(`http://127.0.0.1:${porta}/cb`);

  url.searchParams.set("codigo", codigo);
  url.searchParams.set("estado", estado);

  return url.toString();
}
