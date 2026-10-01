"use client";

import Link from "next/link";
import { useEffect, useState } from "react";

import { MenuDoPerfil, type QuemSou } from "./menu-do-perfil";

/**
 * O canto direito da barra na landing.
 *
 * <p>Pergunta quem esta logado depois que a pagina chega, para a landing continuar
 * pre-renderizada. Enquanto nao sabe, mostra um espaco do tamanho certo: trocar
 * "Entrar" pela foto no meio da leitura e pior do que esperar meio segundo.</p>
 */
export function UsuarioNaBarra() {
  const [eu, setEu] = useState<QuemSou | null | undefined>(undefined);

  useEffect(() => {
    let vivo = true;

    fetch("/api/eu", { cache: "no-store" })
      .then((r) => r.json())
      .then((d) => {
        if (vivo) setEu(d.logado ? d : null);
      })
      .catch(() => {
        // Sem resposta, trata como visitante: mostrar "Entrar" para quem ja esta
        // logado custa um clique; esconder a entrada de quem nao esta custa a venda.
        if (vivo) setEu(null);
      });

    return () => {
      vivo = false;
    };
  }, []);

  if (eu === undefined) {
    return <span aria-hidden="true" className="h-9 w-[8.5rem]" />;
  }

  if (eu) {
    return <MenuDoPerfil eu={eu} />;
  }

  return (
    <>
      <Link
        href="/entrar"
        className="hidden rounded-lg px-3 py-1.5 text-sm text-texto-suave transition-colors hover:text-texto sm:block"
      >
        Entrar
      </Link>

      <Link
        href="/entrar?novo=1"
        className="rounded-lg bg-acento px-3.5 py-1.5 text-sm font-medium text-acento-escuro transition-colors hover:bg-acento/90"
      >
        Criar conta
      </Link>
    </>
  );
}
