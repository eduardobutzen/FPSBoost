"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Icone, type IconePainel } from "./icones";

/**
 * A trilha lateral do painel.
 *
 * E o unico componente de cliente da area logada, e so porque destacar onde a pessoa
 * esta exige saber o caminho atual - o servidor renderiza o mesmo layout para todas as
 * paginas filhas. Todo o resto do painel continua sendo servidor.
 */

interface Item {
  href: string;
  texto: string;
  icone: IconePainel;
}

interface Grupo {
  titulo: string;
  itens: Item[];
}

export const GRUPOS: Grupo[] = [
  {
    titulo: "Conta",
    itens: [
      { href: "/conta", texto: "Visao geral", icone: "visao" },
      { href: "/conta/assinatura", texto: "Assinatura", icone: "assinatura" },
      { href: "/conta/pedidos", texto: "Pedidos", icone: "pedidos" },
      { href: "/conta/suporte", texto: "Suporte", icone: "registro" },
    ],
  },
  {
    titulo: "Produto",
    itens: [
      { href: "/conta/computador", texto: "Meu computador", icone: "computadores" },
      { href: "/conta/download", texto: "Download", icone: "download" },
      { href: "/conta/atualizacoes", texto: "Atualizacoes", icone: "novidades" },
    ],
  },
];

export function Trilha() {
  const caminho = usePathname();

  return (
    <nav className="flex flex-col gap-6 rounded-xl border border-borda-suave bg-superficie p-3">
      {GRUPOS.map((grupo) => (
        <div key={grupo.titulo} className="flex flex-col gap-1">
          <h2 className="px-3 pb-1.5 text-[11px] font-medium uppercase tracking-[0.12em] text-texto-suave/70">
            {grupo.titulo}
          </h2>

          {grupo.itens.map((item) => {
            // Comparacao exata, nao startsWith: com prefixo, "/conta" ficaria aceso em
            // todas as paginas filhas e a trilha marcaria dois lugares ao mesmo tempo.
            // A conversa de um chamado fica em /conta/suporte/<id>, e ali o item
            // "Suporte" precisa continuar aceso - por isso o prefixo para ele.
            const aqui =
              item.href === "/conta/suporte"
                ? caminho.startsWith(item.href)
                : caminho === item.href;

            return (
              <Link
                key={item.href}
                href={item.href}
                aria-current={aqui ? "page" : undefined}
                className={`flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm transition-colors ${
                  aqui
                    ? "bg-acento-tenue font-medium text-acento"
                    : "text-texto-suave hover:bg-superficie-2 hover:text-texto"
                }`}
              >
                <Icone nome={item.icone} />
                {item.texto}
              </Link>
            );
          })}
        </div>
      ))}
    </nav>
  );
}
