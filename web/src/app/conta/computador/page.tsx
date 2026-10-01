import { redirect } from "next/navigation";

import { Icone } from "@/components/painel/icones";
import {
  Aviso,
  BotaoLink,
  Cabecalho,
  Painel,
  Rotulo,
  Selo,
  Vazio,
  dataLonga,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { usuarioLogado } from "@/lib/auth/supabase";
import { licencaAtual, maquinasDaConta } from "@/lib/conta/dados";

export const metadata = { title: "Meu computador - PhantomBoost" };

export default async function Computador() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/computador");
  }

  const [licenca, maquinas] = await Promise.all([
    licencaAtual(eu.usuarioId),
    maquinasDaConta(eu.usuarioId),
  ]);

  if (!licenca) {
    return (
      <div className="flex flex-col gap-6">
        <Cabecalho titulo="Meu computador" />
        <Vazio
          icone="chave"
          titulo="Nada para mostrar ainda"
          acao={<BotaoLink href="/#planos">Ver os planos</BotaoLink>}
        >
          O computador autorizado aparece aqui depois que voce assinar.
        </Vazio>
      </div>
    );
  }

  const varios = licenca.maxMaquinas > 1;

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho
        titulo={varios ? "Meus computadores" : "Meu computador"}
        sub={
          varios
            ? `Sua licenca permite ${licenca.maxMaquinas} computadores.`
            : "Sua licenca vale para um computador por vez."
        }
      />

      {maquinas.length === 0 ? (
        <Vazio icone="computadores" titulo="Nenhum computador autorizado">
          Abra o PhantomBoost no seu PC e clique em autorizar. Ele abre o navegador,
          voce confirma aqui, e a maquina aparece nesta tela.
        </Vazio>
      ) : (
        <div className="flex flex-col gap-3">
          {maquinas.map((m) => (
            <Painel key={m.id} className="p-6">
              <div className="flex flex-wrap items-start gap-4">
                <span className="grid size-11 shrink-0 place-items-center rounded-xl bg-acento-tenue text-acento">
                  <Icone nome="computadores" className="size-5" />
                </span>

                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <p className="truncate font-medium">
                      {m.apelido ?? "Computador sem apelido"}
                    </p>
                    {m.emUso ? <Selo tom="bom">em uso</Selo> : <Selo>parado</Selo>}
                  </div>

                  <p className="mt-1 text-sm text-texto-suave">
                    Autorizado em {dataLonga(m.primeiroAcesso)} · visto{" "}
                    <span title={m.ultimoAcesso.toLocaleString("pt-BR")}>
                      {haQuantoTempo(m.ultimoAcesso)}
                    </span>
                  </p>
                </div>
              </div>

              {/*
                A impressao de hardware aparece inteira, e nao abreviada como antes:
                agora ela e o que o cliente cita no chamado quando troca de peca, e
                metade dela nao serve para conferir nada.
              */}
              <div className="mt-5 border-t border-borda-suave pt-4">
                <Rotulo>Impressao de hardware</Rotulo>
                <code className="mt-1.5 block overflow-x-auto rounded-lg bg-superficie-2 px-3 py-2 font-mono text-[11px] text-texto-suave">
                  {m.impressaoDigital}
                </code>
                <p className="mt-2 text-xs leading-relaxed text-texto-suave">
                  Calculada a partir do identificador do Windows e do disco do sistema.
                  Nao e numero de serie, nao sai do seu PC em claro e nao serve para
                  identificar voce fora daqui.
                </p>
              </div>
            </Painel>
          ))}
        </div>
      )}

      {/*
        Nao ha botao de soltar. E decisao de produto, nao esquecimento: com uma
        maquina por conta, um botao de liberar sozinho transforma a licenca em passe
        livre - duas pessoas se revezando num mesmo acesso. Por isso o caminho e o
        chamado, onde da para ver que a troca e real.
      */}
      <Aviso tom="acento">
        <strong>Trocou de peca ou de computador?</strong> A impressao de hardware muda
        quando voce troca placa-mae, disco do sistema ou reinstala o Windows — e o
        painel para de abrir. Abra um chamado contando o que mudou e liberamos a
        maquina nova. Costuma ser no mesmo dia.
      </Aviso>

      <BotaoLink href="/conta/suporte" aparencia="secundario" className="self-start">
        Abrir um chamado
        <Icone nome="seta" className="size-4" />
      </BotaoLink>
    </div>
  );
}
