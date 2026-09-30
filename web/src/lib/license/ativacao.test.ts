import { describe, expect, it } from "vitest";

import {
  type LicencaConhecida,
  type MaquinaAtivada,
  podeAtivar,
  validadeDoToken,
} from "./ativacao";

const AGORA = new Date("2026-06-01T12:00:00Z");

function licenca(mudancas: Partial<LicencaConhecida> = {}): LicencaConhecida {
  return {
    id: "lic_1",
    plano: "mensal",
    status: "ativa",
    maxMaquinas: 2,
    validaAte: new Date("2026-07-01T12:00:00Z"),
    ...mudancas,
  };
}

const maquina = (fp: string, soltaEm: Date | null = null): MaquinaAtivada => ({
  impressaoDigital: fp,
  soltaEm,
});

describe("podeAtivar", () => {
  it("libera a primeira maquina", () => {
    expect(podeAtivar(licenca(), [], "pc-1", AGORA)).toEqual({
      permite: true,
      motivo: "nova-maquina",
    });
  });

  it("libera a segunda maquina dentro do limite", () => {
    const r = podeAtivar(licenca(), [maquina("pc-1")], "pc-2", AGORA);

    expect(r.permite).toBe(true);
  });

  it("recusa a terceira quando o limite e dois", () => {
    const r = podeAtivar(licenca(), [maquina("pc-1"), maquina("pc-2")], "pc-3", AGORA);

    expect(r.permite).toBe(false);
    expect(r.permite === false && r.motivo).toBe("sem-vagas");
    // A mensagem tem que dizer o que fazer, senao vira chamado de suporte.
    expect(r.permite === false && r.mensagem).toContain("Solte uma delas");
  });

  /**
   * O caso que mais geraria chamado: o cliente formatou, restaurou, ou so reinstalou o
   * app. Se isso gastasse vaga, em dois meses ele estaria travado sem ter trocado de PC.
   */
  it("reativar a mesma maquina nao gasta vaga nova", () => {
    const cheia = [maquina("pc-1"), maquina("pc-2")];
    const r = podeAtivar(licenca(), cheia, "pc-1", AGORA);

    expect(r).toEqual({ permite: true, motivo: "maquina-ja-conhecida" });
  });

  it("vaga solta volta a ficar disponivel", () => {
    const uma = [maquina("pc-1"), maquina("pc-2", new Date("2026-05-20T00:00:00Z"))];
    const r = podeAtivar(licenca(), uma, "pc-3", AGORA);

    expect(r).toEqual({ permite: true, motivo: "nova-maquina" });
  });

  it("maquina solta nao conta como conhecida", () => {
    const solta = [maquina("pc-1"), maquina("pc-2"), maquina("pc-3", new Date("2026-05-01T00:00:00Z"))];
    const r = podeAtivar(licenca(), solta, "pc-3", AGORA);

    // As duas vagas seguem ocupadas por pc-1 e pc-2; pc-3 precisa de vaga livre.
    expect(r.permite).toBe(false);
    expect(r.permite === false && r.motivo).toBe("sem-vagas");
  });

  it("recusa licenca suspensa", () => {
    const r = podeAtivar(licenca({ status: "suspensa" }), [], "pc-1", AGORA);

    expect(r.permite).toBe(false);
    expect(r.permite === false && r.motivo).toBe("licenca-suspensa");
  });

  it("recusa licenca vencida", () => {
    const vencida = licenca({ validaAte: new Date("2026-05-01T00:00:00Z") });
    const r = podeAtivar(vencida, [], "pc-1", AGORA);

    expect(r.permite).toBe(false);
    expect(r.permite === false && r.motivo).toBe("licenca-vencida");
  });

  /**
   * Inadimplente continua abrindo: e a janela em que a cobranca esta sendo tentada de
   * novo. Cortar antes disso puniria quem so teve o cartao recusado uma vez.
   */
  it("inadimplente ainda ativa, porque a cobranca ainda esta sendo tentada", () => {
    const r = podeAtivar(licenca({ status: "inadimplente" }), [], "pc-1", AGORA);

    expect(r.permite).toBe(true);
  });

  it("suspensa perde para qualquer outra condicao", () => {
    // Suspensa, vencida e sem vagas ao mesmo tempo: o motivo mais honesto e o
    // cancelamento, nao o limite de maquinas.
    const pior = licenca({
      status: "suspensa",
      validaAte: new Date("2026-01-01T00:00:00Z"),
      maxMaquinas: 1,
    });

    const r = podeAtivar(pior, [maquina("pc-9")], "pc-1", AGORA);

    expect(r.permite === false && r.motivo).toBe("licenca-suspensa");
  });
});

describe("validadeDoToken", () => {
  it("usa a janela offline quando ela cabe no periodo pago", () => {
    const ate = validadeDoToken(licenca(), 7, AGORA);

    expect(ate).toEqual(new Date("2026-06-08T12:00:00Z"));
  });

  /**
   * Sem este corte, um token de sete dias emitido na vespera do vencimento daria seis
   * dias de uso nao pago - todo mes, para todo assinante que abrisse o app na hora certa.
   */
  it("nunca passa do fim do periodo pago", () => {
    const vesperaDoVencimento = new Date("2026-06-30T12:00:00Z");
    const ate = validadeDoToken(licenca(), 7, vesperaDoVencimento);

    expect(ate).toEqual(new Date("2026-07-01T12:00:00Z"));
  });

  it("no plano anual a janela offline e que manda", () => {
    const anual = licenca({ plano: "anual", validaAte: new Date("2027-06-01T12:00:00Z") });

    expect(validadeDoToken(anual, 7, AGORA)).toEqual(new Date("2026-06-08T12:00:00Z"));
  });
});
