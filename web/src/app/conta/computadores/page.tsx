import { redirect } from "next/navigation";

import { soltarMaquina } from "@/app/conta/acoes";
import { Icone } from "@/components/painel/icones";
import {
  Aviso,
  Botao,
  BotaoLink,
  Cabecalho,
  Painel,
  Selo,
  Vazio,
  dataCurta,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { licencaAtual, maquinasDaConta, type MaquinaNaConta } from "@/lib/conta/dados";

export const metadata = { title: "Computadores - PhantonBoost" };

export default async function Computadores() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/computadores");
  }

  const [licenca, maquinas] = await Promise.all([
    licencaAtual(eu.usuarioId),
    maquinasDaConta(eu.usuarioId),
  ]);

  if (!licenca) {
    return (
      <div className="flex flex-col gap-6">
        <Cabecalho titulo="Computadores" />
        <Vazio
          icone="chave"
          titulo="Nada para mostrar ainda"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          Os computadores autorizados aparecem aqui depois que voce assinar.
        </Vazio>
      </div>
    );
  }

  const livres = licenca.maxMaquinas - maquinas.length;

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo="Computadores"
        sub={`${maquinas.length} de ${licenca.maxMaquinas} vagas em uso na licenca ${licenca.numero}.`}
      />

      <Vagas usadas={maquinas.length} maximo={licenca.maxMaquinas} />

      {livres <= 0 ? (
        <Aviso>
          Todas as vagas estao ocupadas. Para autorizar outro computador, solte um da
          lista — a vaga libera na hora e voce nao precisa falar com o suporte.
        </Aviso>
      ) : null}

      {maquinas.length === 0 ? (
        <Vazio icone="computadores" titulo="Nenhum computador autorizado">
          Abra o PhantonBoost no seu PC e clique em autorizar. Ele abre o navegador,
          voce confirma aqui, e a maquina aparece nesta lista.
        </Vazio>
      ) : (
        <div className="flex flex-col gap-3">
          {maquinas.map((m) => (
            <Maquina key={m.id} maquina={m} />
          ))}
        </div>
      )}

      <p className="text-sm leading-relaxed text-texto-suave">
        Soltar um computador apaga a credencial que ele guardou: na proxima vez que o
        painel abrir naquela maquina, ele vai pedir autorizacao de novo. Isso e o que
        resolve formatacao e troca de PC sem falar com ninguem.
      </p>
    </div>
  );
}

/**
 * As vagas desenhadas, nao so contadas.
 *
 * "2 de 3" obriga a pessoa a fazer a conta. Tres quadrados, um apagado, respondem a
 * pergunta - cabe outro? - antes de ela ser formulada.
 */
function Vagas({ usadas, maximo }: { usadas: number; maximo: number }) {
  return (
    <Painel className="flex flex-wrap items-center justify-between gap-4 p-5">
      <div className="flex items-center gap-3">
        <div className="flex gap-1.5">
          {Array.from({ length: maximo }, (_, i) => (
            <span
              key={i}
              className={`h-8 w-5 rounded ${i < usadas ? "bg-acento" : "bg-superficie-2 ring-1 ring-borda ring-inset"}`}
            />
          ))}
        </div>

        <div>
          <p className="text-sm font-medium">
            {usadas} de {maximo} vagas
          </p>
          <p className="text-xs text-texto-suave">
            {maximo - usadas > 0
              ? `${maximo - usadas} livre(s) para autorizar`
              : "Nenhuma vaga livre"}
          </p>
        </div>
      </div>

      <BotaoLink href="/conta/download" aparencia="secundario" className="px-3.5 py-2 text-xs">
        <Icone nome="download" className="size-3.5" />
        Autorizar outro PC
      </BotaoLink>
    </Painel>
  );
}

function Maquina({ maquina }: { maquina: MaquinaNaConta }) {
  return (
    <Painel className="flex flex-wrap items-center gap-4 p-5">
      <span className="grid size-10 shrink-0 place-items-center rounded-lg bg-superficie-2 text-texto-suave">
        <Icone nome="computadores" className="size-[18px]" />
      </span>

      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <p className="truncate font-medium">{maquina.apelido ?? "Computador sem apelido"}</p>
          {maquina.emUso ? <Selo tom="bom">em uso</Selo> : <Selo>parado</Selo>}
        </div>

        <p className="mt-1 text-xs text-texto-suave">
          Autorizado em {dataCurta(maquina.primeiroAcesso)} · visto{" "}
          <span title={maquina.ultimoAcesso.toLocaleString("pt-BR")}>
            {haQuantoTempo(maquina.ultimoAcesso)}
          </span>
        </p>

        {/*
          A impressao digital abreviada. Ela e um hash dos identificadores da maquina,
          nunca os identificadores em si - e aparece aqui porque duas maquinas com o
          mesmo apelido precisam ser distinguiveis de algum jeito.
        */}
        <code
          className="mt-1.5 block font-mono text-[11px] text-texto-suave/60"
          title={maquina.impressaoDigital}
        >
          {maquina.impressaoDigital.slice(0, 20)}…
        </code>
      </div>

      <form action={soltarMaquina} className="shrink-0">
        <input type="hidden" name="ativacao" value={maquina.id} />
        <Botao aparencia="perigo" className="px-3.5 py-2 text-xs">
          Soltar
        </Botao>
      </form>
    </Painel>
  );
}
