import Link from "next/link";
import { notFound } from "next/navigation";

import { Certo } from "@/components/landing/icones";
import { NavbarDoSite } from "@/components/navbar/site";
import { Icone } from "@/components/painel/icones";
import { Aviso, Botao, Painel, Rotulo, Selo } from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { licencaAtual } from "@/lib/conta/dados";
import { PLANOS } from "@/lib/conteudo/produto";

import { pedirAssinatura } from "./acoes";

export async function generateMetadata({ params }: PageProps<"/comprar/[plano]">) {
  const { plano } = await params;

  return { title: `Finalizar - plano ${plano} - PhantomBoost` };
}

export default async function Finalizar({ params }: PageProps<"/comprar/[plano]">) {
  const { plano } = await params;
  const escolhido = PLANOS.find((p) => p.id === plano);

  if (!escolhido) {
    notFound();
  }

  const eu = await usuarioLogado();
  const licenca = eu ? await licencaAtual(eu.usuarioId) : null;

  return (
    <>
      <NavbarDoSite />

      <main className="relative flex-1 overflow-hidden">
        <div
          aria-hidden="true"
          className="brilho pointer-events-none absolute inset-x-0 top-0 h-80"
        />

        <div className="relative mx-auto w-full max-w-3xl px-5 py-12">
          <Link
            href="/comprar"
            className="inline-flex items-center gap-1.5 text-xs text-texto-suave transition-colors hover:text-texto"
          >
            <Icone nome="seta" className="size-3.5 rotate-180" />
            Trocar de plano
          </Link>

          <h1 className="mt-5 text-3xl font-semibold tracking-tight">Finalizar assinatura</h1>

          <div className="mt-8 flex flex-col gap-5">
            <Resumo plano={escolhido} />

            {licenca && licenca.status !== "suspensa" ? (
              <JaTem numero={licenca.numero} />
            ) : eu ? (
              <>
                <Conta email={eu.email} nome={eu.nome} />
                <Pagamento plano={escolhido.id} />
              </>
            ) : (
              <PrecisaEntrar plano={escolhido.id} />
            )}
          </div>
        </div>
      </main>
    </>
  );
}

function Resumo({ plano }: { plano: (typeof PLANOS)[number] }) {
  const definido = plano.centavos !== null;

  return (
    <Painel destaque className="p-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <Rotulo>Plano escolhido</Rotulo>
          <p className="mt-1.5 text-2xl font-semibold tracking-tight">{plano.nome}</p>
          <p className="mt-1 text-sm text-texto-suave">{plano.chamada}</p>
        </div>

        <div className="text-right">
          {definido ? (
            <>
              <p className="font-mono text-2xl font-semibold">
                R$ {(plano.centavos! / 100).toFixed(2).replace(".", ",")}
              </p>
              <p className="text-xs text-texto-suave">{plano.periodo}</p>
            </>
          ) : (
            <Selo tom="atencao">preco em definicao</Selo>
          )}
        </div>
      </div>

      <ul className="mt-6 flex flex-col gap-2 border-t border-borda-suave pt-5">
        {plano.inclui.map((item) => (
          <li key={item} className="flex gap-2.5 text-sm">
            <Certo className="mt-0.5 size-3.5 shrink-0 text-acento" />
            <span className="text-texto-suave">{item}</span>
          </li>
        ))}
      </ul>
    </Painel>
  );
}

function PrecisaEntrar({ plano }: { plano: string }) {
  const destino = encodeURIComponent(`/comprar/${plano}`);

  return (
    <Painel className="p-6">
      <h2 className="font-medium">Entre para continuar</h2>
      <p className="mt-1.5 text-sm leading-relaxed text-texto-suave">
        A licenca fica presa a uma conta, nao a uma chave digitada. Entrar agora e o
        que faz o painel reconhecer o seu computador depois.
      </p>

      <div className="mt-5 flex flex-wrap gap-3">
        <Link
          href={`/entrar?novo=1&destino=${destino}`}
          className="inline-flex items-center justify-center gap-2 rounded-lg bg-acento px-5 py-2.5 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
        >
          Criar conta
        </Link>

        <Link
          href={`/entrar?destino=${destino}`}
          className="inline-flex items-center justify-center gap-2 rounded-lg border border-borda px-5 py-2.5 text-sm font-medium transition-colors hover:bg-superficie-2"
        >
          Ja tenho conta
        </Link>
      </div>
    </Painel>
  );
}

