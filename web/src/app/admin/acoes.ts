"use server";

import { revalidatePath } from "next/cache";

import { exigirAdmin } from "@/lib/admin/acesso";
import { createClient } from "@supabase/supabase-js";

import {
  criarLicenca,
  editarUsuario,
  resetarHwid,
  estenderLicenca,
  mudarEstadoDaLicenca,
  mudarVagas,
  soltarMaquina,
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
