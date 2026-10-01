/**
 * Para onde mandar quem chegou sem sessao.
 *
 * Fica separado do `proxy.ts` para poder ser testado: o proxy roda antes de tudo e
 * carrega cliente de autenticacao junto, e o valor que interessa aqui e uma string.
 */

/**
 * O endereco de login que preserva o caminho pedido.
 *
 * O primeiro painel mandava todo mundo para <code>?destino=/conta</code>, porque a
 * checagem morava no layout e componente de servidor nao conhece o caminho atual.
 * Quem clicava num link para a tela de download caia na visao geral depois de entrar,
 * e tinha de procurar de novo o que ja tinha pedido.
 */
export function paraLogin(caminho: string, consulta = ""): string {
  const destino = `${caminho}${consulta}`;

  // Barra dupla no comeco e endereco de outro site sem o esquema: "//exemplo.com" leva
  // para fora. Nao deve acontecer vindo do proxy, mas esta funcao existe justamente
  // para ser o lugar onde isso e decidido.
  const seguro = destino.startsWith("/") && !destino.startsWith("//") ? destino : "/conta";

  return `/entrar?destino=${encodeURIComponent(seguro)}`;
}
