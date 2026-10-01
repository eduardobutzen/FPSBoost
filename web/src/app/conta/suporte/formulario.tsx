"use client";

import { useActionState, useState } from "react";

import { Botao, Painel, Rotulo } from "@/components/painel/pecas";
import { ASSUNTOS } from "@/lib/suporte/assuntos";

import { abrirChamado, type EstadoDoChamado } from "./acoes";

/**
 * Abrir um chamado.
 *
 * <p>O assunto vem primeiro e nao e um campo de texto: ele muda a dica que aparece
 * embaixo, e e por ele que o administrador sabe o que o espera antes de abrir. Deixar
 * a pessoa escrever "ajuda" num campo livre nao ajuda nem ela nem quem responde.</p>
 */
export function FormularioDeChamado() {
  const [estado, acao, enviando] = useActionState<EstadoDoChamado, FormData>(
    abrirChamado,
    undefined,
  );

  const [assunto, setAssunto] = useState(ASSUNTOS[0].valor);
  const escolhido = ASSUNTOS.find((a) => a.valor === assunto) ?? ASSUNTOS[0];

  return (
    <Painel className="p-6">
      <form action={acao} className="flex flex-col gap-4">
        {estado?.erro ? (
          <div className="rounded-lg border border-critico/30 bg-critico/10 px-4 py-3 text-sm">
            {estado.erro}
          </div>
        ) : null}

        <div className="flex flex-col gap-2">
          <Rotulo>Sobre o que e</Rotulo>

          <div className="grid gap-2 sm:grid-cols-2">
            {ASSUNTOS.map((a) => (
              <label
                key={a.valor}
                className={`cursor-pointer rounded-lg border px-4 py-3 text-sm transition-colors ${
                  assunto === a.valor
                    ? "border-acento/50 bg-acento-tenue text-acento"
                    : "border-borda-suave bg-superficie-2 text-texto-suave hover:text-texto"
                }`}
              >
                <input
                  type="radio"
                  name="assunto"
                  value={a.valor}
                  checked={assunto === a.valor}
                  onChange={() => setAssunto(a.valor)}
                  className="sr-only"
                />
                {a.texto}
              </label>
            ))}
          </div>

          <p className="text-xs leading-relaxed text-texto-suave">{escolhido.dica}</p>
        </div>

        <label className="flex flex-col gap-1.5">
          <Rotulo>Titulo</Rotulo>
          <input
            name="titulo"
            maxLength={120}
            required
            placeholder="Em uma linha, o que aconteceu"
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm placeholder:text-texto-suave/50"
          />
        </label>

        <label className="flex flex-col gap-1.5">
          <Rotulo>Conte com detalhe</Rotulo>
          <textarea
            name="corpo"
            rows={6}
            maxLength={4000}
            required
            placeholder={
              assunto === "hardware"
                ? "Que peca voce trocou? O painel chegou a abrir depois da troca?"
                : "Quanto mais detalhe, menos ida e volta."
            }
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-3 text-sm leading-relaxed placeholder:text-texto-suave/50"
          />
        </label>

        <div className="flex items-center gap-3">
          <Botao type="submit" disabled={enviando}>
            {enviando ? "Abrindo..." : "Abrir chamado"}
          </Botao>

          <span className="text-xs text-texto-suave">
            A conversa fica aqui mesmo, nao no e-mail.
          </span>
        </div>
      </form>
    </Painel>
  );
}
