"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";
import { useFormStatus } from "react-dom";

import {
  abrirLicenca,
  estender,
  reativarLicenca,
  resetarHardware,
  suspenderLicenca,
} from "@/app/admin/acoes";
import { Icone } from "@/components/painel/icones";
import { Rotulo } from "@/components/painel/pecas";

/**
 * As acoes rapidas de uma linha da lista de clientes.
 *
 * <p>A ficha do cliente continua sendo o lugar completo - computador por computador,
 * cobranca por cobranca. Isto aqui existe para os pedidos que chegam prontos no
 * chamado: "formatei o PC", "paguei o Pix", "me da uma semana". Nos tres, abrir a
 * ficha, agir e voltar e um ida e volta que a lista pode resolver sozinha, e quem
 * atende dez chamados seguidos sente a diferenca.</p>
 *
 * <p>O que <b>nao</b> esta aqui e de proposito: trocar e-mail, mexer em vagas e soltar
 * uma maquina especifica pedem o contexto da ficha. Menu de acao rapida que faz tudo
 * vira tela pequena, e tela pequena e onde se clica errado.</p>
 */

export interface AcoesDaLinha {
  usuarioId: string;
  quem: string;
  licencaId: string | null;
  status: "ativa" | "inadimplente" | "suspensa" | null;
  maquinas: number;
}

/** Os atalhos que cobrem quase todo pedido de prazo. O campo livre fica para o resto. */
const ATALHOS = [7, 15, 30];

export function AcoesRapidas({ linha }: { linha: AcoesDaLinha }) {
  const [onde, setOnde] = useState<Lugar | null>(null);
  const caixa = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!onde) return;

    function fora(e: MouseEvent) {
      if (!caixa.current?.contains(e.target as Node)) setOnde(null);
    }

    function esc(e: KeyboardEvent) {
      if (e.key === "Escape") setOnde(null);
    }

    /*
      Rolar fecha, e nao reposiciona.

      O menu e `fixed` - preso a janela - e o botao que o abriu rola com a tabela. Sem
      isto, os dois se separariam e "Suspender" ficaria flutuando sobre a linha de
      outro cliente. Recalcular a cada quadro resolveria tambem, mas um menu aberto
      durante a rolagem nao e algo que alguem quis: fechar e a leitura certa do gesto.
    */
    const fechar = () => setOnde(null);

    document.addEventListener("mousedown", fora);
    document.addEventListener("keydown", esc);
    window.addEventListener("scroll", fechar, true);
    window.addEventListener("resize", fechar);

    return () => {
      document.removeEventListener("mousedown", fora);
      document.removeEventListener("keydown", esc);
      window.removeEventListener("scroll", fechar, true);
      window.removeEventListener("resize", fechar);
    };
  }, [onde]);

  return (
    <div ref={caixa} className="relative inline-block text-left">
      <button
        type="button"
        onClick={(e) => setOnde(onde ? null : lugarPerto(e.currentTarget))}
        aria-expanded={onde !== null}
        aria-haspopup="menu"
        aria-label={`Acoes de ${linha.quem}`}
        className={`grid size-8 place-items-center rounded-lg text-texto-suave transition-colors hover:bg-superficie-2 hover:text-texto ${
          onde ? "bg-superficie-2 text-texto" : ""
        }`}
      >
        <Icone nome="pontos" className="size-4" />
      </button>

      {onde ? (
        <div
          role="menu"
          /*
            `fixed`, e nao `absolute`, por causa da tabela: ela rola na horizontal, e
            um menu absoluto dentro de um `overflow-x-auto` e cortado na borda de
            baixo - as linhas do fim da pagina perderiam metade das opcoes.
          */
          style={{
            position: "fixed",
            top: onde.topo,
            right: onde.direita,
            transform: onde.paraCima ? "translateY(-100%)" : undefined,
          }}
          className="z-50 w-70 overflow-hidden rounded-xl border border-borda bg-superficie shadow-xl shadow-black/50"
        >
          <p className="truncate border-b border-borda-suave px-3 py-2.5 text-xs text-texto-suave">
            {linha.quem}
          </p>

          <div className="flex flex-col p-1.5">
            <Link
              href={`/admin/clientes/${linha.usuarioId}`}
              role="menuitem"
              className="flex items-center gap-2.5 rounded-lg px-2.5 py-2 text-sm text-texto-suave transition-colors hover:bg-superficie-2 hover:text-texto"
            >
              <Icone nome="clientes" className="size-4 shrink-0" />
              Abrir a ficha
            </Link>
          </div>

          {linha.licencaId ? (
            <ComLicenca linha={linha} licencaId={linha.licencaId} />
          ) : (
            <SemLicenca usuarioId={linha.usuarioId} />
          )}
        </div>
      ) : null}
    </div>
  );
}

