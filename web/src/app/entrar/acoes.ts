"use server";

import { redirect } from "next/navigation";

import { clienteDoServidor } from "@/lib/auth/supabase";

/**
 * Entrar e criar conta.
 *
 * As duas ficam juntas porque sao o mesmo formulario com um botao diferente, e separar
 * em duas telas dobraria o caminho de quem acabou de comprar.
 */

export type EstadoDoFormulario = { erro?: string } | undefined;

/**
 * Depois de entrar, volta para onde a pessoa estava indo.
 * <p>
 * So aceita caminho interno. Sem essa checagem, um link com
 * <code>?destino=https://site-falso</code> usaria o seu dominio para mandar um cliente
 * logado a outro lugar - e a barra de enderecos diria que veio de voce.
 */
function destinoSeguro(bruto: FormDataEntryValue | null): string {
  const valor = typeof bruto === "string" ? bruto : "";

  return valor.startsWith("/") && !valor.startsWith("//") ? valor : "/conta";
}

export async function entrar(
  _anterior: EstadoDoFormulario,
  dados: FormData,
): Promise<EstadoDoFormulario> {
  const supabase = await clienteDoServidor();

  const { error } = await supabase.auth.signInWithPassword({
    email: String(dados.get("email") ?? ""),
    password: String(dados.get("senha") ?? ""),
  });

  if (error) {
    // Sempre a mesma mensagem, independentemente de o e-mail existir ou nao. Dizer
    // "este e-mail nao esta cadastrado" entrega quem e cliente para quem esta
    // sondando a lista.
    return { erro: "E-mail ou senha incorretos." };
  }

  redirect(destinoSeguro(dados.get("destino")));
}

export async function criarConta(
  _anterior: EstadoDoFormulario,
  dados: FormData,
): Promise<EstadoDoFormulario> {
  const senha = String(dados.get("senha") ?? "");

  if (senha.length < 8) {
    return { erro: "A senha precisa de pelo menos 8 caracteres." };
  }

  const supabase = await clienteDoServidor();

  const { error } = await supabase.auth.signUp({
    email: String(dados.get("email") ?? ""),
    password: senha,
  });

  if (error) {
    return { erro: "Nao foi possivel criar a conta. Tente outro e-mail." };
  }

  redirect(destinoSeguro(dados.get("destino")));
}

export async function sair(): Promise<void> {
  const supabase = await clienteDoServidor();
  await supabase.auth.signOut();

  redirect("/entrar");
}
