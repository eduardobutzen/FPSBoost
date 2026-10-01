"use client";

import { useEffect, useState } from "react";

import { Botao, Painel, Rotulo, Selo } from "@/components/painel/pecas";
import { clienteDoNavegador } from "@/lib/auth/navegador";

/**
 * Discord e segundo fator.
 *
 * <p>Os dois moram no navegador porque e la que a biblioteca de autenticacao os
 * resolve: vincular o Discord redireciona a janela, e o codigo QR do segundo fator e
 * desenhado a partir de um segredo que nunca deve passar pelo nosso servidor - se
 * passasse, teriamos uma copia da chave que protege a conta do cliente.</p>
 */

interface Fator {
  id: string;
  status: string;
  friendly_name?: string;
}

export function Seguranca({ temDiscord }: { temDiscord: boolean }) {
  const [fatores, setFatores] = useState<Fator[] | null>(null);
  const [aviso, setAviso] = useState<string | null>(null);

  /*
   * Um contador em vez de uma funcao de recarregar: ligar ou desligar o segundo
   * fator incrementa, e o efeito busca de novo. Chamar a busca direto do botao
   * tambem funcionaria, mas duplicaria a limpeza de "componente desmontou no meio" -
   * que e o que o `ativo` resolve aqui numa linha.
   */
  const [rodada, setRodada] = useState(0);
  const recarregar = async () => setRodada((n) => n + 1);

  useEffect(() => {
    let ativo = true;

    (async () => {
      const supabase = clienteDoNavegador();
      const { data, error } = await supabase.auth.mfa.listFactors();

      if (!ativo) return;

      if (error) {
        setAviso("Nao consegui ler os seus fatores agora.");
        setFatores([]);
        return;
      }

      setFatores(data.totp ?? []);
    })();

    return () => {
      ativo = false;
    };
  }, [rodada]);

  const verificado = (fatores ?? []).filter((f) => f.status === "verified");

  return (
    <div className="flex flex-col gap-5">
      <Discord vinculado={temDiscord} onAviso={setAviso} />

      <Painel className="p-6">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5">
              <h3 className="font-medium">Verificacao em duas etapas</h3>
              {verificado.length > 0 ? (
                <Selo tom="bom">ligada</Selo>
              ) : (
                <Selo tom="atencao">desligada</Selo>
              )}
            </div>

            <p className="mt-1.5 max-w-lg text-sm leading-relaxed text-texto-suave">
              Um codigo de seis digitos do Google Authenticator, Authy ou 1Password,
              alem da senha. Sem isso, quem descobrir sua senha entra na sua conta e
              solta o seu computador.
            </p>
          </div>
        </div>

        {aviso ? (
          <p className="mt-4 rounded-lg border border-atencao/30 bg-atencao/10 px-4 py-3 text-sm">
            {aviso}
          </p>
        ) : null}

        <div className="mt-5">
          {fatores === null ? (
            <p className="text-sm text-texto-suave">Carregando...</p>
          ) : verificado.length > 0 ? (
            <Desligar fatores={verificado} onPronto={recarregar} onAviso={setAviso} />
          ) : (
            <Ligar onPronto={recarregar} onAviso={setAviso} fatoresSoltos={fatores} />
          )}
        </div>
      </Painel>
    </div>
  );
}

function Discord({
  vinculado,
  onAviso,
}: {
  vinculado: boolean;
  onAviso: (s: string | null) => void;
}) {
  const [indo, setIndo] = useState(false);

  async function vincular() {
    setIndo(true);
    onAviso(null);

    const supabase = clienteDoNavegador();

    const { error } = await supabase.auth.linkIdentity({
      provider: "discord",
      options: { redirectTo: `${location.origin}/conta/perfil` },
    });

    if (error) {
      setIndo(false);
      // A causa quase sempre e configuracao, nao o usuario: ou o provedor nao esta
      // ligado no Supabase, ou a vinculacao manual esta desativada.
      onAviso(
        "Nao consegui abrir o Discord. O provedor precisa estar ligado no Supabase " +
          `e a vinculacao manual ativada. (${error.message})`,
      );
    }
  }

  return (
    <Painel className="flex flex-wrap items-center justify-between gap-4 p-6">
      <div>
        <div className="flex items-center gap-2.5">
          <h3 className="font-medium">Discord</h3>
          {vinculado ? <Selo tom="bom">vinculado</Selo> : <Selo>nao vinculado</Selo>}
        </div>

        <p className="mt-1.5 max-w-lg text-sm leading-relaxed text-texto-suave">
          {vinculado
            ? "Voce pode entrar pelo Discord alem da senha."
            : "Vincule para entrar com um clique e para o suporte te reconhecer na comunidade."}
        </p>
      </div>

      {vinculado ? null : (
        <Botao aparencia="secundario" onClick={vincular} disabled={indo}>
          {indo ? "Abrindo..." : "Vincular Discord"}
        </Botao>
      )}
    </Painel>
  );
}