function ComLicenca({ linha, licencaId }: { linha: AcoesDaLinha; licencaId: string }) {
  /*
    O campo acompanha o atalho clicado em vez de enviar na hora.

    Clicar em "+7" e depois trocar para 10 e um gesto comum, e atalho que ja aplicou
    nao da essa chance - a correcao viraria um segundo lancamento no registro. Aqui o
    atalho e um chute inicial, e o envio e sempre explicito.
  */
  const [dias, setDias] = useState(7);

  return (
    <>
      <div className="border-t border-borda-suave p-3">
        <Rotulo>Somar dias de validade</Rotulo>

        <div className="mt-2 flex gap-1.5">
          {ATALHOS.map((n) => (
            <button
              key={n}
              type="button"
              onClick={() => setDias(n)}
              className={`flex-1 rounded-lg border px-2 py-1.5 text-xs font-medium transition-colors ${
                dias === n
                  ? "border-acento/40 bg-acento-tenue text-acento"
                  : "border-borda-suave text-texto-suave hover:bg-superficie-2 hover:text-texto"
              }`}
            >
              +{n}
            </button>
          ))}
        </div>

        <form action={estender} className="mt-2 flex gap-2">
          <input type="hidden" name="licenca" value={licencaId} />
          <input type="hidden" name="usuario" value={linha.usuarioId} />

          <input
            type="number"
            name="dias"
            value={dias}
            onChange={(e) => setDias(Number(e.target.value))}
            min={-3650}
            max={3650}
            aria-label="Dias a somar"
            className="w-20 rounded-lg border border-borda-suave bg-superficie-2 px-2.5 py-1.5 text-xs"
          />

          <BotaoLargo className="flex-1 border border-borda text-texto hover:bg-superficie-2">
            Somar
          </BotaoLargo>
        </form>

        <p className="mt-2 text-[11px] leading-relaxed text-texto-suave">
          Soma a partir de hoje quando a licenca ja venceu. Negativo encurta.
        </p>
      </div>

      <div className="flex flex-col border-t border-borda-suave p-1.5">
        {/*
          Resetar o HWID solta todas as maquinas da licenca de uma vez. Nao pergunta
          qual porque, com uma vaga por conta, "qual delas e a antiga" e uma pergunta
          sem resposta para quem esta atendendo.
        */}
        <form action={resetarHardware}>
          <input type="hidden" name="usuario" value={linha.usuarioId} />

          <ItemDeAcao icone="computadores" cor="hover:bg-superficie-2 hover:text-texto">
            Resetar HWID
            <span className="ml-auto text-xs text-texto-suave/70">
              {linha.maquinas === 0
                ? "nenhum PC"
                : `${linha.maquinas} ${linha.maquinas === 1 ? "PC" : "PCs"}`}
            </span>
          </ItemDeAcao>
        </form>

        {linha.status === "suspensa" ? (
          <form action={reativarLicenca}>
            <input type="hidden" name="licenca" value={licencaId} />
            <input type="hidden" name="usuario" value={linha.usuarioId} />

            <ItemDeAcao icone="certo" cor="hover:bg-bom/10 hover:text-bom">
              Reativar licenca
            </ItemDeAcao>
          </form>
        ) : (
          <form action={suspenderLicenca}>
            <input type="hidden" name="licenca" value={licencaId} />
            <input type="hidden" name="usuario" value={linha.usuarioId} />

            <ItemDeAcao icone="aviso" cor="hover:bg-critico/10 hover:text-critico">
              Suspender licenca
            </ItemDeAcao>
          </form>
        )}
      </div>
    </>
  );
}

