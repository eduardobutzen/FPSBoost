import { createServerClient } from "@supabase/ssr";
import { cookies } from "next/headers";
import { cache } from "react";
import { eq } from "drizzle-orm";

import { db, usuarios } from "@/lib/db";

/**
 * Autenticacao pelo Supabase Auth.
 *
 * O login mora la; aqui mora o que e do produto. A ponte entre os dois e o
 * <code>authId</code> da tabela `usuarios`, e nao uma chave estrangeira entre
 * esquemas: assim a migracao nao depende do esquema interno do Supabase e o vinculo
 * continua valendo se a autenticacao um dia mudar de lugar.
 */

/**
 * Falha dizendo o que falta, em vez de um 500 mudo.
 *
 * Variavel de ambiente ausente e o erro mais comum de primeira publicacao, e o padrao
 * - passar undefined adiante e explodir la dentro - produz um rastro que nao aponta
 * para a causa. Esta mensagem aparece no log da funcao e resolve o diagnostico em
 * segundos.
 */
function exigir(nome: string): string {
  const valor = process.env[nome];

  if (!valor) {
    throw new Error(
      `${nome} nao definida. Na Vercel: Settings > Environment Variables. ` +
        "Localmente: copie .env.example para .env.local.",
    );
  }

  return valor;
}

export async function clienteDoServidor() {
  const jar = await cookies();

  return createServerClient(
    exigir("NEXT_PUBLIC_SUPABASE_URL"),
    exigir("NEXT_PUBLIC_SUPABASE_ANON_KEY"),
    {
      cookies: {
        getAll: () => jar.getAll(),
        setAll: (novos) => {
          try {
            for (const { name, value, options } of novos) {
              jar.set(name, value, options);
            }
          } catch {
            // Componente de servidor nao pode escrever cookie. Quem grava o cookie
            // renovado e o proxy (src/proxy.ts); aqui a falha e esperada.
          }
        },
      },
    },
  );
}

export interface Logado {
  usuarioId: string;
  email: string;
  nome: string | null;
  /** Endereco publico da foto, ou nulo enquanto a pessoa nao escolheu uma. */
  avatarUrl: string | null;
  /**
   * Vem da coluna `papel` da tabela `usuarios`, nunca do token de autenticacao.
   *
   * Papel guardado no token so muda quando o cliente entra de novo: tirar o acesso de
   * um administrador levaria horas para valer. Aqui a leitura e do banco, entao
   * rebaixar alguem vale na proxima requisicao.
   */
  papel: "cliente" | "admin";
}

/**
 * Quem esta logado, ja espelhado na tabela do produto.
 *
 * <p>Espelha na primeira visita em vez de depender de gatilho no banco: gatilho em
 * esquema de terceiro e coisa que some numa atualizacao do Supabase sem ninguem
 * perceber, e o sintoma seria cliente pagante sem linha em `usuarios`.</p>
 *
 * <p>Embrulhado em <code>cache</code> porque o layout e a pagina do painel chamam os
 * dois na mesma requisicao. Sem isso seriam duas idas ao servidor de autenticacao e
 * duas consultas ao banco - que fica em outro continente - para responder a mesma
 * pergunta. O cache vale so dentro de uma requisicao, entao nao guarda sessao de
 * ninguem entre visitas.</p>
 */
export const usuarioLogado = cache(async function usuarioLogado(): Promise<Logado | null> {
  const supabase = await clienteDoServidor();

  // getUser e nao getSession: getSession le o cookie sem conferir, e cookie e coisa
  // que o navegador manda. getUser valida com o servidor de autenticacao.
  const { data, error } = await supabase.auth.getUser();

  if (error || !data.user) {
    return null;
  }

  const conta = data.user;
  const email = conta.email ?? "";

  const [existente] = await db
    .select()
    .from(usuarios)
    .where(eq(usuarios.authId, conta.id))
    .limit(1);

  if (existente) {
    return {
      usuarioId: existente.id,
      email: existente.email,
      nome: existente.nome,
      avatarUrl: existente.avatarUrl,
      papel: existente.papel,
    };
  }

  const nome =
    (conta.user_metadata?.full_name as string | undefined) ??
    (conta.user_metadata?.name as string | undefined) ??
    null;

  /*
   * Quem entra pelo Discord ja chega com foto. Aproveitar aqui evita o perfil vazio
   * logo depois de um login que trouxe os dados prontos - e nao impede trocar depois,
   * porque a troca grava na coluna e esta linha so roda na primeira visita.
   */
  const avatarUrl =
    (conta.user_metadata?.avatar_url as string | undefined) ??
    (conta.user_metadata?.picture as string | undefined) ??
    null;

  const [criado] = await db
    .insert(usuarios)
    .values({ authId: conta.id, email, nome, avatarUrl })
    .onConflictDoUpdate({ target: usuarios.authId, set: { email } })
    .returning();

  return {
    usuarioId: criado.id,
    email: criado.email,
    nome: criado.nome,
    avatarUrl: criado.avatarUrl,
    papel: criado.papel,
  };
});
