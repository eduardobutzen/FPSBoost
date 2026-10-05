"use client";

import { useActionState, useState } from "react";

import { somarEmLote, type EstadoDoLote } from "@/app/admin/acoes";
import { Icone } from "@/components/painel/icones";
import { Aviso, Botao, Painel, Rotulo, Secao } from "@/components/painel/pecas";

/**
 * Dias para muita gente de uma vez.
 *
 * <p>Nasceu de um caso que vai acontecer: algo nosso cai - o servidor de licenca, o
 * download, a revalidacao - e um numero de clientes fica sem o que pagou por um ou
 * dois dias. A resposta decente e devolver os dias, e de um em um por quinhentas
 * contas isso nao e trabalho: e a desistencia de compensar. O cliente percebe.</p>
 *
 * <p>Fica atras de um botao em vez de aberto na tela porque e a acao mais pesada do
 * painel, e a unica sem desfazer. Um campo de "dias" sempre visivel no topo da lista
 * de clientes e um campo que uma hora recebe um numero sem querer.</p>
 */

type Quais = "em-vigor" | "todas" | "vencidas";

const COMO_SE_CHAMA: Record<Quais, string> = {
  "em-vigor": "em vigor",
  todas: "no total, vencidas inclusive",
  vencidas: "vencidas na janela",
};

export function DiasEmLote({
  emVigor,
  todas,
  diasMaximos,
  janelaMaxima,
}: {
  /** Contados no servidor, para o alvo mostrar o tamanho antes de alguem escolher. */
  emVigor: number;
  todas: number;
  diasMaximos: number;
  janelaMaxima: number;
}) {
  const [aberto, setAberto] = useState(false);

  /*
    Os campos moram aqui, e nao na etapa de escolha.

    A confirmacao substitui o formulario na tela - e preciso, senao trocar "3" por
    "300" depois de conferir aplicaria trezentos com a tela dizendo tres. Mas isso
    desmonta os campos, e com o estado dentro deles "Voltar" devolveria o formulario
    em branco, obrigando a escolher tudo de novo por ter querido reler.
  */
  const [dias, setDias] = useState(3);
  const [quais, setQuais] = useState<Quais>("em-vigor");
  const [janela, setJanela] = useState(7);

  const [estado, acao, enviando] = useActionState<EstadoDoLote, FormData>(
    somarEmLote,
    undefined,
  );

  if (!aberto) {
    return (
      <Botao
        type="button"
        aparencia="secundario"
        onClick={() => setAberto(true)}
        className="px-4 py-2.5 text-sm"
      >
        <Icone nome="calendario" className="size-4" />
        Dar dias em lote
      </Botao>
    );
  }

  const confira = estado && "confira" in estado ? estado.confira : null;

  return (
    <Painel destaque className="w-full p-5">
      <div className="flex items-start justify-between gap-4">
        <Secao>Dar dias em lote</Secao>

        <button
          type="button"
          onClick={() => setAberto(false)}
          className="-mt-1 text-xs text-texto-suave transition-colors hover:text-texto"
        >
          Fechar
        </button>
      </div>

      <form action={acao} className="mt-4 flex max-w-xl flex-col gap-4">
        {estado && "erro" in estado ? (
          <div className="rounded-lg border border-critico/30 bg-critico/10 px-4 py-3 text-sm">
            {estado.erro}
          </div>
        ) : null}

        {estado && "feito" in estado ? (
          <div className="rounded-lg border border-bom/30 bg-bom/10 px-4 py-3 text-sm">
            {estado.feito}
          </div>
        ) : null}

        {confira ? (
          <Confirmacao confira={confira} enviando={enviando} />
        ) : (
          <Escolha
            dias={dias}
            onDias={setDias}
            quais={quais}
            onQuais={setQuais}
            janela={janela}
            onJanela={setJanela}
            emVigor={emVigor}
            todas={todas}
            diasMaximos={diasMaximos}
            janelaMaxima={janelaMaxima}
            enviando={enviando}
          />
        )}
      </form>
    </Painel>
  );
}

/**
 * A etapa de escolher: quantos dias e para quem.
 *
 * <p>Os tres alvos nao sao variacoes do mesmo: cada um responde a uma pergunta
 * diferente do atendimento. "Em vigor" e a falha de hoje, que atingiu quem tem acesso
 * agora. "Todas" e a correcao de algo antigo, que tambem deve alcancar quem ja venceu.
 * "Vencidas na janela" e o unico que nao e sobre justica e sim sobre resgate: quem
 * venceu na semana da falha talvez nao tenha renovado por causa dela.</p>
 */
