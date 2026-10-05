"use server";

import { revalidatePath } from "next/cache";

import { exigirAdmin } from "@/lib/admin/acesso";
import { createClient } from "@supabase/supabase-js";

import {
  contarAlvoDoLote,
  criarLicenca,
  DIAS_MAXIMOS_EM_LOTE,
  editarUsuario,
  resetarHwid,
  estenderLicenca,
  mudarEstadoDaLicenca,
  mudarVagas,
  soltarMaquina,
  somarDiasEmLote,
  type AlvoDoLote,
} from "@/lib/admin/clientes";
import { publicar, remover } from "@/lib/admin/publicacao";
import { mudarStatus } from "@/lib/suporte/tickets";

/**
 * As acoes do painel de administracao.
 *
 * <p>Toda funcao daqui comeca com <code>exigirAdmin</code>, inclusive as que ja estao
 * atras de uma tela protegida. Uma acao de servidor e um endereco que o navegador
 * chama: a proteccao do layout cuida de quem <i>abre</i> a pagina, e nao de quem
 * <i>chama</i> a funcao. Confiar no layout aqui seria deixar qualquer pessoa suspender
 * licenca alheia com uma requisicao montada a mao.</p>
 */

/**
 * Cria a licenca de um cliente que pagou fora do site.
 *
 * Enquanto nao ha webhook de pagamento, e por aqui que uma venda vira acesso.
 */
export async function abrirLicenca(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const usuario = String(dados.get("usuario") ?? "");

  if (!usuario) {
    return;
  }

  await criarLicenca(eu.usuarioId, usuario, {
    plano: dados.get("plano") === "mensal" ? "mensal" : "anual",
    maxMaquinas: Number(dados.get("maquinas")),
    dias: Number(dados.get("dias")),
  });

  revalidarCliente(dados);
}

export async function suspenderLicenca(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("licenca") ?? "");

  if (id) {
    await mudarEstadoDaLicenca(eu.usuarioId, id, "suspensa");
    revalidarCliente(dados);
  }
}

export async function reativarLicenca(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("licenca") ?? "");

  if (id) {
    await mudarEstadoDaLicenca(eu.usuarioId, id, "ativa");
    revalidarCliente(dados);
  }
}

export async function estender(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("licenca") ?? "");
  const dias = Number(dados.get("dias"));

  if (id && Number.isFinite(dias)) {
    // O limite existe para proteger de erro de digitacao: um zero a mais em "30"
    // daria trinta anos de licenca de graca, e ninguem confere depois.
    await estenderLicenca(eu.usuarioId, id, Math.max(-3650, Math.min(3650, dias)));
    revalidarCliente(dados);
  }
}

export async function trocarVagas(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("licenca") ?? "");
  const vagas = Number(dados.get("vagas"));

  if (id && Number.isFinite(vagas)) {
    await mudarVagas(eu.usuarioId, id, vagas);
    revalidarCliente(dados);
  }
}

export async function soltarPeloAdmin(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("ativacao") ?? "");

  if (id) {
    await soltarMaquina(eu.usuarioId, id);
    revalidarCliente(dados);
  }
}

/**
 * Fecha ou reabre um chamado.
 *
 * <p>Passa <code>null</code> como dono: administrador mexe em qualquer chamado. E a
 * unica chamada do sistema que faz isso, e por isso esta logo depois de
 * <code>exigirAdmin</code>.</p>
 */
export async function mudarChamado(dados: FormData): Promise<void> {
  await exigirAdmin();

  const id = String(dados.get("ticket") ?? "");
  const novo = dados.get("status") === "resolvido" ? "resolvido" : "aberto";

  if (id) {
    await mudarStatus(id, novo, null);
    revalidatePath(`/admin/tickets/${id}`);
    revalidatePath("/admin/tickets");
    revalidatePath("/admin");
  }
}

/** Solta a maquina do cliente sem sair do chamado - o caso mais comum do suporte. */
export async function soltarDoChamado(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();

  const ativacao = String(dados.get("ativacao") ?? "");
  const ticket = String(dados.get("ticket") ?? "");

  if (ativacao) {
    await soltarMaquina(eu.usuarioId, ativacao);
    revalidatePath(`/admin/tickets/${ticket}`);
    revalidatePath("/admin/clientes");
  }
}

