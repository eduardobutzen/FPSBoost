import { describe, expect, it } from "vitest";

import { conferirFoto, LIMITE_DA_FOTO } from "./perfil";

/**
 * A conferencia da foto.
 *
 * <p>Pura, entao e barata - e guarda a unica porta do site por onde um arquivo
 * escolhido pelo visitante entra no nosso armazenamento e volta como endereco
 * publico.</p>
 */

const PNG = new Uint8Array([0x89, 0x50, 0x4e, 0x47]);
const JPG = new Uint8Array([0xff, 0xd8, 0xff, 0xe0]);
const WEBP = new Uint8Array([0x52, 0x49, 0x46, 0x46]);

describe("conferir a foto", () => {
  it("aceita PNG, JPG e WEBP de verdade", () => {
    expect(conferirFoto("image/png", 1000, PNG)).toEqual({ ok: true, ext: "png" });
    expect(conferirFoto("image/jpeg", 1000, JPG)).toEqual({ ok: true, ext: "jpg" });
    expect(conferirFoto("image/webp", 1000, WEBP)).toEqual({ ok: true, ext: "webp" });
  });

  /**
   * O que justifica este arquivo. O `type` que o navegador manda e um rotulo que
   * qualquer um troca: renomear um .exe para .png faz o campo chegar dizendo imagem.
   * Quem decide e o primeiro byte.
   */
  it("recusa arquivo que mente sobre o que e", () => {
    // "MZ": o comeco de todo executavel do Windows, com rotulo de PNG.
    const executavel = new Uint8Array([0x4d, 0x5a, 0x90, 0x00]);

    expect(conferirFoto("image/png", 1000, executavel)).toEqual({
      ok: false,
      motivo: "conteudo",
    });
  });

  /** SVG e imagem, mas carrega script: nao entra num endereco que outros abrem. */
  it("recusa tipo fora da lista", () => {
    expect(conferirFoto("image/svg+xml", 1000, PNG).ok).toBe(false);
    expect(conferirFoto("application/pdf", 1000, PNG).ok).toBe(false);
    expect(conferirFoto("", 1000, PNG).ok).toBe(false);
  });

  it("recusa arquivo grande demais e arquivo vazio", () => {
    expect(conferirFoto("image/png", LIMITE_DA_FOTO + 1, PNG)).toEqual({
      ok: false,
      motivo: "tamanho",
    });

    expect(conferirFoto("image/png", 0, PNG)).toEqual({ ok: false, motivo: "vazio" });
  });

  /** O limite e o teto, nao o primeiro valor recusado. */
  it("aceita exatamente no limite", () => {
    expect(conferirFoto("image/png", LIMITE_DA_FOTO, PNG).ok).toBe(true);
  });
});
