import { describe, expect, it } from "vitest";

import { conferir } from "./publicacao";

/**
 * A validacao da publicacao.
 *
 * <p>Pura, entao e barata de testar - e o que ela guarda e caro: uma versao publicada
 * com soma de verificacao errada faz todo cliente que conferir concluir que baixou um
 * arquivo adulterado, e um endereco em http entrega o instalador a quem estiver no
 * meio do caminho.</p>
 */

const BOM = {
  versao: "1.2.0",
  canal: "estavel" as const,
  arquivo: "https://exemplo.invalido/PhantomBoost-1.2.0.exe",
  sha256: "a".repeat(64),
  tamanhoBytes: 61_000_000,
  notas: "Primeira linha\nSegunda linha",
};

describe("conferir o rascunho da versao", () => {
  it("aceita um rascunho completo", () => {
    const { erros, limpo } = conferir(BOM);

    expect(erros).toEqual([]);
    expect(limpo?.versao).toBe("1.2.0");
  });

  /**
   * O app compara versoes para decidir se ha atualizacao. "1.2" contra "1.2.0" e o
   * tipo de diferenca que faz a comparacao mentir sem erro nenhum aparecer.
   */
  it("exige tres numeros na versao", () => {
    expect(conferir({ ...BOM, versao: "1.2" }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, versao: "v1.2.0" }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, versao: "" }).erros).toHaveLength(1);
  });

  /** O instalador e exatamente o arquivo que nao pode trafegar em claro. */
  it("recusa endereco que nao seja https", () => {
    expect(conferir({ ...BOM, arquivo: "http://exemplo.invalido/a.exe" }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, arquivo: "exemplo.invalido/a.exe" }).erros).toHaveLength(1);
  });

  it("exige SHA-256 com 64 hexadecimais", () => {
    expect(conferir({ ...BOM, sha256: "abc" }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, sha256: "z".repeat(64) }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, sha256: "a".repeat(63) }).erros).toHaveLength(1);
  });

  /** Colar a soma do PowerShell traz maiusculas. Recusar isso seria atrito a toa. */
  it("aceita SHA-256 em maiusculas e guarda em minusculas", () => {
    const { limpo } = conferir({ ...BOM, sha256: "A".repeat(64) });

    expect(limpo?.sha256).toBe("a".repeat(64));
  });

  it("recusa tamanho zero ou texto", () => {
    expect(conferir({ ...BOM, tamanhoBytes: 0 }).erros).toHaveLength(1);
    expect(conferir({ ...BOM, tamanhoBytes: Number("grande") }).erros).toHaveLength(1);
  });

  it("junta todos os erros de uma vez", () => {
    const { erros } = conferir({ versao: "x", arquivo: "ftp://a", sha256: "", tamanhoBytes: -1 });

    // Devolver um erro por vez faria quem publica descobrir os quatro em quatro idas.
    expect(erros).toHaveLength(4);
  });

  it("canal desconhecido vira estavel", () => {
    expect(conferir({ ...BOM, canal: "roxo" as never }).limpo?.canal).toBe("estavel");
    expect(conferir({ ...BOM, canal: "beta" }).limpo?.canal).toBe("beta");
  });
});
