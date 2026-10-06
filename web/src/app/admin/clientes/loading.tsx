import {
  Bloco,
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeTabela,
} from "@/components/painel/esqueleto";

/**
 * A espera da lista de clientes.
 *
 * <p>A tela mais pesada do painel: tres consultas, uma delas com subconsulta de
 * maquinas por linha. E tambem a mais visitada, porque e por onde todo chamado passa.
 * Se um `loading.tsx` tinha que existir em algum lugar, era aqui.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="os clientes">
      <EsqueletoDeCabecalho titulo="Clientes" />

      {/*
        A busca entra como bloco, e nao como o campo de verdade.

        Um campo digitavel aqui aceitaria texto que o esqueleto perde ao ser
        substituido pela pagina - quem comecasse a digitar veria as letras sumirem.
        Melhor um bloco: ninguem tenta escrever num retangulo cinza.
      */}
      <div className="flex gap-2">
        <Bloco className="h-11 flex-1 rounded-lg" />
        <Bloco className="h-11 w-24 rounded-lg" />
      </div>

      <EsqueletoDeTabela
        colunas={["Cliente", "Licenca", "Plano", "Vale ate", "PCs", "Estado"]}
        linhas={8}
      />
    </Carregando>
  );
}
