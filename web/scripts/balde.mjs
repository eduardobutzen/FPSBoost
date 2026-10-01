/**
 * Cria os baldes de armazenamento que o site usa.
 *
 * Roda uma vez por ambiente e nao faz nada se o balde ja existir. Esta aqui, e nao
 * no painel do Supabase, para que montar o projeto do zero seja um comando - e nao
 * uma lista de cliques que alguem esquece metade.
 */

import { createClient } from "@supabase/supabase-js";

const supabase = createClient(
  process.env.NEXT_PUBLIC_SUPABASE_URL,
  // Criar balde exige a chave de servico: a anonima nao administra armazenamento.
  process.env.SUPABASE_SERVICE_ROLE_KEY,
  { auth: { autoRefreshToken: false, persistSession: false } },
);

const BALDES = [
  {
    nome: "avatares",
    // Publico: a foto aparece no cabecalho de toda tela e no app. Endereco assinado
    // venceria e obrigaria a assinar de novo a cada carregamento, para esconder algo
    // que o proprio dono escolheu mostrar.
    public: true,
    fileSizeLimit: 2 * 1024 * 1024,
    allowedMimeTypes: ["image/png", "image/jpeg", "image/webp"],
  },
  {
    nome: "aplicativo",
    // Publico tambem: o que protege o download e nao existir endereco publicado para
    // quem nao assinou, e a licenca que o app pede ao abrir - nao a obscuridade do
    // endereco do arquivo.
    public: true,
    /*
     * Cinquenta megabytes e o teto do plano gratuito por arquivo - pedir 300 faz o
     * Supabase recusar a criacao do balde inteiro, com a mensagem generica "o objeto
     * excedeu o tamanho maximo". A compilacao de hoje da 8 MB, entao sobra espaco; o
     * dia em que faltar, o aviso vem na publicacao e nao num download pela metade.
     */
    fileSizeLimit: 50 * 1024 * 1024,
  },
];

for (const balde of BALDES) {
  const { nome, ...opcoes } = balde;
  const { error } = await supabase.storage.createBucket(nome, opcoes);

  if (error && !/exists/i.test(error.message)) {
    console.log(`${nome}: FALHOU - ${error.message}`);
    process.exitCode = 1;
  } else {
    console.log(`${nome}: ${error ? "ja existia" : "criado"}`);
  }
}
