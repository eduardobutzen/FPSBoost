import { redirect } from "next/navigation";

import { Cabecalho, Secao } from "@/components/painel/pecas";
import { clienteDoServidor, usuarioLogado } from "@/lib/auth/supabase";

import { FormularioDoPerfil } from "./formulario";
import { Seguranca } from "./seguranca";

export const metadata = { title: "Perfil - PhantomBoost" };

export default async function Perfil() {
  const eu = await usuarioLogado();

  if (!eu) {
    redirect("/entrar?destino=/conta/perfil");
  }

  // As identidades vivem na autenticacao, nao na nossa tabela: e la que o vinculo com
  // o Discord e criado, e perguntar a fonte evita um campo nosso que envelhece.
  const supabase = await clienteDoServidor();
  const { data } = await supabase.auth.getUserIdentities();

  const temDiscord = (data?.identities ?? []).some((i) => i.provider === "discord");

  return (
    <div className="flex flex-col gap-6">
      <Cabecalho titulo="Perfil" sub="Sua foto, seu nome e como voce entra." />

      <FormularioDoPerfil
        nome={eu.nome ?? eu.email.split("@")[0]}
        email={eu.email}
        avatarUrl={eu.avatarUrl}
      />

      <Secao>Acesso e seguranca</Secao>
      <Seguranca temDiscord={temDiscord} />
    </div>
  );
}
