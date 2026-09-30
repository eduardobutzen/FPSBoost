"use server";

import { revalidatePath } from "next/cache";

import { usuarioLogado } from "@/lib/auth/supabase";
import { soltarMaquinaDaConta } from "@/lib/conta/dados";

/** Solta uma maquina pela area do cliente. */
export async function soltarMaquina(dados: FormData): Promise<void> {
  const eu = await usuarioLogado();

  if (!eu) {
    return;
  }

  const id = String(dados.get("ativacao") ?? "");

  if (id.length === 0) {
    return;
  }

  // A checagem de dono mora na camada de dados, nao aqui: assim ela vale para
  // qualquer caminho que chame a operacao, e nao so para este formulario.
  await soltarMaquinaDaConta(eu.usuarioId, id);

  revalidatePath("/conta");
}