/**
 * Conta sem licenca: o atalho e criar uma.
 *
 * <p>Enquanto o pagamento nao esta ligado, toda venda e manual - alguem paga no Pix e
 * alguem precisa transformar isso em acesso. Plano e prazo ficam aqui porque sao os
 * dois que mudam a cada venda; o limite de computadores vai em um, que e a regra, e
 * quem precisar de dois muda na ficha.</p>
 */
function SemLicenca({ usuarioId }: { usuarioId: string }) {
  return (
    <form action={abrirLicenca} className="border-t border-borda-suave p-3">
      <input type="hidden" name="usuario" value={usuarioId} />
      <input type="hidden" name="maquinas" value={1} />

      <Rotulo>Criar licenca</Rotulo>

      <div className="mt-2 flex gap-2">
        <select
          name="plano"
          defaultValue="mensal"
          aria-label="Plano"
          className="min-w-0 flex-1 rounded-lg border border-borda-suave bg-superficie-2 px-2.5 py-1.5 text-xs"
        >
          <option value="mensal">Mensal</option>
          <option value="anual">Anual</option>
        </select>

        <input
          type="number"
          name="dias"
          defaultValue={30}
          min={1}
          max={3650}
          aria-label="Dias de validade"
          className="w-20 rounded-lg border border-borda-suave bg-superficie-2 px-2.5 py-1.5 text-xs"
        />
      </div>

      <BotaoLargo className="mt-2 w-full bg-acento text-acento-escuro hover:bg-acento/90">
        Criar licenca
      </BotaoLargo>

      <p className="mt-2 text-[11px] leading-relaxed text-texto-suave">
        Nasce ativa, com 1 computador e numero sorteado na hora.
      </p>
    </form>
  );
}

/**
 * Os botoes que enviam, apagados enquanto a acao corre.
 *
 * <p>O menu fica aberto depois de enviar, de proposito: a linha e as proprias opcoes
 * voltam com o estado novo - "Suspender" vira "Reativar", a contagem de PCs cai para
 * zero - e esse e o unico retorno que estas acoes dao. Sem o apagado do botao no meio
 * do caminho, a espera pareceria um clique que nao pegou.</p>
 */
function ItemDeAcao({
  children,
  icone,
  cor,
}: {
  children: React.ReactNode;
  icone: "computadores" | "certo" | "aviso";
  cor: string;
}) {
  const { pending } = useFormStatus();

  return (
    <button
      type="submit"
      role="menuitem"
      disabled={pending}
      className={`flex w-full items-center gap-2.5 rounded-lg px-2.5 py-2 text-left text-sm text-texto-suave transition-colors disabled:opacity-50 ${cor}`}
    >
      <Icone nome={icone} className="size-4 shrink-0" />
      {pending ? "..." : children}
    </button>
  );
}

function BotaoLargo({
  children,
  className,
}: {
  children: React.ReactNode;
  className: string;
}) {
  const { pending } = useFormStatus();

  return (
    <button
      type="submit"
      disabled={pending}
      className={`inline-flex items-center justify-center rounded-lg px-3 py-1.5 text-xs font-medium transition-colors disabled:opacity-50 ${className}`}
    >
      {pending ? "..." : children}
    </button>
  );
}

interface Lugar {
  topo: number;
  direita: number;
  paraCima: boolean;
}

/**
 * Onde o menu cabe, medido no clique.
 *
 * <p>Abre para cima quando o botao esta na metade de baixo da janela. E uma
 * aproximacao - a altura do menu depende de a conta ter licenca ou nao - e e de
 * proposito: medir o menu de verdade exigiria renderiza-lo invisivel primeiro, e o
 * erro dessa conta, no pior caso, e um menu colado na borda em vez de folgado.</p>
 */
function lugarPerto(botao: HTMLElement): Lugar {
  const r = botao.getBoundingClientRect();
  const paraCima = r.bottom > window.innerHeight / 2;

  return {
    topo: paraCima ? r.top - 6 : r.bottom + 6,
    direita: Math.max(8, window.innerWidth - r.right),
    paraCima,
  };
}
