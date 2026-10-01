import Link from "next/link";
import type { ComponentProps, ReactNode } from "react";

import { Icone, type IconePainel } from "./icones";

/**
 * As pecas que as telas do painel dividem.
 *
 * Toda pagina daqui tem o mesmo esqueleto - titulo, subtitulo, cartoes - e repetir as
 * classes em seis arquivos e como um acabam divergindo em dois pixels cada.
 */

export function Cabecalho({
  titulo,
  sub,
  acao,
}: {
  titulo: string;
  sub?: ReactNode;
  acao?: ReactNode;
}) {
  return (
    <header className="flex flex-wrap items-start justify-between gap-4">
      <div>
        <h1 className="text-3xl font-semibold tracking-tight text-acento">{titulo}</h1>
        {sub ? <p className="mt-1.5 text-sm text-texto-suave">{sub}</p> : null}
      </div>

      {acao}
    </header>
  );
}

export function Painel({
  children,
  className = "",
  destaque = false,
}: {
  children: ReactNode;
  className?: string;
  destaque?: boolean;
}) {
  return (
    <section
      className={`rounded-xl border bg-superficie ${
        destaque ? "border-acento/30" : "border-borda-suave"
      } ${className}`}
    >
      {children}
    </section>
  );
}

export function Secao({ children }: { children: ReactNode }) {
  return (
    <h2 className="text-[11px] font-medium uppercase tracking-[0.12em] text-texto-suave">
      {children}
    </h2>
  );
}

export function Rotulo({ children }: { children: ReactNode }) {
  return (
    <span className="text-[11px] font-medium uppercase tracking-[0.09em] text-texto-suave">
      {children}
    </span>
  );
}

type Tom = "neutro" | "bom" | "atencao" | "critico" | "acento";

const TOM: Record<Tom, string> = {
  neutro: "bg-superficie-2 text-texto-suave",
  bom: "bg-bom/15 text-bom",
  atencao: "bg-atencao/15 text-atencao",
  critico: "bg-critico/15 text-critico",
  acento: "bg-acento-tenue text-acento",
};

