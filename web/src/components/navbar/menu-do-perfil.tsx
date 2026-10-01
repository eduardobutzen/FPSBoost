"use client";

import Link from "next/link";
import { useEffect, useRef, useState } from "react";

import { Icone } from "@/components/painel/icones";

/**
 * O menu que abre na foto de perfil.
 *
 * <p>Componente de cliente por causa de uma coisa so: fechar ao clicar fora. Um
 * <code>&lt;details&gt;</code> abriria sem JavaScript nenhum, mas ficaria aberto
 * enquanto a pessoa navega pela pagina - e um menu que nao fecha e pior do que um
 * menu que custa dois kilobytes.</p>
 */

export interface QuemSou {
  nome: string;
  email: string;
  avatarUrl: string | null;
  admin: boolean;
}

export function MenuDoPerfil({ eu }: { eu: QuemSou }) {
  const [aberto, setAberto] = useState(false);
  const caixa = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!aberto) return;

    function fora(e: MouseEvent) {
      if (!caixa.current?.contains(e.target as Node)) setAberto(false);
    }

    function esc(e: KeyboardEvent) {
      if (e.key === "Escape") setAberto(false);
    }

    document.addEventListener("mousedown", fora);
    document.addEventListener("keydown", esc);

    return () => {
      document.removeEventListener("mousedown", fora);
      document.removeEventListener("keydown", esc);
    };
  }, [aberto]);

  return (
    <div ref={caixa} className="relative">
      <button
        type="button"
        onClick={() => setAberto((v) => !v)}
        aria-expanded={aberto}
        aria-haspopup="menu"
        className="flex items-center gap-2.5 rounded-lg border border-borda-suave bg-superficie py-1 pl-1 pr-2 transition-colors hover:bg-superficie-2"
      >
        <Retrato eu={eu} tamanho={28} />

        <span className="hidden max-w-[9rem] truncate text-sm font-medium sm:block">
          {eu.nome}
        </span>

        <Icone
          nome="seta"
          className={`size-3.5 text-texto-suave transition-transform ${aberto ? "-rotate-90" : "rotate-90"}`}
        />
      </button>

      {aberto ? (
        <div
          role="menu"
          className="absolute right-0 top-[calc(100%+6px)] z-50 w-60 overflow-hidden rounded-xl border border-borda bg-superficie shadow-xl shadow-black/50"
        >
          <div className="flex items-center gap-3 border-b border-borda-suave p-3">
            <Retrato eu={eu} tamanho={36} />

            <div className="min-w-0">
              <p className="truncate text-sm font-medium">{eu.nome}</p>
              <p className="truncate text-xs text-texto-suave">{eu.email}</p>
            </div>
          </div>

          <div className="flex flex-col p-1.5">
            <Item href="/conta" icone="visao" onIr={() => setAberto(false)}>
              Minha conta
            </Item>
            <Item href="/conta/perfil" icone="clientes" onIr={() => setAberto(false)}>
              Editar perfil
            </Item>
            <Item href="/conta/suporte" icone="registro" onIr={() => setAberto(false)}>
              Suporte
            </Item>

            {/*
              So quem administra ve. Nao e seguranca - essa esta no servidor, que
              responde 404 - e sim nao oferecer a quem nao pode usar.
            */}
            {eu.admin ? (
              <Item href="/admin" icone="escudo" onIr={() => setAberto(false)} destaque>
                Administracao
              </Item>
            ) : null}
          </div>

          <form action="/api/sair" method="post" className="border-t border-borda-suave p-1.5">
            <button
              type="submit"
              className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-sm text-texto-suave transition-colors hover:bg-superficie-2 hover:text-texto"
            >
              <Icone nome="sair" className="size-4" />
              Sair
            </button>
          </form>
        </div>
      ) : null}
    </div>
  );
}

function Item({
  href,
  icone,
  children,
  onIr,
  destaque = false,
}: {
  href: string;
  icone: "visao" | "clientes" | "registro" | "escudo";
  children: React.ReactNode;
  onIr: () => void;
  destaque?: boolean;
}) {
  return (
    <Link
      href={href}
      role="menuitem"
      onClick={onIr}
      className={`flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm transition-colors hover:bg-superficie-2 ${
        destaque ? "text-atencao" : "text-texto-suave hover:text-texto"
      }`}
    >
      <Icone nome={icone} className="size-4" />
      {children}
    </Link>
  );
}

/**
 * A foto, ou a inicial quando nao ha foto.
 *
 * <p><code>&lt;img&gt;</code> cru e nao <code>next/image</code>: o endereco vem do
 * armazenamento do Supabase e muda a cada troca de foto, entao a otimizacao no
 * servidor nao teria o que reaproveitar - so somaria uma ida ao servidor na frente de
 * uma imagem que ja esta pequena.</p>
 */
export function Retrato({ eu, tamanho = 28 }: { eu: QuemSou; tamanho?: number }) {
  const lado = { width: tamanho, height: tamanho };

  if (eu.avatarUrl) {
    return (
      // eslint-disable-next-line @next/next/no-img-element
      <img
        src={eu.avatarUrl}
        alt=""
        style={lado}
        className="shrink-0 rounded-full object-cover"
      />
    );
  }

  return (
    <span
      style={lado}
      className="grid shrink-0 place-items-center rounded-full bg-superficie-2 text-xs font-semibold text-texto-suave"
    >
      {eu.nome.trim().charAt(0).toUpperCase() || "?"}
    </span>
  );
}
