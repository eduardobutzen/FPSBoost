import {
  Bloco,
  Carregando,
  EsqueletoDeCabecalho,
  EsqueletoDeSecao,
} from "@/components/painel/esqueleto";
import { Painel } from "@/components/painel/pecas";

/**
 * A espera da tela de versoes.
 *
 * <p>Os dois rotulos de secao vao escritos: "Publicar" e "Publicadas" sao fixos, e com
 * eles no lugar a tela ja diz o que faz antes de ter o que mostrar.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="as versoes">
      <EsqueletoDeCabecalho titulo="Versoes" />

      <EsqueletoDeSecao titulo="Publicar">
        <Painel className="flex flex-col gap-4 p-6">
          <div className="grid gap-4 sm:grid-cols-2">
            <Bloco className="h-16 rounded-lg" />
            <Bloco className="h-16 rounded-lg" />
          </div>

          <Bloco className="h-24 rounded-lg" />
          <Bloco className="h-10 w-36 rounded-lg" />
        </Painel>
      </EsqueletoDeSecao>

      <EsqueletoDeSecao titulo="Publicadas">
        <div className="flex flex-col gap-3">
          {[0, 1].map((i) => (
            <Painel key={i} className="p-5">
              <Bloco className="h-5 w-32" />
              <Bloco className="mt-2.5 h-3 w-64 max-w-full" />
              <Bloco className="mt-4 h-3 w-full" />
            </Painel>
          ))}
        </div>
      </EsqueletoDeSecao>
    </Carregando>
  );
}