/** A cor carrega informacao, entao o texto sempre acompanha - daltonismo e comum. */
export function Selo({ children, tom = "neutro" }: { children: ReactNode; tom?: Tom }) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-md px-2 py-0.5 text-xs font-medium ${TOM[tom]}`}
    >
      {children}
    </span>
  );
}

/** Selo com bolinha, para estado que muda sozinho (ativa, online, pendente). */
export function SeloVivo({ children, tom = "bom" }: { children: ReactNode; tom?: Tom }) {
  const bola = {
    neutro: "bg-texto-suave",
    bom: "bg-bom",
    atencao: "bg-atencao",
    critico: "bg-critico",
    acento: "bg-acento",
  }[tom];

  return (
    <Selo tom={tom}>
      <span className={`size-1.5 rounded-full ${bola}`} />
      {children}
    </Selo>
  );
}

/** O estado de uma cobranca, sempre com a mesma cor e a mesma palavra nas duas telas. */
export function SeloCobranca({
  status,
}: {
  status: "pendente" | "aprovada" | "recusada" | "estornada";
}) {
  const como = {
    aprovada: { tom: "bom", texto: "Aprovada" },
    pendente: { tom: "atencao", texto: "Pendente" },
    recusada: { tom: "critico", texto: "Recusada" },
    // Estorno nao e culpa nem erro: e um acerto de contas. Cinza, sem alarme.
    estornada: { tom: "neutro", texto: "Estornada" },
  } as const;

  return <Selo tom={como[status].tom}>{como[status].texto}</Selo>;
}

/** O estado de um chamado, com as mesmas palavras nas duas telas. */
export function SeloChamado({
  status,
  paraAdmin = false,
}: {
  status: "aberto" | "respondido" | "resolvido";
  paraAdmin?: boolean;
}) {
  // O mesmo estado tem nomes diferentes dos dois lados: "aberto" para o cliente e
  // ele esperando; para quem atende, e a fila dele.
  if (status === "aberto") {
    return <Selo tom="atencao">{paraAdmin ? "esperando voce" : "esperando resposta"}</Selo>;
  }

  if (status === "respondido") {
    return <Selo tom="acento">{paraAdmin ? "aguardando cliente" : "respondido"}</Selo>;
  }

  return <Selo tom="bom">resolvido</Selo>;
}

const BOTAO = {
  principal: "bg-acento text-acento-escuro hover:bg-acento/90 disabled:opacity-50",
  secundario: "border border-borda text-texto hover:bg-superficie-2 disabled:opacity-50",
  perigo: "border border-critico/40 text-critico hover:bg-critico/10 disabled:opacity-50",
  fantasma: "text-texto-suave hover:bg-superficie-2 hover:text-texto",
};

type Aparencia = keyof typeof BOTAO;

const BASE =
  "inline-flex items-center justify-center gap-2 rounded-lg px-4 py-2.5 text-sm font-medium transition-colors";

export function Botao({
  aparencia = "principal",
  className = "",
  ...resto
}: ComponentProps<"button"> & { aparencia?: Aparencia }) {
  return <button {...resto} className={`${BASE} ${BOTAO[aparencia]} ${className}`} />;
}

export function BotaoLink({
  aparencia = "principal",
  className = "",
  ...resto
}: ComponentProps<typeof Link> & { aparencia?: Aparencia }) {
  return <Link {...resto} className={`${BASE} ${BOTAO[aparencia]} ${className}`} />;
}

/**
 * Estado vazio.
 *
 * Tela sem dado nao pode ficar em branco: quem olha nao sabe se esta carregando, se
 * quebrou, ou se realmente nao ha nada. Todo vazio daqui diz o que e e, quando cabe,
 * o que fazer a respeito.
 */
export function Vazio({
  icone,
  titulo,
  children,
  acao,
}: {
  icone: IconePainel;
  titulo: string;
  children?: ReactNode;
  acao?: ReactNode;
}) {
  return (
    <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed border-borda px-6 py-14 text-center">
      <span className="grid size-11 place-items-center rounded-full bg-superficie-2 text-texto-suave">
        <Icone nome={icone} className="size-5" />
      </span>

      <div>
        <p className="font-medium">{titulo}</p>
        {children ? (
          <p className="mx-auto mt-1 max-w-sm text-sm text-texto-suave">{children}</p>
        ) : null}
      </div>

      {acao}
    </div>
  );
}

export function Aviso({
  tom = "atencao",
  children,
}: {
  tom?: "atencao" | "critico" | "acento";
  children: ReactNode;
}) {
  const cores = {
    atencao: "border-atencao/30 bg-atencao/10",
    critico: "border-critico/30 bg-critico/10",
    acento: "border-acento/25 bg-acento-tenue",
  };

  return (
    <div className={`flex gap-3 rounded-lg border px-4 py-3 text-sm ${cores[tom]}`}>
      <Icone nome="aviso" className="mt-0.5 size-4 shrink-0" />
      <div className="leading-relaxed">{children}</div>
    </div>
  );
}

/** Numero grande com legenda. A fileira de cartoes no topo das telas. */
export function Numero({
  rotulo,
  valor,
  nota,
  icone,
}: {
  rotulo: string;
  valor: ReactNode;
  nota?: ReactNode;
  icone: IconePainel;
}) {
  return (
    <Painel className="flex items-start justify-between gap-4 p-5">
      <div className="min-w-0">
        <p className="text-sm text-texto-suave">{rotulo}</p>
        <p className="mt-2 text-2xl font-semibold tracking-tight">{valor}</p>
        {nota ? <p className="mt-1 text-xs text-texto-suave">{nota}</p> : null}
      </div>

      <span className="grid size-9 shrink-0 place-items-center rounded-lg bg-superficie-2 text-texto-suave">
        <Icone nome={icone} />
      </span>
    </Painel>
  );
}

export function dataCurta(d: Date): string {
  return d.toLocaleDateString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric" });
}

export function dataLonga(d: Date): string {
  return d.toLocaleDateString("pt-BR", { day: "2-digit", month: "long", year: "numeric" });
}

export function dataEHora(d: Date): string {
  return d.toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

/**
 * Ha quanto tempo, em portugues.
 *
 * "ha 2 dias" diz mais que "19/08/2026" quando a pergunta e se a maquina ainda esta em
 * uso. A data exata continua no title, para quem precisa do numero.
 */
export function haQuantoTempo(d: Date, agora: Date = new Date()): string {
  const minutos = Math.max(0, Math.round((agora.getTime() - d.getTime()) / 60000));

  if (minutos < 1) return "agora";
  if (minutos < 60) return `ha ${minutos} min`;

  const horas = Math.round(minutos / 60);
  if (horas < 24) return `ha ${horas} h`;

  const dias = Math.round(horas / 24);
  if (dias < 30) return `ha ${dias} ${dias === 1 ? "dia" : "dias"}`;

  const meses = Math.round(dias / 30);
  if (meses < 12) return `ha ${meses} ${meses === 1 ? "mes" : "meses"}`;

  const anos = Math.round(meses / 12);
  return `ha ${anos} ${anos === 1 ? "ano" : "anos"}`;
}
