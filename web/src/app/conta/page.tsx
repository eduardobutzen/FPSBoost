import { redirect } from "next/navigation";

import { sair } from "@/app/entrar/acoes";
import { Aviso, Botao, BotaoLink, Cartao, Marca, Rotulo, Selo, Titulo, Vazio } from "@/components/base";
import { usuarioLogado } from "@/lib/auth/supabase";
import { carregarPainel, type LicencaNaConta, type MaquinaNaConta } from "@/lib/conta/dados";

import { soltarMaquina } from "./acoes";

export const metadata = { title: "Sua conta - PhantonBoost" };

export default async function Conta() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta");
  }

  const { licenca, versao } = await carregarPainel(eu.usuarioId);

  return (
    <div className="mx-auto flex w-full max-w-4xl flex-1 flex-col gap-8 px-6 py-8">
      <header className="flex items-center justify-between">
        <Marca href="/conta" />

        <form action={sair}>
          <Botao aparencia="secundario" className="px-3 py-1.5 text-xs">
            Sair
          </Botao>
        </form>
      </header>

      <Titulo sub={eu.email}>Sua conta</Titulo>

      {licenca ? (
        <>
          <Assinatura licenca={licenca} />
          <Download licenca={licenca} versao={versao} />
          <Maquinas licenca={licenca} />
        </>
      ) : (
        <Vazio acao={<BotaoLink href="/">Ver os planos</BotaoLink>}>
          Sua conta ainda nao tem uma assinatura. Depois de assinar, o download e a
          licenca aparecem aqui.
        </Vazio>
      )}
    </div>
  );
}

function Assinatura({ licenca }: { licenca: LicencaNaConta }) {
  const selo = {
    ativa: { tom: "bom" as const, texto: "ativa" },
    // "inadimplente" e palavra dura para quem so teve um cartao recusado. O app
    // continua funcionando nessa janela, e o texto precisa refletir isso.
    inadimplente: { tom: "atencao" as const, texto: "pagamento pendente" },
    suspensa: { tom: "critico" as const, texto: "cancelada" },
  }[licenca.status];

  return (
    <Cartao>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="flex flex-col gap-1.5">
          <Rotulo>Assinatura</Rotulo>
          <div className="flex items-center gap-2.5">
            <span className="text-lg font-semibold capitalize">{licenca.plano}</span>
            <Selo tom={selo.tom}>{selo.texto}</Selo>
          </div>
          <p className="text-sm text-texto-suave">
            {licenca.status === "suspensa" ? "Encerrada em " : "Renova em "}
            {licenca.validaAte.toLocaleDateString("pt-BR", {
              day: "2-digit",
              month: "long",
              year: "numeric",
            })}
          </p>
        </div>

        <div className="flex flex-col items-end gap-1.5">
          <Rotulo>Numero da licenca</Rotulo>
          <code className="font-mono text-sm text-texto-suave">{licenca.numero}</code>
          <span className="text-xs text-texto-suave/70">Cite no suporte</span>
        </div>
      </div>

      {licenca.status === "inadimplente" ? (
        <div className="mt-4">
          <Aviso>
            Nao conseguimos processar sua ultima cobranca. Estamos tentando de novo — o
            app continua funcionando enquanto isso.
          </Aviso>
        </div>
      ) : null}
    </Cartao>
  );
}

function Download({
  licenca,
  versao,
}: {
  licenca: LicencaNaConta;
  versao: { versao: string; publicadaEm: Date; notas: string | null; tamanhoBytes: number } | null;
}) {
  const bloqueado = licenca.status === "suspensa";

  return (
    <Cartao>
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-col gap-1">
          <Rotulo>Download</Rotulo>
          {versao ? (
            <>
              <span className="text-lg font-semibold">PhantonBoost {versao.versao}</span>
              <span className="text-sm text-texto-suave">
                {(versao.tamanhoBytes / 1024 / 1024).toFixed(0)} MB · publicada em{" "}
                {versao.publicadaEm.toLocaleDateString("pt-BR")}
              </span>
            </>
          ) : (
            <span className="text-sm text-texto-suave">
              Nenhuma versao publicada ainda.
            </span>
          )}
        </div>

        {/* O botao so aparece quando ha o que baixar - botao que nao faz nada e pior
            que botao ausente, porque o cliente clica e conclui que quebrou. */}
        {versao && !bloqueado ? (
          <Botao disabled title="O instalador entra na proxima fase">
            Baixar para Windows
          </Botao>
        ) : null}
      </div>

      {versao?.notas ? (
        <p className="mt-4 border-t border-borda-suave pt-4 text-sm text-texto-suave">
          {versao.notas}
        </p>
      ) : null}
    </Cartao>
  );
}

function Maquinas({ licenca }: { licenca: LicencaNaConta }) {
  const livres = licenca.maxMaquinas - licenca.maquinas.length;

  return (
    <section className="flex flex-col gap-3">
      <div className="flex items-baseline justify-between">
        <h2 className="text-lg font-semibold">Computadores</h2>
        <span className="text-sm text-texto-suave">
          {licenca.maquinas.length} de {licenca.maxMaquinas} em uso
        </span>
      </div>

      {licenca.maquinas.length === 0 ? (
        <Vazio>
          Nenhum computador autorizado ainda. Abra o PhantonBoost e clique em
          &ldquo;Entrar e autorizar&rdquo;.
        </Vazio>
      ) : (
        <ul className="flex flex-col gap-2">
          {licenca.maquinas.map((m) => (
            <Maquina key={m.id} maquina={m} />
          ))}
        </ul>
      )}

      <p className="text-sm text-texto-suave">
        {livres > 0
          ? `Voce ainda pode autorizar ${livres} computador(es).`
          : "Limite atingido. Solte um computador para autorizar outro."}
      </p>
    </section>
  );
}

function Maquina({ maquina }: { maquina: MaquinaNaConta }) {
  return (
    <li className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-borda-suave bg-superficie px-5 py-4">
      <div className="flex flex-col gap-0.5">
        <span className="font-medium">{maquina.apelido ?? "Computador sem nome"}</span>
        <span className="text-xs text-texto-suave">
          Ultimo acesso em {maquina.ultimoAcesso.toLocaleDateString("pt-BR")} ·{" "}
          {/* Os primeiros caracteres bastam para o cliente distinguir duas maquinas,
              e nao expoem a identificacao inteira numa tela que pode ser compartilhada. */}
          <code className="font-mono">{maquina.impressaoDigital.slice(0, 8)}</code>
        </span>
      </div>

      <form action={soltarMaquina}>
        <input type="hidden" name="ativacao" value={maquina.id} />
        <Botao aparencia="perigo" className="px-3 py-1.5 text-xs">
          Soltar
        </Botao>
      </form>
    </li>
  );
}
