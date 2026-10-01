"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Icone, type IconePainel } from "@/components/painel/icones";

/**
 * A trilha do painel de administracao.
 *
 * Separada da trilha do cliente, e nao a mesma com outra lista: as duas vao divergir
 * (a de administracao ganha contadores e avisos de fila travada) e um componente que
 * atende dois donos acaba cheio de condicional.
 */

const GRUPOS: { titulo: string; itens: { href: string; texto: string; icone: IconePainel }[] }[] = [
  {
    titulo: "Painel",
    itens: [{ href: "/admin", texto: "Visao geral", icone: "visao" }],
  },
  {
    titulo: "Negocio",
    itens: [
      { href: "/admin/clientes", texto: "Clientes", icone: "clientes" },
      { href: "/admin/vendas", texto: "Vendas", icone: "vendas" },
    ],
  },
  {
    titulo: "Produto",
    itens: [{ href: "/admin/versoes", texto: "Versoes", icone: "download" }],
  },
  {
    titulo: "Sistema",
    itens: [{ href: "/admin/registro", texto: "Registro", icone: "registro" }],
  },
];

export function TrilhaAdmin() {
  const caminho = usePathname();

  return (
    <nav className="flex flex-col gap-6 rounded-xl border border-borda-suave bg-superficie p-3">
      {GRUPOS.map((grupo) => (
        <div key={grupo.titulo} className="flex flex-col gap-1">
          <h2 className="px-3 pb-1.5 text-[11px] font-medium uppercase tracking-[0.12em] text-texto-suave/70">
            {grupo.titulo}
          </h2>

          {grupo.itens.map((item) => {
            // A ficha de um cliente fica em /admin/clientes/<id>, e ali o item
            // "Clientes" precisa continuar aceso - por isso o prefixo. A raiz /admin
            // e a excecao: com prefixo ela acenderia em todas as telas de uma vez.
            const aqui =
              item.href === "/admin" ? caminho === "/admin" : caminho.startsWith(item.href);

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