function Conta({ email, nome }: { email: string; nome: string | null }) {
  return (
    <Painel className="flex flex-wrap items-center justify-between gap-4 p-6">
      <div className="min-w-0">
        <Rotulo>A assinatura vai para esta conta</Rotulo>
        <p className="mt-1.5 truncate font-medium">{nome ?? email}</p>
        {nome ? <p className="truncate text-sm text-texto-suave">{email}</p> : null}
      </div>

      <Link
        href="/conta/perfil"
        className="text-xs text-acento transition-colors hover:text-acento/80"
      >
        Nao e voce?
      </Link>
    </Painel>
  );
}

function JaTem({ numero }: { numero: string }) {
  return (
    <Painel className="p-6">
      <Aviso tom="acento">
        Esta conta ja tem uma assinatura ativa — a licenca{" "}
        <code className="font-mono">{numero}</code>. Nao ha nada para comprar de novo.
      </Aviso>

      <div className="mt-5 flex flex-wrap gap-3">
        <Link
          href="/conta"
          className="inline-flex items-center justify-center gap-2 rounded-lg bg-acento px-5 py-2.5 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
        >
          Ir para a minha conta
        </Link>

        <Link
          href="/conta/suporte"
          className="inline-flex items-center justify-center gap-2 rounded-lg border border-borda px-5 py-2.5 text-sm font-medium transition-colors hover:bg-superficie-2"
        >
          Quero trocar de plano
        </Link>
      </div>
    </Painel>
  );
}

/**
 * O passo do pagamento.
 *
 * <p>Os dois provedores aparecem porque sao os que vao existir, e esconde-los faria a
 * pessoa perguntar se da para pagar no Pix. O que o botao faz hoje e abrir a conversa
 * em que o Pix e combinado - e o texto diz isso em vez de fingir um checkout.</p>
 */
function Pagamento({ plano }: { plano: string }) {
  return (
    <Painel className="p-6">
      <h2 className="font-medium">Como voce quer pagar</h2>

      <form action={pedirAssinatura} className="mt-5 flex flex-col gap-4">
        <input type="hidden" name="plano" value={plano} />

        <div className="grid gap-3 sm:grid-cols-2">
          <Forma
            valor="mercadopago"
            titulo="Pix ou cartao"
            texto="Pelo Mercado Pago, em reais."
            padrao
          />
          <Forma valor="paypal" titulo="PayPal" texto="Para quem paga de fora do Brasil." />
        </div>

        <Aviso>
          O pagamento automatico ainda nao esta ligado. Ao continuar, abrimos um
          chamado com o plano escolhido e combinamos o Pix por ali — costuma ser no
          mesmo dia, e a licenca entra na sua conta assim que cair.
        </Aviso>

        <div className="flex items-center gap-3">
          <Botao type="submit">
            Continuar
            <Icone nome="seta" className="size-4" />
          </Botao>

          <span className="text-xs text-texto-suave">Nenhuma cobranca acontece agora.</span>
        </div>
      </form>
    </Painel>
  );
}

function Forma({
  valor,
  titulo,
  texto,
  padrao = false,
}: {
  valor: string;
  titulo: string;
  texto: string;
  padrao?: boolean;
}) {
  return (
    <label className="flex cursor-pointer gap-3 rounded-lg border border-borda-suave bg-superficie-2 p-4 transition-colors has-checked:border-acento/50 has-checked:bg-acento-tenue">
      <input
        type="radio"
        name="forma"
        value={valor}
        defaultChecked={padrao}
        className="mt-0.5 size-4 shrink-0 accent-[var(--acento)]"
      />

      <span>
        <span className="block text-sm font-medium">{titulo}</span>
        <span className="block text-xs text-texto-suave">{texto}</span>
      </span>
    </label>
  );
}