/**
 * Troca o e-mail de login no servico de autenticacao.
 *
 * <p>Fica aqui, e nao na camada de dados, porque e a unica coisa do painel que fala
 * com um servico externo - e porque a chave de servico nao deve circular por modulos
 * que so precisam do banco.</p>
 */
async function trocarLoginNoSupabase(authId: string, email: string): Promise<boolean> {
  const supabase = createClient(
    process.env.NEXT_PUBLIC_SUPABASE_URL!,
    process.env.SUPABASE_SERVICE_ROLE_KEY!,
    { auth: { autoRefreshToken: false, persistSession: false } },
  );

  const { error } = await supabase.auth.admin.updateUserById(authId, { email });

  return !error;
}

export type EstadoDaEdicao = { erro?: string; feito?: string } | undefined;

const RECADO_DA_EDICAO = {
  "sem-conta": "Essa conta nao existe mais.",
  email: "E-mail invalido.",
  nome: "O nome nao pode ficar em branco.",
  "ultimo-admin": "Voce nao pode tirar o proprio papel de administrador.",
  login: "O servico de login recusou o e-mail novo. Ele ja pode estar em uso.",
} as const;

export async function salvarUsuario(
  _anterior: EstadoDaEdicao,
  dados: FormData,
): Promise<EstadoDaEdicao> {
  const eu = await exigirAdmin();
  const usuario = String(dados.get("usuario") ?? "");

  if (!usuario) {
    return { erro: "Faltou dizer qual conta." };
  }

  const r = await editarUsuario(
    eu.usuarioId,
    usuario,
    {
      nome: String(dados.get("nome") ?? ""),
      email: String(dados.get("email") ?? ""),
      papel: dados.get("papel") === "admin" ? "admin" : "cliente",
    },
    trocarLoginNoSupabase,
  );

  if (!r.ok) {
    return { erro: RECADO_DA_EDICAO[r.motivo] };
  }

  revalidatePath(`/admin/clientes/${usuario}`);
  revalidatePath("/admin/clientes");

  return { feito: "Dados salvos." };
}

/** Limpa a impressao de hardware para o cliente autorizar a maquina nova. */
export async function resetarHardware(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const usuario = String(dados.get("usuario") ?? "");

  if (usuario) {
    await resetarHwid(eu.usuarioId, usuario);
    revalidarCliente(dados);

    const ticket = String(dados.get("ticket") ?? "");
    if (ticket) revalidatePath(`/admin/tickets/${ticket}`);
  }
}

// ------------------------------------------------------------------ em lote

export type EstadoDoLote =
  | { erro: string }
  /** O ensaio: o que vai acontecer e em quantas licencas, antes de acontecer. */
  | { confira: { dias: number; quais: AlvoDoLote["quais"]; desdeDias?: number; quantas: number } }
  | { feito: string }
  | undefined;

function loteDoFormulario(dados: FormData): { dias: number; alvo: AlvoDoLote } {
  const quais = String(dados.get("quais") ?? "");

  return {
    dias: Number(dados.get("dias")),
    alvo: {
      quais: quais === "todas" || quais === "vencidas" ? quais : "em-vigor",
      desdeDias: Number(dados.get("desdeDias")) || undefined,
    },
  };
}

/**
 * Soma dias em muitas licencas de uma vez, em duas etapas.
 *
 * <p>A primeira so conta e devolve o numero; a segunda escreve. Nao e cerimonia: o
 * painel inteiro foi feito sem janela de "tem certeza?" justamente porque toda acao
 * dele tem o oposto ali do lado - e esta nao tem. Errar o alvo aqui atinge a base de
 * clientes inteira e nao da para voltar, entao a protecao e ver o numero antes: quem
 * marcou "todas" querendo "em vigor" reconhece o engano em "2.431 licencas", nunca em
 * um radio marcado.</p>
 *
 * <p>O numero conferido e do instante em que se conferiu. Para o alvo
 * <code>vencidas</code> ele pode sair por uma ou duas entre a conferencia e o
 * confirmar - uma licenca venceu nesse meio-tempo. O registro grava o que a escrita
 * realmente tocou, e e esse o numero que vale.</p>
 */
