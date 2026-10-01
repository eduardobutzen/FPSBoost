"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";
import type { Assunto } from "@/lib/suporte/assuntos";
import { abrirTicket, mudarStatus } from "@/lib/suporte/tickets";

/** As acoes do cliente no suporte. Tudo preso ao dono da sessao, sem excecao. */

const ASSUNTOS_VALIDOS = ["hardware", "pagamento", "tecnico", "outro"] as const;

function assuntoValido(bruto: FormDataEntryValue | null): Assunto {
  const v = String(bruto ?? "");

  return (ASSUNTOS_VALIDOS as readonly string[]).includes(v) ? (v as Assunto) : "outro";
}

export type EstadoDoChamado = { erro?: string } | undefined;

export async function abrirChamado(
  _anterior: EstadoDoChamado,
  dados: FormData,
): Promise<EstadoDoChamado> {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/suporte");
  }

  const r = await abrirTicket(
    eu.usuarioId,
    assuntoValido(dados.get("assunto")),
    dados.get("titulo"),
    dados.get("corpo"),
  );

  if (!r.ok) {
    return {
      erro:
        r.motivo === "demais"
          ? "Voce ja tem cinco chamados em aberto. Resolva um antes de abrir outro."
          : "Preencha o assunto e conte o que aconteceu.",
    };
  }

  revalidatePath("/conta/suporte");
  redirect(`/conta/suporte/${r.id}`);
}

export async function fecharChamado(dados: FormData): Promise<void> {
  const eu = await usuarioLogado();

  if (!eu) {
    return;
  }

  const id = String(dados.get("ticket") ?? "");

  if (id) {
    // usuarioId preenchido: so fecha o que e dele.
    await mudarStatus(id, "resolvido", eu.usuarioId);
    revalidatePath(`/conta/suporte/${id}`);
    revalidatePath("/conta/suporte");
  }
}
