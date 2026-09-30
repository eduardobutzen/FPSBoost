import Link from "next/link";
import type { ComponentProps, ReactNode } from "react";

/**
 * As pecas que as tres telas dividem.
 *
 * Existe para que landing, area do cliente e painel admin nao acabem com tres
 * aparencias - e porque acertar contraste e estado de foco uma vez e melhor do que
 * tres vezes pela metade.
 */

export function Cartao({
  children,
  className = "",
}: {
  children: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={`rounded-xl border border-borda-suave bg-superficie p-5 ${className}`}
    >
      {children}
    </div>
  );
}

export function Titulo({ children, sub }: { children: ReactNode; sub?: ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <h1 className="text-2xl font-semibold tracking-tight text-balance">{children}</h1>
      {sub ? <p className="text-sm text-texto-suave">{sub}</p> : null}
    </div>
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

/** Selo de estado. A cor carrega informacao, entao o texto sempre acompanha. */
export function Selo({ children, tom = "neutro" }: { children: ReactNode; tom?: Tom }) {
  return (
    <span
      className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ${TOM[tom]}`}
    >
      {children}
    </span>
  );
}

const BOTAO = {
  principal:
    "bg-acento text-acento-escuro hover:bg-acento/90 disabled:opacity-50",
  secundario:
    "border border-borda text-texto hover:bg-superficie-2 disabled:opacity-50",
  perigo:
    "border border-critico/40 text-critico hover:bg-critico/10 disabled:opacity-50",
};

type Aparencia = keyof typeof BOTAO;

export function Botao({
  aparencia = "principal",
  className = "",
  ...resto
}: ComponentProps<"button"> & { aparencia?: Aparencia }) {
  return (
    <button
      {...resto}
      className={`inline-flex items-center justify-center gap-2 rounded-lg px-4 py-2.5 text-sm font-medium transition-colors ${BOTAO[aparencia]} ${className}`}
    />
  );
}

export function BotaoLink({
  aparencia = "principal",
  className = "",
  ...resto
}: ComponentProps<typeof Link> & { aparencia?: Aparencia }) {
  return (
    <Link
      {...resto}
      className={`inline-flex items-center justify-center gap-2 rounded-lg px-4 py-2.5 text-sm font-medium transition-colors ${BOTAO[aparencia]} ${className}`}
    />
  );
}

/**
 * Estado vazio.
 *
 * Tela sem dado nao pode ficar em branco: o usuario nao sabe se esta carregando, se
 * quebrou, ou se realmente nao ha nada. Por isso todo vazio aqui diz o que e e, quando
 * cabe, o que fazer.
 */
export function Vazio({ children, acao }: { children: ReactNode; acao?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-3 rounded-xl border border-dashed border-borda px-6 py-12 text-center">
      <p className="max-w-sm text-sm text-texto-suave">{children}</p>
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
    <div className={`rounded-lg border px-4 py-3 text-sm ${cores[tom]}`}>{children}</div>
  );
}

/** A marca, usada no cabecalho das tres telas. */
export function Marca({ href = "/" }: { href?: string }) {
  return (
    <Link href={href} className="flex items-center gap-2.5">
      <span className="grid size-7 place-items-center rounded-md bg-acento text-sm font-bold text-acento-escuro">
        P
      </span>
      <span className="font-semibold tracking-tight">PhantonBoost</span>
    </Link>
  );
}
