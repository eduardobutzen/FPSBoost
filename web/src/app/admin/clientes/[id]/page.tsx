import Link from "next/link";
import { notFound } from "next/navigation";

import {
  abrirLicenca,
  estender,
  reativarLicenca,
  resetarHardware,
  soltarPeloAdmin,
  suspenderLicenca,
  trocarVagas,
} from "@/app/admin/acoes";
import { Icone } from "@/components/painel/icones";
import {
  Aviso,
  Botao,
  Cabecalho,
  Painel,
  Rotulo,
  Secao,
  Selo,
  SeloCobranca,
  dataEHora,
  dataLonga,
  haQuantoTempo,
} from "@/components/painel/pecas";
import { exigirAdmin } from "@/lib/admin/acesso";

import { EditarUsuario } from "./editar";
import { fichaDoCliente, type FichaDoCliente } from "@/lib/admin/clientes";
import { emDinheiro } from "@/lib/conta/pagamentos";

const PROVEDOR = { mercadopago: "Mercado Pago", paypal: "PayPal" } as const;

export default async function Cliente({ params }: PageProps<"/admin/clientes/[id]">) {
  const souEuId = (await exigirAdmin()).usuarioId;

  const { id } = await params;
  const ficha = await fichaDoCliente(id);

  if (!ficha) {
    notFound();
  }

  const { usuario, licenca, maquinas, cobrancas } = ficha;

  return (
    <div className="flex flex-col gap-6">
      <div>
        <Link
          href="/admin/clientes"
          className="inline-flex items-center gap-1.5 text-xs text-texto-suave transition-colors hover:text-texto"
        >
          <Icone nome="seta" className="size-3.5 rotate-180" />
          Clientes
        </Link>
      </div>

      <Cabecalho
        titulo={usuario.nome ?? usuario.email}
        sub={
          <>
            {usuario.email} · cliente desde {dataLonga(usuario.criadoEm)}
            {usuario.papel === "admin" ? " · administrador" : ""}
          </>
        }
      />

      <div className="flex flex-col gap-3">
        <Secao>Dados da conta</Secao>
        <EditarUsuario
          usuarioId={usuario.id}
          nome={usuario.nome ?? ""}
          email={usuario.email}
          papel={usuario.papel}
          souEu={usuario.id === souEuId}
        />
      </div>

      {licenca ? (
        <>
          <Licenca licenca={licenca} />
          <Acoes licenca={licenca} usuarioId={usuario.id} />
          <Maquinas maquinas={maquinas} maximo={licenca.maxMaquinas} usuarioId={usuario.id} />
        </>
      ) : (
        <SemLicenca usuarioId={usuario.id} />
      )}

      <Cobrancas cobrancas={cobrancas} />
    </div>
  );
}

/**
 * A conta existe e nao tem licenca.
 *
 * Enquanto o pagamento nao esta ligado, toda venda e manual - alguem paga no Pix e
 * alguem precisa transformar isso em acesso. Sem este formulario, o unico caminho
 * seria abrir o banco, e e assim que um cliente que pagou fica esperando.
 */
function SemLicenca({ usuarioId }: { usuarioId: string }) {
  return (
    <Painel destaque className="p-6">
      <Aviso tom="acento">
        Esta conta ainda nao tem licenca. E o estado normal de quem se cadastrou e nao
        comprou — e tambem o de quem pagou por fora e esta esperando voce liberar.
      </Aviso>

      <form action={abrirLicenca} className="mt-5 flex flex-wrap items-end gap-3">
        <input type="hidden" name="usuario" value={usuarioId} />

        <label className="flex flex-col gap-1.5">
          <Rotulo>Plano</Rotulo>
          <select
            name="plano"
            defaultValue="anual"
            className="rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2 text-sm"
          >
            <option value="anual">Anual</option>
            <option value="mensal">Mensal</option>
          </select>
        </label>

        <label className="flex flex-col gap-1.5">
          <Rotulo>Computadores</Rotulo>
          <input
            type="number"
            name="maquinas"
            defaultValue={2}
            min={1}
            max={20}
            className="w-24 rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2 text-sm"
          />
        </label>

        <label className="flex flex-col gap-1.5">
          <Rotulo>Dias de validade</Rotulo>
          <input
            type="number"
            name="dias"
            defaultValue={365}
            min={1}
            max={3650}
            className="w-28 rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2 text-sm"
          />
        </label>

        <Botao className="px-4 py-2 text-sm">Criar licenca</Botao>
      </form>

      <p className="mt-3 text-xs leading-relaxed text-texto-suave">
        O numero e sorteado na hora e a licenca ja nasce ativa. Para esticar o prazo de
        quem ja tem licenca, o caminho e somar dias — nao criar outra.
      </p>
    </Painel>
  );
}

