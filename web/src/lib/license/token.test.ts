import { describe, expect, it } from "vitest";
import { readFileSync } from "node:fs";
import { join } from "node:path";

import { assinarToken, conferirToken, DIAS_OFFLINE, gerarParDeChaves } from "./token";

/**
 * O contrato do token existe em duas linguagens: assinado aqui, conferido no app
 * desktop em C#. Duas implementacoes do mesmo formato sempre acabam divergindo, e a
 * divergencia aparece como "a licenca nao funciona" sem nenhum erro no log.
 *
 * Por isso os dois lados conferem o MESMO arquivo de vetores em
 * `fixtures/vetores.json`. Se alguem mexer no formato so de um lado, um dos dois
 * conjuntos de testes quebra na hora.
 */
const vetores = JSON.parse(
  readFileSync(join(__dirname, "fixtures", "vetores.json"), "utf8"),
) as {
  publica: string;
  agora: number;
  valido: string;
  adulterado: string;
  expirado: string;
};

describe("token de licenca", () => {
  it("assina e confere o proprio token", async () => {
    const { privada, publica } = await gerarParDeChaves();

    const token = await assinarToken(
      { sub: "lic_teste", plan: "anual", fp: "maquina-1" },
      privada,
    );

    const r = await conferirToken(token, publica, { fingerprint: "maquina-1" });

    expect(r.valido).toBe(true);
    expect(r.valido && r.claims.plan).toBe("anual");
  });

  it("vale por sete dias, que e a janela offline combinada", async () => {
    const { privada, publica } = await gerarParDeChaves();
    const agora = new Date("2026-01-01T00:00:00Z");

    const token = await assinarToken({ sub: "l", plan: "mensal", fp: "m" }, privada, agora);
    const r = await conferirToken(token, publica, { agora });

    expect(r.valido).toBe(true);
    expect(r.valido && r.claims.exp - r.claims.iat).toBe(DIAS_OFFLINE * 86400);
  });

  it("recusa token de outro par de chaves", async () => {
    const meu = await gerarParDeChaves();
    const outro = await gerarParDeChaves();

    const token = await assinarToken({ sub: "l", plan: "mensal", fp: "m" }, meu.privada);
    const r = await conferirToken(token, outro.publica);

    expect(r).toEqual({ valido: false, motivo: "assinatura" });
  });

  it("recusa token vencido", async () => {
    const { privada, publica } = await gerarParDeChaves();
    const emitido = new Date("2026-01-01T00:00:00Z");
    const depois = new Date("2026-01-09T00:00:00Z");

    const token = await assinarToken({ sub: "l", plan: "mensal", fp: "m" }, privada, emitido);

    expect(await conferirToken(token, publica, { agora: depois })).toEqual({
      valido: false,
      motivo: "expirado",
    });
  });

  it("recusa token emitido para outra maquina", async () => {
    const { privada, publica } = await gerarParDeChaves();

    const token = await assinarToken({ sub: "l", plan: "anual", fp: "maquina-1" }, privada);
    const r = await conferirToken(token, publica, { fingerprint: "maquina-2" });

    expect(r).toEqual({ valido: false, motivo: "outra-maquina" });
  });

  it("recusa texto que nem e token", async () => {
    const { publica } = await gerarParDeChaves();

    expect(await conferirToken("nao-e-token", publica)).toEqual({
      valido: false,
      motivo: "formato",
    });
  });

  // ---------- vetores compartilhados com o lado C# ----------

  it("confere o vetor valido que o C# tambem confere", async () => {
    const agora = new Date(vetores.agora * 1000);
    const r = await conferirToken(vetores.valido, vetores.publica, { agora });

    expect(r.valido).toBe(true);
    expect(r.valido && r.claims.sub).toBe("lic_vetor");
    expect(r.valido && r.claims.fp).toBe("maquina-de-teste");
  });

  it("recusa o vetor adulterado que o C# tambem recusa", async () => {
    const agora = new Date(vetores.agora * 1000);

    expect(await conferirToken(vetores.adulterado, vetores.publica, { agora })).toEqual({
      valido: false,
      motivo: "assinatura",
    });
  });

  it("recusa o vetor vencido que o C# tambem recusa", async () => {
    const agora = new Date(vetores.agora * 1000);

    expect(await conferirToken(vetores.expirado, vetores.publica, { agora })).toEqual({
      valido: false,
      motivo: "expirado",
    });
  });
});
