import { createServerClient } from "@supabase/ssr";
import { cookies } from "next/headers";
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

export async function clienteDoServidor() {
  const jar = await cookies();

  return createServerClient(
    process.env.NEXT_PUBLIC_SUPABASE_URL!,
    process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!,
    {
      cookies: {
        getAll: () => jar.getAll(),
        setAll: (novos) => {
          try {
            for (const { name, value, options } of novos) {
              jar.set(name, value, options);
            }
          } catch {
            // Componente de servidor nao pode escrever cookie. Quem renova a sessao e
            // o middleware; aqui a falha e esperada e nao significa nada.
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
}

/**
 * Quem esta logado, ja espelhado na tabela do produto.
 *
 * <p>Espelha na primeira visita em vez de depender de gatilho no banco: gatilho em
 * esquema de terceiro e coisa que some numa atualizacao do Supabase sem ninguem
 * perceber, e o sintoma seria cliente pagante sem linha em `usuarios`.</p>
 */
export async function usuarioLogado(): Promise<Logado | null> {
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
    return { usuarioId: existente.id, email: existente.email, nome: existente.nome };
  }

  const nome =
    (conta.user_metadata?.full_name as string | undefined) ??
    (conta.user_metadata?.name as string | undefined) ??
    null;

  const [criado] = await db
    .insert(usuarios)
    .values({ authId: conta.id, email, nome })
    .onConflictDoUpdate({ target: usuarios.authId, set: { email } })
    .returning();

  return { usuarioId: criado.id, email: criado.email, nome: criado.nome };
}
