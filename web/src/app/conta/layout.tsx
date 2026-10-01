import Link from "next/link";
import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import { SeloVivo } from "@/components/painel/pecas";
import { Navbar } from "@/components/navbar";
import { Trilha } from "@/components/painel/trilha";
import { usuarioLogado } from "@/lib/auth/supabase";
import { diasAte, licencaAtual } from "@/lib/conta/dados";

/**
 * O quadro do painel: barra em cima, trilha a esquerda, pagina no meio.
 *
 * A checagem de sessao mora aqui e nao em cada pagina. Tela nova dentro de /conta
 * nasce protegida, e nao ha o risco de alguem criar uma e esquecer o redirecionamento
 * - que e o jeito mais comum de vazar a area logada inteira.
 */

export default async function LayoutDoPainel({ children }: LayoutProps<"/conta">) {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta");
  }

  const licenca = await licencaAtual(eu.usuarioId);

  return (
    <div className="flex min-h-full flex-col">
      <Navbar area="conta" />

      {/*
        O estado da licenca saiu da barra: a barra agora e a mesma do site inteiro.
        Aqui ele continua visivel, logo acima do conteudo, porque e a pergunta que
        traz o cliente ao painel.
      */}
      <div className="mx-auto flex w-full max-w-6xl justify-end px-4 pt-4 lg:px-6">
        <EstadoDaLicenca licenca={licenca} />
      </div>

      <div className="mx-auto flex w-full max-w-6xl flex-1 gap-6 px-4 py-6 lg:px-6">
        {/*
          A trilha some no celular em vez de virar gaveta: as seis telas ja estao na
          barra de baixo, e duas navegacoes para os mesmos seis lugares confundem mais
          do que ajudam.
        */}
        <aside className="hidden w-56 shrink-0 lg:block">
          <div className="sticky top-[76px] flex flex-col gap-3">
            <Trilha />

            <Link
              href="/conta/download"
              className="flex items-center justify-center gap-2 rounded-xl bg-acento px-4 py-3 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
            >
              <Icone nome="download" className="size-4" />
              Baixar o PhantomBoost
            </Link>
          </div>
        </aside>

        <main className="min-w-0 flex-1 pb-20 lg:pb-0">{children}</main>
      </div>

      <TrilhaDeBaixo />
    </div>
  );
}

/**
 * O selo de estado no topo.
 *
 * Fica em todas as telas porque e a pergunta que traz o cliente ao painel: "minha
 * licenca esta valendo?". Quando falta pouco para vencer, o selo muda de cor antes de
 * vencer - avisar depois nao serve para nada.
 */
function EstadoDaLicenca({ licenca }: { licenca: Awaited<ReturnType<typeof licencaAtual>> }) {
  if (!licenca) {
    return (
      <Link
        href="/#planos"
        className="inline-flex items-center gap-1.5 rounded-lg border border-acento/30 bg-acento-tenue px-3 py-1.5 text-xs font-medium text-acento transition-colors hover:bg-acento-tenue/70"
      >
        Ver os planos
        <Icone nome="seta" className="size-3.5" />
      </Link>
    );
  }

  if (licenca.status === "suspensa") {
    return <SeloVivo tom="critico">Assinatura encerrada</SeloVivo>;
  }

  if (licenca.status === "inadimplente") {
    return <SeloVivo tom="atencao">Pagamento pendente</SeloVivo>;
  }

  const dias = diasAte(licenca.validaAte);

  if (dias <= 7) {
    return (
      <SeloVivo tom="atencao">
        {dias <= 0 ? "Vence hoje" : `Vence em ${dias} ${dias === 1 ? "dia" : "dias"}`}
      </SeloVivo>
    );
  }

  return <SeloVivo tom="bom">Licenca ativa</SeloVivo>;
}

/**
 * A mesma navegacao no rodape do celular.
 *
 * Fixa embaixo porque e onde o polegar alcanca, e por isso o conteudo ganha um
 * espacamento extra la em cima - sem ele a barra cobriria o ultimo cartao de cada
 * pagina, que costuma ser justamente o botao.
 */
function TrilhaDeBaixo() {
  return (
    <nav className="fixed inset-x-0 bottom-0 z-40 border-t border-borda-suave bg-fundo/95 backdrop-blur-md lg:hidden">
      <div className="mx-auto grid max-w-lg grid-cols-4">
        {[
          { href: "/conta", texto: "Inicio", icone: "visao" },
          { href: "/conta/suporte", texto: "Suporte", icone: "registro" },
          { href: "/conta/download", texto: "Baixar", icone: "download" },
          { href: "/conta/assinatura", texto: "Plano", icone: "assinatura" },
        ].map((item) => (
          <Link
            key={item.href}
            href={item.href}
            className="flex flex-col items-center gap-1 py-2.5 text-[11px] text-texto-suave transition-colors hover:text-texto"
          >
            <Icone nome={item.icone as "visao"} className="size-[18px]" />
            {item.texto}
          </Link>
        ))}
      </div>
    </nav>
  );
}
