"use client";

import { useActionState } from "react";

import { salvarUsuario, type EstadoDaEdicao } from "@/app/admin/acoes";
import { Botao, Painel, Rotulo } from "@/components/painel/pecas";

/**
 * Editar os dados de um cliente.
 *
 * <p>O e-mail aqui e o login dele: salvar troca nos dois lados, e se o servico de
 * autenticacao recusar - endereco ja em uso, por exemplo - nada muda do nosso lado.
 * Meia troca seria pior que nenhuma: a pessoa entraria com um endereco e apareceria
 * no painel com outro.</p>
 */
export function EditarUsuario({
  usuarioId,
  nome,
  email,
  papel,
  souEu,
}: {
  usuarioId: string;
  nome: string;
  email: string;
  papel: "cliente" | "admin";
  souEu: boolean;
}) {
  const [estado, acao, enviando] = useActionState<EstadoDaEdicao, FormData>(
    salvarUsuario,
    undefined,
  );

  return (
    <Painel className="p-6">
      <form action={acao} className="flex flex-col gap-4">
        <input type="hidden" name="usuario" value={usuarioId} />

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

        <div className="grid gap-4 sm:grid-cols-2">
          <label className="flex flex-col gap-1.5">
            <Rotulo>Nome</Rotulo>
            <input
              name="nome"
              defaultValue={nome}
              maxLength={60}
              className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm"
            />
          </label>

          <label className="flex flex-col gap-1.5">
            <Rotulo>E-mail (e o login)</Rotulo>
            <input
              name="email"
              type="email"
              defaultValue={email}
              className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm"
            />
          </label>
        </div>

        <label className="flex max-w-xs flex-col gap-1.5">
          <Rotulo>Papel</Rotulo>
          <select
            name="papel"
            defaultValue={papel}
            disabled={souEu && papel === "admin"}
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm disabled:opacity-50"
          >
            <option value="cliente">Cliente</option>
            <option value="admin">Administrador</option>
          </select>

          <span className="text-xs text-texto-suave">
            {souEu && papel === "admin"
              ? "Voce nao pode tirar o proprio papel: ficaria sem como voltar."
              : "Administrador ve e edita os dados de todo mundo."}
          </span>
        </label>

        <div>
          <Botao type="submit" disabled={enviando}>
            {enviando ? "Salvando..." : "Salvar dados"}
          </Botao>
        </div>
      </form>
    </Painel>
  );
}
