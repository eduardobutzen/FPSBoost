import {
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeLista,
} from "@/components/painel/esqueleto";

/** A espera do registro de acoes. */
export default function Carregar() {
  return (
    <Carregando oQue="o registro">
      <EsqueletoDeCabecalho titulo="Registro" />
      <EsqueletoDeLista itens={10} />
    </Carregando>
  );
}
