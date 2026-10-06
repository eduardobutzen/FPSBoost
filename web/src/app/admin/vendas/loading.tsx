import {
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeTabela,
} from "@/components/painel/esqueleto";

/** A espera das vendas. Os filtros do topo nao dependem de consulta: vao escritos. */
export default function Carregar() {
  return (
    <Carregando oQue="as vendas">
      <EsqueletoDeCabecalho titulo="Vendas" />

      <div className="flex flex-wrap gap-1.5">
        {["Todas", "Aprovadas", "Pendentes", "Recusadas", "Estornadas"].map((f) => (
          <span key={f} className="rounded-lg px-3 py-1.5 text-sm text-texto-suave/50">
            {f}
          </span>
        ))}
      </div>

      <EsqueletoDeTabela
        colunas={["Cliente", "Valor", "Provedor", "Data", "Status"]}
        linhas={8}
      />
    </Carregando>
  );
}
