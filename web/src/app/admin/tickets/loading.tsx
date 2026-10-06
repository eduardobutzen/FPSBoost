import {
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeLista,
} from "@/components/painel/esqueleto";

/**
 * A espera dos chamados - e, por heranca, a de um chamado aberto.
 *
 * <p>A conversa de dentro tambem e uma pilha de cartoes, so com alturas diferentes.
 * Um esqueleto proprio para ela ganharia pouco: a fila e o lugar de onde se entra, e
 * e a que carrega a consulta mais lenta das duas.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="os chamados">
      <EsqueletoDeCabecalho titulo="Chamados" />
      <EsqueletoDeLista itens={6} />
    </Carregando>
  );
}
