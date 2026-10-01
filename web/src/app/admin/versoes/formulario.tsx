"use client";

import { useActionState } from "react";

import { publicarVersao, type EstadoDaPublicacao } from "@/app/admin/acoes";
import { Botao, Painel, Rotulo } from "@/components/painel/pecas";

/**
 * O formulario de publicacao.
 *
 * <p>Componente de cliente so por causa de <code>useActionState</code>: os erros
 * precisam voltar para a tela com o que foi digitado ainda la. Publicar uma versao
 * exige colar um SHA-256 de 64 caracteres, e perder isso por causa de um ponto a mais
 * no numero da versao seria uma crueldade pequena e repetida.</p>
 */
export function FormularioDeVersao() {
  const [estado, acao, enviando] = useActionState<EstadoDaPublicacao, FormData>(
    publicarVersao,
    undefined,
  );

  return (
    <Painel className="p-6">
      <form action={acao} className="flex flex-col gap-4">
        {estado?.erros?.length ? (
          <div className="rounded-lg border border-critico/30 bg-critico/10 px-4 py-3 text-sm">
            <ul className="flex flex-col gap-1">
              {estado.erros.map((erro) => (
                <li key={erro}>{erro}</li>
              ))}
            </ul>
          </div>
        ) : null}

        {estado?.feito ? (
          <div className="rounded-lg border border-bom/30 bg-bom/10 px-4 py-3 text-sm">
            Versao {estado.feito} publicada. Ela ja aparece na area dos clientes.
          </div>
        ) : null}

        <div className="grid gap-4 sm:grid-cols-3">
          <Campo nome="versao" rotulo="Versao" dica="1.2.0" obrigatorio />

          <label className="flex flex-col gap-1.5">
            <Rotulo>Canal</Rotulo>
            <select
              name="canal"
              defaultValue="estavel"
              className="rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2.5 text-sm"
            >
              <option value="estavel">Estavel</option>
              <option value="beta">Beta</option>
            </select>
          </label>

          <Campo
            nome="tamanhoBytes"
            rotulo="Tamanho em bytes"
            dica="61000000"
            tipo="number"
            obrigatorio
          />
        </div>

        <Campo
          nome="arquivo"
          rotulo="Endereco do instalador"
          dica="https://.../PhantomBoost-1.2.0.exe"
          obrigatorio
        />

        <Campo
          nome="sha256"
          rotulo="SHA-256"
          dica="64 caracteres hexadecimais"
          mono
          obrigatorio
        />

        <label className="flex flex-col gap-1.5">
          <Rotulo>Notas da versao</Rotulo>
          <textarea
            name="notas"
            rows={5}
            placeholder={"Uma mudanca por linha.\nO hifen da frente e opcional."}
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2.5 text-sm leading-relaxed placeholder:text-texto-suave/50"
          />
          <span className="text-xs text-texto-suave">
            Cada linha vira um item na tela de atualizacoes do cliente.
          </span>
        </label>

        <div className="flex items-center gap-3">
          <Botao type="submit" disabled={enviando}>
            {enviando ? "Publicando..." : "Publicar versao"}
          </Botao>

          <span className="text-xs text-texto-suave">
            Publicar libera o download para todos os clientes com assinatura ativa.
          </span>
        </div>
      </form>
    </Painel>
  );
}

function Campo({
  nome,
  rotulo,
  dica,
  tipo = "text",
  mono = false,
  obrigatorio = false,
}: {
  nome: string;
  rotulo: string;
  dica: string;
  tipo?: string;
  mono?: boolean;
  obrigatorio?: boolean;
}) {
  return (
    <label className="flex flex-col gap-1.5">
      <Rotulo>{rotulo}</Rotulo>
      <input
        type={tipo}
        name={nome}
        placeholder={dica}
        required={obrigatorio}
        // A validacao de verdade esta no servidor, em `conferir`. Isto aqui so evita a
        // ida ao servidor no caso obvio do campo em branco.
        className={`rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2.5 text-sm placeholder:text-texto-suave/50 ${
          mono ? "font-mono text-xs" : ""
        }`}
      />
    </label>
  );
}
