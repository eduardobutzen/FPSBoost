import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";

import { Formulario } from "./formulario";

/**
 * Entrar na conta.
 *
 * O `destino` existe para o fluxo do app desktop: quem chega aqui vindo da tela de
 * autorizacao precisa voltar para la depois de entrar, e nao cair na area do cliente.
 */
export default async function Entrar({
  searchParams,
}: {
  searchParams: Promise<{ destino?: string }>;
}) {
  const { destino } = await searchParams;

  if (await usuarioLogado()) {
    redirect(destino && destino.startsWith("/") ? destino : "/conta");
  }

  return <Formulario destino={destino ?? "/conta"} />;
}
