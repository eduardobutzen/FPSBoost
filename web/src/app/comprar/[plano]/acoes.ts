"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";

import { usuarioLogado } from "@/lib/auth/supabase";
import { PLANOS } from "@/lib/conteudo/produto";
import { abrirTicket } from "@/lib/suporte/tickets";

/**
 * Finalizar a compra, hoje.
 *
 * <p>O pagamento automatico ainda nao existe - nao ha credencial de Mercado Pago nem
 * de PayPal configurada. Entao o botao faz a coisa que <b>funciona</b>: abre um
 * chamado dizendo qual plano a pessoa quer, com a conta dela ja identificada.</p>
 *
 * <p>Isso fecha o circuito com o que ja esta pronto: o chamado cai na fila, o Pix e
 * combinado na conversa, e a licenca e criada pelo painel de administracao. Quando o
 * Mercado Pago entrar, so este passo troca - a escolha do plano e a tela de
 * finalizar continuam as mesmas.</p>
 */
export async function pedirAssinatura(dados: FormData): Promise<void> {
  const eu = await usuarioLogado();
  const plano = String(dados.get("plano") ?? "");
  const escolhido = PLANOS.find((p) => p.id === plano);

  if (!escolhido) {
    redirect("/comprar");
  }

  if (!eu) {
    redirect(`/entrar?destino=${encodeURIComponent(`/comprar/${plano}`)}`);
  }

  const forma = dados.get("forma") === "paypal" ? "PayPal" : "Pix ou cartao";

  const r = await abrirTicket(
    eu.usuarioId,
    "pagamento",
    `Quero assinar o plano ${escolhido.nome.toLowerCase()}`,
    `Escolhi o plano ${escolhido.nome.toLowerCase()} e quero pagar por ${forma}.\n\n` +
      "Me manda os dados para pagar, por favor.",
  );

  if (!r.ok) {
    // Chamado em excesso: ja existe conversa aberta, e e la que isso se resolve.
    redirect("/conta/suporte");
  }

  revalidatePath("/conta/suporte");
  redirect(`/conta/suporte/${r.id}`);
}
