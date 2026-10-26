# Stack e convenções

> Prompt para iniciar outro projeto com a mesma stack do PhantomBoost.
> Cole num agente, preenchendo o slot do topo. Corte o que não servir.

Vamos construir: **[DESCREVA O PRODUTO AQUI — o que é, para quem, e como ganha dinheiro]**

Use exatamente esta stack. Ela já foi validada em produção num produto parecido.

## Desktop (se o projeto tiver app Windows)

- **.NET 10 LTS**, `net10.0-windows`, WPF, `LangVersion latest`, x64
- Solução no formato **`.slnx`**
- **CommunityToolkit.Mvvm 8.4.0** — MVVM por geradores de código, sem framework de UI de terceiros
- **Velopack 1.2.161** — instalador MSI + atualização automática
- **xUnit 2.9.2** + `Xunit.SkippableFact` para testes que dependem da máquina
- `System.Management` (WMI), `Microsoft.Diagnostics.Tracing.TraceEvent` (ETW) quando precisar
- Tema próprio em `Themes/Theme.xaml` com tokens de design. Nada de biblioteca de UI pronta.

## Web

- **Next.js 16** (App Router, Server Components, Server Actions) + **React 19** + TypeScript
- **Tailwind CSS v4** — CSS-first, `@theme inline` no `globals.css`, **sem** `tailwind.config`
- **Drizzle ORM** + **Postgres** (driver `postgres.js`)
- **Supabase** para Auth e Storage
- **Vitest** para testes, rodando contra um **Postgres de verdade** (não mock)
- **dotenvx** para variáveis, deploy na **Vercel** pela integração com GitHub

## Organização

Projetos por responsabilidade, não por camada técnica: `App` (UI), `Core` (motor e
infraestrutura), e um projeto por domínio (`Hardware`, `Licensing`, etc.). Um projeto
de teste por projeto de produção.

A paleta é **a mesma** entre desktop e site — os mesmos valores hexadecimais no
`Theme.xaml` e no `globals.css`. O cliente vai de um para o outro na mesma sessão;
duas identidades parecem dois produtos.

## Convenções de código

- **Tudo em português**: identificadores, comentários, mensagens de commit, UI.
  Sem acentos em identificadores e commits; com acentos na UI.
- **Comentário explica o PORQUÊ, não o quê.** Quando o código existe por causa de um
  defeito, o comentário conta qual foi. Exemplo real:
  *"Compara antes de somar: o que decide é quando o quadro COMEÇOU. Somando primeiro,
  o quadro que cruza a marca entraria na conta mesmo tendo acontecido quase inteiro
  dentro do aquecimento — e é justamente um dos lentos."*
- **Teste documenta o defeito que o criou**, no XML doc do teste.
- **Resultado ruim aparece como ruim.** Se a medição piorou, mostre o número negativo.
  Esconder transforma a ferramenta em propaganda.
- Mensagens de commit: assunto curto em português, corpo explicando a decisão e o que
  foi verificado.

## Como quero que você trabalhe

- **Verifique antes de afirmar.** Rode o build, rode os testes, leia o log, consulte o
  sistema. Não diga "deve funcionar".
- **Antes de escrever, leia o arquivo.** Nunca sobrescreva um arquivo que você não leu.
- **Quando eu reportar um bug, procure a evidência** — log, event viewer, arquivo de
  dados — antes de propor causa.
- **Discorde de mim quando eu estiver errado**, com dado na mão.
- Não prometa "100% funcional". Entregue com evidência do que foi verificado.

## Armadilhas desta stack (custaram horas, não repita)

**Next.js 16**
- O middleware agora é `src/proxy.ts` exportando `proxy()`. O nome `middleware` foi
  descontinuado e **não é mais lido** — falha em silêncio.
- **Rota dinâmica não é pré-buscada sem um `loading.tsx`.** Sem ele, cada navegação
  começa do zero no clique com a tela anterior congelada. Crie `loading.tsx` desde o
  início em toda rota dinâmica.
- `revalidatePath("/x/[id]", "page")` para invalidar todas as instâncias de uma rota.
- Arquivo `"use server"` só pode exportar funções async. Constantes têm que morar em
  outro módulo — e não importe um módulo de banco num componente de cliente.

**Tailwind v4** — tokens em `@theme inline`, não em arquivo de config. Classes
arbitrárias como `w-[17.5rem]` têm forma canônica (`w-70`); o linter avisa.

**Process + PowerShell (C#)** — leia stdout e stderr **ao mesmo tempo**
(`Task.WhenAll`). Ler um até o fim antes do outro trava para sempre quando o segundo
tubo enche (~4 KB). E o timeout tem que cobrir as leituras, não só o `WaitForExit`.

**WMI mente** — `CreateRestorePoint` devolve 0 (sucesso) mesmo quando o Windows ignora
o pedido. Sempre confira o efeito, não o código de retorno.

**WPF**
- `SizeToContent="Height"` sem `MaxHeight` cresce além da tela e empurra os botões para
  fora. Use `Grid` com linha `*` rolável e botões fixos.
- Template de controle customizado sem `ContentPresenter` **descarta `Content` em
  silêncio**. Confira se o rótulo aparece.
- Renderize a janela para PNG com `RenderTargetBitmap` para conferir layout sem abrir
  o app.

**Velopack** — `vpk pack` precisa de `-r win-x64`, senão marca o pacote como x86 e o
atualizador ignora. O `packId` tem que bater **exatamente** com o já publicado.
Publicar sem o feed deixa o botão de atualizar sem nada para baixar, **sem erro**.

**PowerShell no Windows**
- `git commit -m @'...'@` quebra se a mensagem tiver aspas duplas. Use `git commit -F arquivo`.
- `npm` pode ser bloqueado pela ExecutionPolicy. Use `npm.cmd`.

**Medição de desempenho** — descarte os primeiros segundos de qualquer captura. O
alt-tab de volta ao jogo produz uma rajada de quadros lentos que destrói o 1% low e faz
a ferramenta acusar piora que não existe.

## Primeiro passo

Antes de escrever código: leia o que eu descrevi no topo, me faça as perguntas que
faltam, e proponha a divisão em projetos. Só comece depois que eu confirmar.
