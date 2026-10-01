"use client";

import { useCallback, useEffect, useRef, useState } from "react";

import { Botao } from "@/components/painel/pecas";

/**
 * A conversa de um chamado, dos dois lados.
 *
 * <p>O mesmo componente serve ao cliente e ao administrador: muda de que lado as
 * bolhas aparecem e nada mais. Duas copias disto divergiriam no primeiro ajuste de
 * rolagem.</p>
 */

export interface MensagemNaTela {
  id: string;
  corpo: string;
  deAdmin: boolean;
  autor: string | null;
  criadaEm: string;
}

const INTERVALO_MS = 3000;

export function Chat({
  ticketId,
  iniciais,
  souAdmin,
  fechado,
}: {
  ticketId: string;
  iniciais: MensagemNaTela[];
  souAdmin: boolean;
  fechado: boolean;
}) {
  const [mensagens, setMensagens] = useState(iniciais);
  const [texto, setTexto] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  const fim = useRef<HTMLDivElement>(null);
  const ultima = mensagens.at(-1)?.id;

  /**
   * Junta so o que ainda nao esta na tela.
   *
   * A propria mensagem volta tanto do POST quanto da proxima consulta; sem conferir o
   * id, ela apareceria duas vezes por um instante.
   */
  const juntar = useCallback((novas: MensagemNaTela[]) => {
    if (novas.length === 0) return;

    setMensagens((antes) => {
      const vistos = new Set(antes.map((m) => m.id));
      const inedita = novas.filter((m) => !vistos.has(m.id));

      return inedita.length > 0 ? [...antes, ...inedita] : antes;
    });
  }, []);

  useEffect(() => {
    let vivo = true;
    let relogio: ReturnType<typeof setTimeout>;

    async function bater() {
      // Aba escondida nao precisa de conversa em tempo real. Sem esta checagem, uma
      // aba esquecida aberta a noite inteira faz 1.200 consultas por hora.
      if (document.visibilityState === "visible") {
        try {
          const r = await fetch(
            `/api/suporte/${ticketId}${ultima ? `?depois=${ultima}` : ""}`,
            { cache: "no-store" },
          );

          if (r.ok && vivo) {
            juntar((await r.json()).mensagens ?? []);
          }
        } catch {
          // Rede caiu. A proxima batida tenta de novo; avisar a cada falha
          // transformaria um tunel de metro numa tela cheia de erro.
        }
      }

      if (vivo) relogio = setTimeout(bater, INTERVALO_MS);
    }

    relogio = setTimeout(bater, INTERVALO_MS);

    return () => {
      vivo = false;
      clearTimeout(relogio);
    };
  }, [ticketId, ultima, juntar]);

  // Desce ao chegar mensagem nova. `block: "nearest"` para nao arrastar a pagina
  // inteira quando a conversa ja esta visivel.
  useEffect(() => {
    fim.current?.scrollIntoView({ behavior: "smooth", block: "nearest" });
  }, [mensagens.length]);

  async function enviar() {
    const corpo = texto.trim();

    if (corpo.length === 0 || enviando) return;

    setEnviando(true);
    setErro(null);

    try {
      const r = await fetch(`/api/suporte/${ticketId}`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ corpo, depois: ultima }),
      });

      if (!r.ok) {
        setErro("Nao consegui enviar. Tente de novo.");
        return;
      }

      juntar((await r.json()).mensagens ?? []);
      setTexto("");
    } catch {
      setErro("Sem conexao. O texto continua aqui.");
    } finally {
      setEnviando(false);
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex max-h-[28rem] flex-col gap-3 overflow-y-auto rounded-xl border border-borda-suave bg-superficie p-5">
        {mensagens.map((m) => (
          <Bolha key={m.id} mensagem={m} minha={m.deAdmin === souAdmin} />
        ))}
        <div ref={fim} />
      </div>

      {fechado ? (
        <p className="text-sm text-texto-suave">
          Este chamado esta resolvido. Escrever de novo reabre a conversa.
        </p>
      ) : null}

      <div className="flex flex-col gap-2">
        <textarea
          value={texto}
          onChange={(e) => setTexto(e.target.value)}
          onKeyDown={(e) => {
            // Enter envia, Shift+Enter quebra linha: e o que o dedo ja espera de um
            // campo de conversa.
            if (e.key === "Enter" && !e.shiftKey) {
              e.preventDefault();
              void enviar();
            }
          }}
          rows={3}
          maxLength={4000}
          placeholder={souAdmin ? "Responder ao cliente..." : "Escreva sua mensagem..."}
          className="w-full rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-3 text-sm leading-relaxed placeholder:text-texto-suave/50"
        />

        <div className="flex items-center justify-between gap-3">
          <span className="text-xs text-texto-suave">
            {erro ?? "Enter envia. Shift+Enter quebra linha."}
          </span>

          <Botao onClick={enviar} disabled={enviando || texto.trim().length === 0}>
            {enviando ? "Enviando..." : "Enviar"}
          </Botao>
        </div>
      </div>
    </div>
  );
}

function Bolha({ mensagem, minha }: { mensagem: MensagemNaTela; minha: boolean }) {
  const quando = new Date(mensagem.criadaEm).toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
  });

  return (
    <div className={`flex flex-col gap-1 ${minha ? "items-end" : "items-start"}`}>
      <div
        className={`max-w-[85%] whitespace-pre-wrap break-words rounded-xl px-4 py-2.5 text-sm leading-relaxed ${
          minha
            ? "bg-acento text-acento-escuro"
            : "border border-borda-suave bg-superficie-2 text-texto"
        }`}
      >
        {mensagem.corpo}
      </div>

      <span className="px-1 text-[11px] text-texto-suave">
        {mensagem.deAdmin ? "Suporte" : (mensagem.autor ?? "Voce")} · {quando}
      </span>
    </div>
  );
}
