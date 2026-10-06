import {
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeLista,
  EsqueletoDeNumeros,
} from "@/components/painel/esqueleto";

/**
 * A espera da area do cliente, para as oito telas dela.
 *
 * <p>Um arquivo so, e nao um por tela, por causa do que estava faltando: o limite de
 * carregamento. Sem ele o Next nao buscava nenhuma dessas rotas antes do clique - sao
 * todas dinamicas - e a troca comecava do zero com a tela antiga parada. Um unico
 * limite aqui resolve isso para /conta inteira.</p>
 *
 * <p>O preco de atender todas e o titulo: "Assinatura" e "Downloads" nao cabem no
 * mesmo arquivo, entao ele vai como bloco. Dar o titulo escrito a cada uma pede um
 * `loading.tsx` por pasta - ganho pequeno, oito arquivos quase iguais, e nada que nao
 * de para fazer depois tela por tela se incomodar.</p>
 *
 * <p>O desenho e o de /conta, a tela de entrada e a mais visitada: resumo em numeros e
 * uma pilha de cartoes. As irmas sao proximas o bastante para nao dar salto.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="sua conta">
      <EsqueletoDeCabecalho />

      <EsqueletoDeNumeros quantos={3} colunas="sm:grid-cols-3" />

      <EsqueletoDeLista itens={4} />
    </Carregando>
  );
}