type LicencaDaFicha = NonNullable<FichaDoCliente["licenca"]>;

function Licenca({ licenca }: { licenca: LicencaDaFicha }) {
  return (
    <Painel destaque={licenca.status !== "ativa"} className="p-6">
      <div className="flex flex-wrap items-start justify-between gap-6">
        <div>
          <Rotulo>Licenca</Rotulo>
          <div className="mt-1.5 flex flex-wrap items-center gap-2.5">
            <code className="font-mono text-lg">{licenca.numero}</code>
            {licenca.status === "ativa" ? (
              <Selo tom="bom">ativa</Selo>
            ) : licenca.status === "inadimplente" ? (
              <Selo tom="atencao">pagamento pendente</Selo>
            ) : (
              <Selo tom="critico">suspensa</Selo>
            )}
          </div>
          <p className="mt-2 text-sm capitalize text-texto-suave">
            Plano {licenca.plano} · {licenca.maxMaquinas} computadores · criada em{" "}
            {dataLonga(licenca.criadaEm)}
          </p>
        </div>

        <div className="text-right">
          <Rotulo>Vale ate</Rotulo>
          <p className="mt-1.5 font-medium">{dataLonga(licenca.validaAte)}</p>
          <p className="text-xs text-texto-suave">{licenca.vigente ? "em vigor" : "vencida"}</p>
        </div>
      </div>
    </Painel>
  );
}

/**
 * As acoes que mexem na licenca.
 *
 * <p>Cada uma e um formulario proprio, sem confirmacao em janela. A protecao contra
 * engano aqui nao e perguntar "tem certeza?" - que todo mundo clica no automatico -
 * e sim o rastro: toda acao fica no registro com autor, data e o valor anterior, e
 * qualquer uma delas tem o seu oposto na mesma tela.</p>
 */
function Acoes({ licenca, usuarioId }: { licenca: LicencaDaFicha; usuarioId: string }) {
  return (
    <div className="flex flex-col gap-3">
      <Secao>Acoes</Secao>

      <div className="grid gap-3 lg:grid-cols-3">
        <Painel className="flex flex-col gap-3 p-5">
          <div>
            <p className="text-sm font-medium">Estado</p>
            <p className="mt-1 text-xs leading-relaxed text-texto-suave">
              Suspender tira o acesso na proxima revalidacao do app, nao na hora.
            </p>
          </div>

          <div className="mt-auto flex gap-2">
            {licenca.status === "suspensa" ? (
              <form action={reativarLicenca}>
                <input type="hidden" name="licenca" value={licenca.id} />
                <input type="hidden" name="usuario" value={usuarioId} />
                <Botao className="px-3.5 py-2 text-xs">Reativar</Botao>
              </form>
            ) : (
              <form action={suspenderLicenca}>
                <input type="hidden" name="licenca" value={licenca.id} />
                <input type="hidden" name="usuario" value={usuarioId} />
                <Botao aparencia="perigo" className="px-3.5 py-2 text-xs">
                  Suspender
                </Botao>
              </form>
            )}
          </div>
        </Painel>

        <Painel className="flex flex-col gap-3 p-5">
          <div>
            <p className="text-sm font-medium">Validade</p>
            <p className="mt-1 text-xs leading-relaxed text-texto-suave">
              Soma a partir de hoje quando ja venceu. Numero negativo encurta.
            </p>
          </div>

          <form action={estender} className="mt-auto flex gap-2">
            <input type="hidden" name="licenca" value={licenca.id} />
            <input type="hidden" name="usuario" value={usuarioId} />
            <input
              type="number"
              name="dias"
              defaultValue={7}
              min={-3650}
              max={3650}
              aria-label="Dias a somar"
              className="w-20 rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2 text-xs"
            />
            <Botao aparencia="secundario" className="px-3.5 py-2 text-xs">
              Somar dias
            </Botao>
          </form>
        </Painel>

        <Painel className="flex flex-col gap-3 p-5">
          <div>
            <p className="text-sm font-medium">Computadores</p>
            <p className="mt-1 text-xs leading-relaxed text-texto-suave">
              Quantas maquinas esta licenca aceita ao mesmo tempo.
            </p>
          </div>

          <form action={trocarVagas} className="mt-auto flex gap-2">
            <input type="hidden" name="licenca" value={licenca.id} />
            <input type="hidden" name="usuario" value={usuarioId} />
            <input
              type="number"
              name="vagas"
              defaultValue={licenca.maxMaquinas}
              min={1}
              max={20}
              aria-label="Limite de computadores"
              className="w-20 rounded-lg border border-borda-suave bg-superficie-2 px-3 py-2 text-xs"
            />
            <Botao aparencia="secundario" className="px-3.5 py-2 text-xs">
              Salvar
            </Botao>
          </form>
        </Painel>
      </div>
    </div>
  );
}

