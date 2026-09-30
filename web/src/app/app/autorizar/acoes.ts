"use server";

import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";
import { registrarAutorizacao } from "@/lib/license/servico";

import { enderecoDeRetorno } from "./retorno";

/**
 * O cliente clicou em autorizar.
 *
 * Gera o codigo de uso unico e devolve o navegador para o app, que esta escutando numa
 * porta local.
 */

export async function autorizarMaquina(dados: FormData): Promise<void> {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar");
  }

  const porta = Number(dados.get("porta"));
  const desafio = String(dados.get("desafio") ?? "");
  const maquina = String(dados.get("maquina") ?? "");
  const estado = String(dados.get("estado") ?? "");
  const apelido = String(dados.get("apelido") ?? "") || null;

  const codigo = await registrarAutorizacao(eu.usuarioId, desafio, maquina, apelido);

  // O redirect do Next funciona lancando; por isso fica fora de try.
  redirect(enderecoDeRetorno(porta, codigo, estado));
}