function Escolha({
  dias,
  onDias,
  quais,
  onQuais,
  janela,
  onJanela,
  emVigor,
  todas,
  diasMaximos,
  janelaMaxima,
  enviando,
}: {
  dias: number;
  onDias: (n: number) => void;
  quais: Quais;
  onQuais: (q: Quais) => void;
  janela: number;
  onJanela: (n: number) => void;
  emVigor: number;
  todas: number;
  diasMaximos: number;
  janelaMaxima: number;
  enviando: boolean;
}) {
  return (
    <>
      <Aviso tom="acento">
        So soma, e no maximo {diasMaximos} dias. Licenca suspensa nunca entra: dias a
        mais nao devolvem acesso a quem cancelou ou pediu estorno.
      </Aviso>

      <label className="flex max-w-44 flex-col gap-1.5">
        <Rotulo>Dias a somar</Rotulo>
        <input
          type="number"
          name="dias"
          value={dias}
          onChange={(e) => onDias(Number(e.target.value))}
          min={1}
          max={diasMaximos}
          required
          className="rounded-lg border border-borda-suave bg-superficie-2 px-3.5 py-2.5 text-sm"
        />
      </label>

      <div className="flex flex-col gap-2">
        <Rotulo>Para quem</Rotulo>

        <Alvo
          valor="em-vigor"
          marcado={quais === "em-vigor"}
          onMarcar={onQuais}
          titulo="Quem tem licenca valendo"
          nota={`${emVigor} ${emVigor === 1 ? "licenca" : "licencas"} em vigor agora.`}
        />

        <Alvo
          valor="todas"
          marcado={quais === "todas"}
          onMarcar={onQuais}
          titulo="Todas as licencas"
          nota={`${todas} no total, vencidas inclusive. Conta que nunca comprou nao entra.`}
        />

        <Alvo
          valor="vencidas"
          marcado={quais === "vencidas"}
          onMarcar={onQuais}
          titulo="Quem tinha licenca ha pouco"
          nota="Venceu, mas dentro da janela abaixo. Alcanca quem talvez tenha desistido na falha."
        >
          <span className="mt-2.5 flex items-center gap-2 text-xs text-texto-suave">
            Venceu ha no maximo
            <input
              type="number"
              name="desdeDias"
              value={janela}
              onChange={(e) => onJanela(Number(e.target.value))}
              min={1}
              max={janelaMaxima}
              disabled={quais !== "vencidas"}
              aria-label="Janela de vencimento, em dias"
              className="w-20 rounded-lg border border-borda-suave bg-superficie-2 px-2.5 py-1.5 text-xs disabled:opacity-40"
            />
            dias
          </span>
        </Alvo>
      </div>

      <div>
        {/*
          "Conferir" e nao "Aplicar": a etapa que escreve vem depois, com o numero de
          licencas na frente. E a unica protecao que esta acao tem - o painel inteiro
          dispensa "tem certeza?" porque toda acao dele tem o oposto ali do lado, e
          esta nao tem.
        */}
        <Botao type="submit" name="etapa" value="conferir" disabled={enviando}>
          {enviando ? "Conferindo..." : "Conferir quantas"}
        </Botao>
      </div>
    </>
  );
}

function Alvo({
  valor,
  marcado,
  onMarcar,
  titulo,
  nota,
  children,
}: {
  valor: Quais;
  marcado: boolean;
  onMarcar: (q: Quais) => void;
  titulo: string;
  nota: string;
  children?: React.ReactNode;
}) {
  return (
    <label
      className={`flex cursor-pointer gap-3 rounded-lg border px-3.5 py-3 transition-colors ${
        marcado ? "border-acento/40 bg-acento-tenue" : "border-borda-suave hover:bg-superficie-2"
      }`}
    >
      <input
        type="radio"
        name="quais"
        value={valor}
        checked={marcado}
        onChange={() => onMarcar(valor)}
        className="mt-1 size-3.5 shrink-0 accent-acento"
      />

      <span className="min-w-0">
        <span className="block text-sm font-medium">{titulo}</span>
        <span className="mt-0.5 block text-xs leading-relaxed text-texto-suave">{nota}</span>
        {children}
      </span>
    </label>
  );
}

/**
 * A etapa de confirmar.
 *
 * <p>Os valores conferidos viram campos escondidos e os de edicao saem da tela. E o
 * que garante que o que se aplica e o que se leu: formulario que continua editavel
 * durante a confirmacao aceita trocar "3" por "300" com o aviso na tela ainda dizendo
 * tres.</p>
 *
 * <p>O numero de licencas e do instante da conferencia. Para o alvo das vencidas ele
 * pode sair por uma ou duas se demorar a confirmar - uma licenca venceu no meio. O
 * registro grava o que a escrita realmente tocou, e e esse o numero que vale.</p>
 */
function Confirmacao({
  confira,
  enviando,
}: {
  confira: { dias: number; quais: Quais; desdeDias?: number; quantas: number };
  enviando: boolean;
}) {
  return (
    <>
      <input type="hidden" name="dias" value={confira.dias} />
      <input type="hidden" name="quais" value={confira.quais} />
      {confira.desdeDias ? (
        <input type="hidden" name="desdeDias" value={confira.desdeDias} />
      ) : null}

      {confira.quantas === 0 ? (
        <Aviso>
          Nenhuma licenca cai nesse alvo agora. Aplicar nao faria nada — volte e
          confira o alvo ou a janela.
        </Aviso>
      ) : (
        <Aviso tom="critico">
          Vai somar <b>{confira.dias}</b> {confira.dias === 1 ? "dia" : "dias"} em{" "}
          <b>
            {confira.quantas} {confira.quantas === 1 ? "licenca" : "licencas"}
          </b>{" "}
          {COMO_SE_CHAMA[confira.quais]}
          {confira.quais === "vencidas" ? ` de ${confira.desdeDias} dias` : ""}. Nao tem
          desfazer: para voltar atras seria preciso tirar os dias de cada uma na mao.
        </Aviso>
      )}

      <div className="flex flex-wrap gap-2">
        <Botao
          type="submit"
          name="etapa"
          value="aplicar"
          disabled={enviando || confira.quantas === 0}
        >
          {enviando ? "Somando..." : `Confirmar em ${confira.quantas}`}
        </Botao>

        <Botao
          type="submit"
          name="etapa"
          value="voltar"
          aparencia="secundario"
          disabled={enviando}
        >
          Voltar
        </Botao>
      </div>
    </>
  );
}