function Maquinas({
  maquinas,
  maximo,
  usuarioId,
}: {
  maquinas: FichaDoCliente["maquinas"];
  maximo: number;
  usuarioId: string;
}) {
  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Secao>
          Computadores ({maquinas.length} de {maximo})
        </Secao>

        {/*
          O botao que o suporte mais usa. Solta todas de uma vez porque, com uma vaga
          por conta, escolher qual linha e a antiga e uma pergunta sem resposta para
          quem esta atendendo.
        */}
        <form action={resetarHardware}>
          <input type="hidden" name="usuario" value={usuarioId} />
          <Botao aparencia="secundario" className="px-3.5 py-2 text-xs">
            Resetar HWID
          </Botao>
        </form>
      </div>

      {maquinas.length === 0 ? (
        <Painel className="px-5 py-8 text-center text-sm text-texto-suave">
          Nenhum computador autorizado.
        </Painel>
      ) : (
        <Painel className="divide-y divide-borda-suave">
          {maquinas.map((m) => (
            <div key={m.id} className="flex flex-wrap items-center gap-4 px-5 py-4">
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium">
                  {m.apelido ?? "Computador sem apelido"}
                </p>
                <p className="mt-0.5 text-xs text-texto-suave">
                  Autorizado em {dataEHora(m.primeiroAcesso)} · visto{" "}
                  {haQuantoTempo(m.ultimoAcesso)}
                </p>
                <code className="mt-1 block font-mono text-[11px] text-texto-suave/60">
                  {m.impressaoDigital}
                </code>
              </div>

              <form action={soltarPeloAdmin}>
                <input type="hidden" name="ativacao" value={m.id} />
                <input type="hidden" name="usuario" value={usuarioId} />
                <Botao aparencia="perigo" className="px-3.5 py-2 text-xs">
                  Soltar
                </Botao>
              </form>
            </div>
          ))}
        </Painel>
      )}
    </div>
  );
}

function Cobrancas({ cobrancas }: { cobrancas: FichaDoCliente["cobrancas"] }) {
  return (
    <div className="flex flex-col gap-3">
      <Secao>Cobrancas</Secao>

      {cobrancas.length === 0 ? (
        <Painel className="px-5 py-8 text-center text-sm text-texto-suave">
          Nenhuma cobranca registrada para esta conta.
        </Painel>
      ) : (
        <Painel className="divide-y divide-borda-suave">
          {cobrancas.map((c) => (
            <div key={c.id} className="flex flex-wrap items-center gap-4 px-5 py-3.5">
              <span className="text-sm font-medium">{emDinheiro(c.valorCentavos, c.moeda)}</span>

              <span className="flex-1 text-xs text-texto-suave">
                {dataEHora(c.pagaEm ?? c.criadaEm)} · {PROVEDOR[c.provedor]}
              </span>

              <SeloCobranca status={c.status} />
            </div>
          ))}
        </Painel>
      )}
    </div>
  );
}
