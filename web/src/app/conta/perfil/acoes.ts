"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";
import { removerFoto, trocarFoto, trocarNome } from "@/lib/conta/perfil";

export type EstadoDoPerfil = { erro?: string; feito?: string } | undefined;

const RECADO = {
  tipo: "Use PNG, JPG ou WEBP.",
  tamanho: "A imagem precisa ter menos de 2 MB.",
  conteudo: "Esse arquivo nao e uma imagem de verdade.",
  vazio: "Escolha um arquivo.",
} as const;

export async function salvarPerfil(
  _anterior: EstadoDoPerfil,
  dados: FormData,
): Promise<EstadoDoPerfil> {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/perfil");
  }

  const foto = dados.get("foto");
  const nome = dados.get("nome");

  if (foto instanceof File && foto.size > 0) {
    const r = await trocarFoto(eu.usuarioId, foto);

    if (!r.ok) {
      return { erro: RECADO[r.motivo] };
    }
  }

  if (typeof nome === "string" && nome.trim() !== (eu.nome ?? "")) {
    if (!(await trocarNome(eu.usuarioId, nome))) {
      return { erro: "O nome nao pode ficar em branco." };
    }
  }

  // A foto e o nome aparecem na barra de todas as telas logadas.
  revalidatePath("/conta", "layout");
  revalidatePath("/admin", "layout");

  return { feito: "Perfil salvo." };
}

export async function tirarFoto(): Promise<void> {
  const eu = await usuarioLogado();

  if (!eu) {
    return;
  }

  await removerFoto(eu.usuarioId);
  revalidatePath("/conta", "layout");
  revalidatePath("/admin", "layout");
}
