import {
  Bloco,
  Carregando,
  EsqueletoDeLista,
  EsqueletoDeSecao,
} from "@/components/painel/esqueleto";
import { Icone } from "@/components/painel/icones";
import { Painel } from "@/components/painel/pecas";

/**
 * A espera da ficha de um cliente.
 *
 * <p>Aqui o titulo nao pode ser escrito: ele e o nome da pessoa, que so o banco sabe.
 * E a unica tela do painel em que o cabecalho inteiro vira bloco.</p>
 *
 * <p>O link de volta para a lista, ao contrario, aparece pronto. Nao depende de nada,
 * e e justamente o que alguem quer quando percebeu que clicou na linha errada - fazer
 * essa pessoa esperar a ficha carregar para poder voltar seria o contrario do que este
 * arquivo existe para resolver.</p>
 */
export default function Carregar() {
  return (
    <Carregando oQue="a ficha do cliente">
      <div>
        <span className="inline-flex items-center gap-1.5 text-xs text-texto-suave">
          <Icone nome="seta" className="size-3.5 rotate-180" />
          Clientes
        </span>
      </div>

      <div className="flex flex-col gap-2.5">
        <Bloco className="h-9 w-64 max-w-full rounded-lg" />
        <Bloco className="h-4 w-80 max-w-full" />
      </div>

      <EsqueletoDeSecao titulo="Dados da conta">
        <Painel className="flex flex-col gap-4 p-6">
          <div className="grid gap-4 sm:grid-cols-2">
            <Bloco className="h-16 rounded-lg" />
            <Bloco className="h-16 rounded-lg" />
          </div>

          <Bloco className="h-16 max-w-xs rounded-lg" />
          <Bloco className="h-10 w-32 rounded-lg" />
        </Painel>
      </EsqueletoDeSecao>

      <Painel className="flex flex-wrap items-start justify-between gap-6 p-6">
        <div>
          <Bloco className="h-3 w-16" />
          <Bloco className="mt-2 h-6 w-48 max-w-full rounded-md" />
          <Bloco className="mt-3 h-4 w-64 max-w-full" />
        </div>

        <div className="flex flex-col items-end gap-2">
          <Bloco className="h-3 w-16" />
          <Bloco className="h-5 w-32" />
        </div>
      </Painel>

      <EsqueletoDeSecao titulo="Acoes">
        <div className="grid gap-3 lg:grid-cols-3">
          {[0, 1, 2].map((i) => (
            <Painel key={i} className="flex flex-col gap-3 p-5">
              <Bloco className="h-4 w-24" />
              <Bloco className="h-8 w-full" />
              <Bloco className="mt-auto h-9 w-28 rounded-lg" />
            </Painel>
          ))}
        </div>
      </EsqueletoDeSecao>

      <EsqueletoDeSecao titulo="Computadores">
        <EsqueletoDeLista itens={2} />
      </EsqueletoDeSecao>
    </Carregando>
  );
}
