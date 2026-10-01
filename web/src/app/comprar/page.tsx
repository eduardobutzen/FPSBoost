import Link from "next/link";

import { NavbarDoSite } from "@/components/navbar/site";
import { Certo } from "@/components/landing/icones";
import { Icone } from "@/components/painel/icones";
import { economiaDoAnual, PLANOS, type Plano } from "@/lib/conteudo/produto";

export const metadata = {
  title: "Escolha seu plano - PhantomBoost",
  description: "Mensal ou anual. O painel inteiro nos dois, sem versao capada.",
};

export default function Comprar() {
  return (
    <>
      <NavbarDoSite />

      <main className="relative flex-1 overflow-hidden">
        <div
          aria-hidden="true"
          className="brilho pointer-events-none absolute inset-x-0 top-0 h-96"
        />

        <div className="relative mx-auto w-full max-w-4xl px-5 py-16">
          <div className="mx-auto max-w-xl text-center">
            <h1 className="text-4xl font-semibold tracking-tight text-balance">
              Escolha como pagar
            </h1>
            <p className="mt-4 text-base leading-relaxed text-texto-suave">
              O painel e o mesmo nos dois: as 54 otimizacoes, a medicao antes e depois e
              os perfis dos tres jogos. Muda so de quanto em quanto tempo voce paga.
            </p>
          </div>

          <div className="mt-12 grid gap-5 sm:grid-cols-2">
            {PLANOS.map((plano) => (
              <Cartao key={plano.id} plano={plano} />
            ))}
          </div>

          <p className="mt-8 text-center text-sm text-texto-suave">
            Cancele quando quiser, pela sua conta. A assinatura vale ate o fim do
            periodo pago.
          </p>

          <div className="mt-10 flex justify-center">
            <Link
              href="/#perguntas"
              className="inline-flex items-center gap-2 text-sm text-texto-suave transition-colors hover:text-texto"
            >
              Ainda com duvida? As perguntas frequentes
              <Icone nome="seta" className="size-4" />
            </Link>
          </div>
        </div>
      </main>
    </>
  );
}

function Cartao({ plano }: { plano: Plano }) {
  const definido = plano.centavos !== null;
  const economia = plano.id === "anual" ? economiaDoAnual() : null;

  return (
    <div
      className={`relative flex flex-col rounded-xl border p-7 ${
        plano.destaque ? "border-acento/40 bg-superficie" : "border-borda-suave bg-superficie/60"
      }`}
    >
      {plano.destaque ? (
        <span className="absolute -top-2.5 left-7 rounded-md bg-acento px-2 py-0.5 text-[11px] font-medium text-acento-escuro">
          {economia ? `${economia}% mais barato` : "Melhor custo"}
        </span>
      ) : null}

      <h2 className="text-lg font-semibold">{plano.nome}</h2>
      <p className="mt-1 text-sm text-texto-suave">{plano.chamada}</p>

      <div className="mt-6 flex items-end gap-2">
        {definido ? (
          <>
            <span className="font-mono text-4xl font-semibold">
              R$ {(plano.centavos! / 100).toFixed(2).replace(".", ",")}
            </span>
            <span className="pb-1.5 text-sm text-texto-suave">{plano.periodo}</span>
          </>
        ) : (
          // Nao ha preco inventado aqui. O cartao mostra o plano inteiro e troca so o
          // numero - e o botao continua levando adiante, porque a conversa sobre
          // valor acontece do outro lado.
          <span className="text-2xl font-medium text-texto-suave/60">Preco em definicao</span>
        )}
      </div>

      <ul className="mt-7 flex flex-1 flex-col gap-3">
        {plano.inclui.map((item) => (
          <li key={item} className="flex gap-2.5 text-sm">
            <Certo className="mt-0.5 size-3.5 shrink-0 text-acento" />
            <span className="text-texto-suave">{item}</span>
          </li>
        ))}
      </ul>

      <Link
        href={`/comprar/${plano.id}`}
        className={`mt-7 inline-flex items-center justify-center gap-2 rounded-lg px-5 py-3 text-sm font-medium transition-colors ${
          plano.destaque
            ? "bg-acento text-acento-escuro hover:bg-acento/90"
            : "border border-borda hover:bg-superficie-2"
        }`}
      >
        Escolher {plano.nome.toLowerCase()}
        <Icone nome="seta" className="size-4" />
      </Link>

      {plano.observacao ? (
        <p className="mt-3 text-xs leading-relaxed text-texto-suave/70">{plano.observacao}</p>
      ) : null}
    </div>
  );
}
