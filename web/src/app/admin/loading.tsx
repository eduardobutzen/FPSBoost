import {
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeLista,
  EsqueletoDeNumeros,
  EsqueletoDeSecao,
} from "@/components/painel/esqueleto";

/**
 * A espera da visao geral.
 *
 * <p>Este arquivo vale para /admin e para qualquer tela de /admin que nao tenha o seu
 * proprio - e o limite mais proximo que o Next encontra subindo a arvore.</p>
 *
 * <p>O que o navegador ja tem desenhado quando isto aparece e a navbar e a trilha
 * lateral: eles moram no layout, que nao e refeito na troca de pagina. E por isso que
 * a troca passa a parecer imediata mesmo com o servidor levando o mesmo tempo - o
 * quadro fica, so o miolo pisca.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="a visao geral">
      <EsqueletoDeCabecalho titulo="Visao geral" />

      <EsqueletoDeNumeros quantos={4} />

      <EsqueletoDeSecao titulo="Precisa de olho">
        <EsqueletoDeLista itens={4} />
      </EsqueletoDeSecao>
    </Carregando>
  );
}
