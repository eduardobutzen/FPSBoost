import { describe, expect, it } from "vitest";

import { enderecoDeRetorno } from "./retorno";

/**
 * O endereco de retorno e o ponto onde um redirecionamento aberto nasceria.
 *
 * O parametro de porta vem da URL, ou seja, de quem clicou no link. Se ele pudesse
 * virar um host qualquer, bastaria um link preparado para o seu proprio dominio
 * entregar um codigo de autorizacao a outro servidor - e a barra de enderecos diria
 * que a origem era voce.
 */
describe("endereco de retorno", () => {
  it("aponta sempre para a maquina local", () => {
    const url = new URL(enderecoDeRetorno(52341, "cod", "est"));

    expect(url.hostname).toBe("127.0.0.1");
    expect(url.protocol).toBe("http:");
    expect(url.port).toBe("52341");
    expect(url.pathname).toBe("/cb");
  });

  it("leva codigo e estado", () => {
    const url = new URL(enderecoDeRetorno(52341, "abc-123", "xyz"));

    expect(url.searchParams.get("codigo")).toBe("abc-123");
    expect(url.searchParams.get("estado")).toBe("xyz");
  });

  it("escapa o que vai na URL", () => {
    // Codigo em base64url nao traz esses caracteres, mas confiar nisso e como nao
    // escapar nada: a protecao tem que valer para o que chegar.
    const url = new URL(enderecoDeRetorno(52341, "a&b=c#d", "e f"));

    expect(url.searchParams.get("codigo")).toBe("a&b=c#d");
    expect(url.searchParams.get("estado")).toBe("e f");
  });

  it.each([
    ["porta fora da faixa alta", 70000],
    ["porta reservada", 80],
    ["porta zero", 0],
    ["porta negativa", -1],
    ["porta fracionada", 8080.5],
    ["nao e numero", Number.NaN],
  ])("recusa %s", (_nome, porta) => {
    expect(() => enderecoDeRetorno(porta, "cod", "est")).toThrow();
  });

  /**
   * A tentativa direta: passar algo que, concatenado, viraria outro host. Como a porta
   * so e aceita como inteiro, nada disso chega a montar uma URL.
   */
  it.each([
    "1024@site-falso.com",
    "1024/../..",
    "1024 evil.com",
  ])("recusa tentativa de trocar o host: %s", (tentativa) => {
    expect(() => enderecoDeRetorno(Number(tentativa), "cod", "est")).toThrow();
  });
});
