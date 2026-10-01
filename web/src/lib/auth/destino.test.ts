import { describe, expect, it } from "vitest";

import { paraLogin } from "./destino";

/**
 * O defeito que este arquivo guarda: o painel mandava todas as seis telas para
 * `?destino=/conta`. Quem clicava num link para o download entrava e caia na visao
 * geral, tendo de procurar de novo o que ja tinha pedido.
 */
describe("para onde mandar quem nao esta logado", () => {
  it("guarda o caminho pedido, nao a raiz do painel", () => {
    expect(paraLogin("/conta/download")).toBe("/entrar?destino=%2Fconta%2Fdownload");
  });

  it("guarda tambem a consulta", () => {
    expect(paraLogin("/conta/pedidos", "?p=2")).toBe("/entrar?destino=%2Fconta%2Fpedidos%3Fp%3D2");
  });

  /**
   * "//exemplo.com" e endereco de outro site sem o esquema. Sem esta recusa, um link
   * preparado usaria o nosso dominio para despachar um cliente logado para fora - e a
   * barra de enderecos diria que ele veio daqui.
   */
  it("recusa endereco que sai do site", () => {
    expect(paraLogin("//exemplo.invalido")).toBe("/entrar?destino=%2Fconta");
    expect(paraLogin("https://exemplo.invalido")).toBe("/entrar?destino=%2Fconta");
  });
});
