import { beforeEach, describe, expect, it, vi } from "vitest";

/**
 * A porta do painel de administracao.
 *
 * <p>E a unica funcao deste projeto cuja falha entrega os dados de todos os clientes e
 * o poder de suspender licenca alheia. Testar com banco de verdade aqui nao ajudaria:
 * o que precisa ser provado nao e uma consulta, e a decisao - quem passa e quem nao
 * passa - e ela depende so de quem esta logado.</p>
 */

const logado = vi.fn();

vi.mock("@/lib/auth/supabase", () => ({
  usuarioLogado: () => logado(),
}));

/** notFound() interrompe a renderizacao jogando. Aqui joga um marcador reconhecivel. */
vi.mock("next/navigation", () => ({
  notFound: () => {
    throw new Error("NOT_FOUND");
  },
}));

const { exigirAdmin, souAdmin } = await import("./acesso");

const ADMIN = { usuarioId: "a1", email: "dono@exemplo.com", nome: null, papel: "admin" as const };
const CLIENTE = { usuarioId: "c1", email: "zé@exemplo.com", nome: null, papel: "cliente" as const };

beforeEach(() => {
  logado.mockReset();
});

describe("exigir administrador", () => {
  it("deixa o administrador passar", async () => {
    logado.mockResolvedValue(ADMIN);

    expect((await exigirAdmin()).usuarioId).toBe("a1");
  });

  /**
   * O caso que importa: nao e so o visitante anonimo que nao pode entrar. Cliente
   * logado e um usuario valido, com sessao valida - e e exatamente quem apareceria
   * se a checagem conferisse sessao em vez de papel.
   */
  it("cliente logado NAO passa", async () => {
    logado.mockResolvedValue(CLIENTE);

    await expect(exigirAdmin()).rejects.toThrow("NOT_FOUND");
  });

  it("visitante sem sessao nao passa", async () => {
    logado.mockResolvedValue(null);

    await expect(exigirAdmin()).rejects.toThrow("NOT_FOUND");
  });

  /** 404 e nao 403: "proibido" confirmaria que existe um painel ali. */
  it("responde o mesmo para cliente e para anonimo", async () => {
    logado.mockResolvedValue(CLIENTE);
    const deCliente = await exigirAdmin().catch((e: Error) => e.message);

    logado.mockResolvedValue(null);
    const deAnonimo = await exigirAdmin().catch((e: Error) => e.message);

    expect(deCliente).toBe(deAnonimo);
  });
});

describe("souAdmin", () => {
  it("responde com valor em vez de interromper", async () => {
    logado.mockResolvedValue(ADMIN);
    expect(await souAdmin()).toBe(true);

    logado.mockResolvedValue(CLIENTE);
    expect(await souAdmin()).toBe(false);

    logado.mockResolvedValue(null);
    expect(await souAdmin()).toBe(false);
  });
});