export async function somarEmLote(
  _anterior: EstadoDoLote,
  dados: FormData,
): Promise<EstadoDoLote> {
  const eu = await exigirAdmin();
  const etapa = String(dados.get("etapa") ?? "conferir");

  // Voltar a editar custa uma ida ao servidor por um motivo pequeno e bom:
  // `useActionState` nao tem reset, e um botao que devolve `undefined` apaga a
  // conferencia sem um segundo estado no cliente para sair de sincronia com ela.
  if (etapa === "voltar") {
    return undefined;
  }

  const { dias, alvo } = loteDoFormulario(dados);

  if (!Number.isFinite(dias) || dias < 1 || dias > DIAS_MAXIMOS_EM_LOTE) {
    return { erro: `Diga de 1 a ${DIAS_MAXIMOS_EM_LOTE} dias. O lote so soma.` };
  }

  if (etapa !== "aplicar") {
    const quantas = await contarAlvoDoLote(alvo);

    if (quantas === null) {
      return { erro: "A janela de vencimento precisa ser de 1 a 365 dias." };
    }

    return { confira: { dias, quais: alvo.quais, desdeDias: alvo.desdeDias, quantas } };
  }

  const r = await somarDiasEmLote(eu.usuarioId, dias, alvo);

  if (!r.ok) {
    return { erro: "Nao entendi o pedido. Confira os dias e o alvo." };
  }

  revalidatePath("/admin/clientes");
  // O padrao da rota, e nao um endereco: o lote mexeu em fichas que nao da para
  // listar aqui, e sem isto cada uma mostraria a validade antiga ate cair sozinha.
  revalidatePath("/admin/clientes/[id]", "page");
  revalidatePath("/admin");
  revalidatePath("/admin/registro");

  if (r.resumo.licencas === 0) {
    return { feito: "Nenhuma licenca caiu nesse alvo. Nada mudou." };
  }

  const quantas = r.resumo.licencas;

  return {
    feito: `${r.resumo.dias} ${r.resumo.dias === 1 ? "dia" : "dias"} somados em ${quantas} ${
      quantas === 1 ? "licenca" : "licencas"
    }.`,
  };
}

export type EstadoDaPublicacao = { erros?: string[]; feito?: string } | undefined;

export async function publicarVersao(
  _anterior: EstadoDaPublicacao,
  dados: FormData,
): Promise<EstadoDaPublicacao> {
  const eu = await exigirAdmin();

  const r = await publicar(eu.usuarioId, {
    versao: String(dados.get("versao") ?? ""),
    canal: dados.get("canal") === "beta" ? "beta" : "estavel",
    arquivo: String(dados.get("arquivo") ?? ""),
    sha256: String(dados.get("sha256") ?? ""),
    tamanhoBytes: Number(dados.get("tamanhoBytes")),
    notas: String(dados.get("notas") ?? ""),
  });

  if (!r.ok) {
    return { erros: r.erros };
  }

  revalidatePath("/admin/versoes");
  // A area do cliente mostra a mesma tabela: sem isto, o cliente continuaria vendo a
  // versao antiga ate a proxima vez que o cache dele caisse sozinho.
  revalidatePath("/conta/download");
  revalidatePath("/conta/atualizacoes");
  revalidatePath("/conta");

  return { feito: r.versao };
}

export async function removerVersao(dados: FormData): Promise<void> {
  const eu = await exigirAdmin();
  const id = String(dados.get("versao") ?? "");

  if (id) {
    await remover(eu.usuarioId, id);
    revalidatePath("/admin/versoes");
    revalidatePath("/conta/download");
    revalidatePath("/conta/atualizacoes");
    revalidatePath("/conta");
  }
}

/** A ficha do cliente e a lista: as duas mostram o estado que acabou de mudar. */
function revalidarCliente(dados: FormData): void {
  const usuario = String(dados.get("usuario") ?? "");

  if (usuario) {
    revalidatePath(`/admin/clientes/${usuario}`);
  }

  revalidatePath("/admin/clientes");
  revalidatePath("/admin");
}
