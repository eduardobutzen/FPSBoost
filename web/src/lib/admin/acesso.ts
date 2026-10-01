import { notFound } from "next/navigation";

import { usuarioLogado, type Logado } from "@/lib/auth/supabase";

/**
 * A porta do painel de administracao.
 *
 * <p>E a peca mais importante deste modulo inteiro: tudo o que vem depois mostra dados
 * de todos os clientes e mexe em licenca alheia. Se ela falhar, nada atras dela
 * importa.</p>
 */

/**
 * Responde 404 para quem nao e administrador - inclusive para cliente logado.
 *
 * <p>404 e nao 403 de proposito. "Proibido" confirma que existe um painel ali e
 * convida a insistir; "nao existe" nao conta nada. Nao e seguranca por obscuridade,
 * porque a checagem continua sendo a mesma - e so nao entregar de graca o mapa.</p>
 *
 * <p>Chamada de novo dentro de cada acao, e nao so no layout: layout nao protege
 * acao de servidor. Uma funcao <code>"use server"</code> e um endereco que qualquer
 * um pode chamar diretamente, sem nunca passar pela tela que a contem.</p>
 */
export async function exigirAdmin(): Promise<Logado> {
  const eu = await usuarioLogado();

  if (!eu || eu.papel !== "admin") {
    notFound();
  }

  return eu;
}

/** Para quando a resposta precisa ser um valor, nao uma interrupcao. */
export async function souAdmin(): Promise<boolean> {
  const eu = await usuarioLogado();

  return eu?.papel === "admin";
}
