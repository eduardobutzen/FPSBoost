"use client";

import { useActionState, useRef, useState } from "react";

import { Botao, Painel, Rotulo } from "@/components/painel/pecas";

import { salvarPerfil, tirarFoto, type EstadoDoPerfil } from "./acoes";

/**
 * Nome e foto.
 *
 * <p>Mostra a previa antes de enviar: escolher um arquivo e so descobrir como ficou
 * depois de recarregar e o tipo de coisa que faz a pessoa trocar a foto tres vezes.</p>
 */
export function FormularioDoPerfil({
  nome,
  email,
  avatarUrl,
}: {
  nome: string;
  email: string;
  avatarUrl: string | null;
}) {
  const [estado, acao, enviando] = useActionState<EstadoDoPerfil, FormData>(
    salvarPerfil,
    undefined,
  );

  const [previa, setPrevia] = useState<string | null>(null);
  const campo = useRef<HTMLInputElement>(null);

  const mostrando = previa ?? avatarUrl;

  return (
    <Painel className="p-6">
      <form action={acao} className="flex flex-col gap-5">
        {estado?.erro ? (
          <div className="rounded-lg border border-critico/30 bg-critico/10 px-4 py-3 text-sm">
            {estado.erro}
          </div>
        ) : null}

        {estado?.feito ? (
          <div className="rounded-lg border border-bom/30 bg-bom/10 px-4 py-3 text-sm">
            {estado.feito}
          </div>
        ) : null}

        <div className="flex flex-wrap items-center gap-5">
          {mostrando ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img
              src={mostrando}
              alt=""
              className="size-20 shrink-0 rounded-full object-cover"
            />
          ) : (
            <span className="grid size-20 shrink-0 place-items-center rounded-full bg-superficie-2 text-2xl font-semibold text-texto-suave">
              {nome.trim().charAt(0).toUpperCase() || "?"}
            </span>
          )}

          <div className="flex flex-col gap-2">
            <div className="flex flex-wrap gap-2">
              <Botao
                type="button"
                aparencia="secundario"
                className="px-3.5 py-2 text-xs"
                onClick={() => campo.current?.click()}
              >
                Escolher foto
              </Botao>

              {avatarUrl ? (
                <Botao
                  type="button"
                  aparencia="perigo"
                  className="px-3.5 py-2 text-xs"
                  onClick={() => {
                    setPrevia(null);
                    void tirarFoto();
                  }}
                >
                  Remover
                </Botao>
              ) : null}
            </div>

            <p className="text-xs text-texto-suave">PNG, JPG ou WEBP, ate 2 MB.</p>
          </div>

          <input
            ref={campo}
            type="file"
            name="foto"
            accept="image/png,image/jpeg,image/webp"
            className="sr-only"
            onChange={(e) => {
              const f = e.target.files?.[0];
              setPrevia(f ? URL.createObjectURL(f) : null);
            }}
          />
        </div>

        <label className="flex max-w-sm flex-col gap-1.5">
          <Rotulo>Nome</Rotulo>
          <input
            name="nome"
            defaultValue={nome}
            maxLength={60}
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm"
          />
          <span className="text-xs text-texto-suave">
            E como voce aparece aqui, no suporte e dentro do app.
          </span>
        </label>

        <div className="max-w-sm">
          <Rotulo>E-mail</Rotulo>
          <p className="mt-1.5 truncate rounded-lg border border-borda-suave bg-superficie-2/50 px-3.5 py-2.5 text-sm text-texto-suave">
            {email}
          </p>
          <span className="text-xs text-texto-suave">
            Trocar de e-mail mexe no login. Abra um chamado e fazemos junto.
          </span>
        </div>

        <div>
          <Botao type="submit" disabled={enviando}>
            {enviando ? "Salvando..." : "Salvar"}
          </Botao>
        </div>
      </form>
    </Painel>
  );
}