function Ligar({
  onPronto,
  onAviso,
  fatoresSoltos,
}: {
  onPronto: () => Promise<void>;
  onAviso: (s: string | null) => void;
  fatoresSoltos: Fator[];
}) {
  const [qr, setQr] = useState<{ id: string; svg: string; segredo: string } | null>(null);
  const [codigo, setCodigo] = useState("");
  const [indo, setIndo] = useState(false);

  async function comecar() {
    setIndo(true);
    onAviso(null);

    const supabase = clienteDoNavegador();

    /*
     * Tentativa anterior abandonada deixa um fator "unverified" para tras, e o
     * Supabase recusa o proximo por nome repetido. Limpar antes e o que faz o botao
     * continuar funcionando na segunda tentativa.
     */
    for (const f of fatoresSoltos.filter((x) => x.status !== "verified")) {
      await supabase.auth.mfa.unenroll({ factorId: f.id });
    }

    const { data, error } = await supabase.auth.mfa.enroll({
      factorType: "totp",
      friendlyName: "PhantomBoost",
    });

    setIndo(false);

    if (error || !data) {
      onAviso(`Nao consegui comecar: ${error?.message ?? "sem resposta"}`);
      return;
    }

    setQr({ id: data.id, svg: data.totp.qr_code, segredo: data.totp.secret });
  }

  async function confirmar() {
    if (!qr) return;

    setIndo(true);
    onAviso(null);

    const supabase = clienteDoNavegador();
    const desafio = await supabase.auth.mfa.challenge({ factorId: qr.id });

    if (desafio.error) {
      setIndo(false);
      onAviso(desafio.error.message);
      return;
    }

    const { error } = await supabase.auth.mfa.verify({
      factorId: qr.id,
      challengeId: desafio.data.id,
      code: codigo.replace(/\D/g, ""),
    });

    setIndo(false);

    if (error) {
      onAviso("Codigo incorreto ou vencido. Tente o proximo que o aplicativo mostrar.");
      return;
    }

    setQr(null);
    setCodigo("");
    await onPronto();
  }

  if (!qr) {
    return (
      <Botao onClick={comecar} disabled={indo}>
        {indo ? "Preparando..." : "Ligar verificacao em duas etapas"}
      </Botao>
    );
  }

  return (
    <div className="flex flex-col gap-4 rounded-xl border border-borda-suave bg-superficie-2 p-5 sm:flex-row sm:items-start">
      {/*
        O QR vem como SVG em data URI, pronto da biblioteca. Fundo branco porque
        leitor de codigo precisa de contraste - um QR claro sobre tela escura falha
        em metade dos celulares.
      */}
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img
        src={qr.svg}
        alt="Codigo QR da verificacao em duas etapas"
        className="size-40 shrink-0 rounded-lg bg-white p-2"
      />

      <div className="flex min-w-0 flex-1 flex-col gap-3">
        <div>
          <p className="text-sm font-medium">Leia com o aplicativo</p>
          <p className="mt-1 text-xs leading-relaxed text-texto-suave">
            Google Authenticator, Authy, 1Password. Se nao conseguir ler, digite este
            codigo no aplicativo:
          </p>
          <code className="mt-2 block overflow-x-auto rounded bg-superficie px-2.5 py-1.5 font-mono text-[11px] text-texto-suave">
            {qr.segredo}
          </code>
        </div>

        <div className="flex flex-wrap items-end gap-2">
          <label className="flex flex-col gap-1.5">
            <Rotulo>Codigo de seis digitos</Rotulo>
            <input
              value={codigo}
              onChange={(e) => setCodigo(e.target.value)}
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={6}
              placeholder="000000"
              className="w-28 rounded-lg border border-borda bg-superficie px-3 py-2 text-center font-mono text-sm tracking-widest"
            />
          </label>

          <Botao onClick={confirmar} disabled={indo || codigo.replace(/\D/g, "").length !== 6}>
            {indo ? "Conferindo..." : "Confirmar"}
          </Botao>
        </div>
      </div>
    </div>
  );
}

function Desligar({
  fatores,
  onPronto,
  onAviso,
}: {
  fatores: Fator[];
  onPronto: () => Promise<void>;
  onAviso: (s: string | null) => void;
}) {
  const [indo, setIndo] = useState(false);

  async function desligar() {
    setIndo(true);
    onAviso(null);

    const supabase = clienteDoNavegador();

    for (const f of fatores) {
      const { error } = await supabase.auth.mfa.unenroll({ factorId: f.id });

      if (error) {
        setIndo(false);
        onAviso(error.message);
        return;
      }
    }

    setIndo(false);
    await onPronto();
  }

  return (
    <div className="flex flex-wrap items-center justify-between gap-4">
      <p className="text-sm text-texto-suave">
        Ligada em {fatores.length} aplicativo{fatores.length === 1 ? "" : "s"}. Voce vai
        precisar do codigo toda vez que entrar.
      </p>

      <Botao aparencia="perigo" onClick={desligar} disabled={indo}>
        {indo ? "Desligando..." : "Desligar"}
      </Botao>
    </div>
  );
}
