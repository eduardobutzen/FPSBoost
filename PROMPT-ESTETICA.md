# Estética e sistema visual

> Prompt para reusar a linguagem visual do PhantomBoost noutro projeto.
>
> **Não confundir com `DESIGN.md`**, que é uma análise do site da Apple usada como
> referência estrutural — fundo branco, pergaminho, azul #0066cc. Este arquivo
> descreve o que o produto realmente é.

Aplique esta linguagem visual. Ela é a disciplina estrutural da Apple (tipografia,
raio, respiro, gramática de botão, ausência de ornamento) sobre uma **paleta escura**.
Não é um tema escuro de um sistema claro — é escuro sempre, não existe modo claro a
acomodar.

A regra que resume tudo: **nada compete com o conteúdo**. Sem sombra, sem gradiente
decorativo, sem moldura. Separação se faz com um fio de 1px e com respiro.

## Paleta

```
fundo          #141414   o chão de tudo
superficie     #1c1c1c   cartão, painel
superficie-2   #232323   hover, campo de entrada, bloco neutro
borda          #333333   fio visível
borda-suave    #262626   fio quase invisível, divisor interno

texto          #fafafa   título e valor
texto-suave    #a3a3a3   descrição, legenda, rótulo

acento         #93b8fa   azul claro — o único interativo
acento-escuro  #10161f   texto SOBRE o acento
acento-tenue   #1b2739   fundo de estado selecionado

bom            #3fb950
atencao        #d29922
critico        #e5322d
```

**Um acento só.** Não existe segunda cor de marca. Todo link, todo botão principal,
todo estado selecionado usa o mesmo azul.

Os três de estado aparecem como **fundo a ~15% de alfa + texto na cor cheia**, nunca
como preenchimento sólido.

**Cor nunca carrega informação sozinha.** Todo selo colorido traz a palavra junto —
daltonismo é comum e o produto é vendido, não interno.

## Tipografia

Fonte: **Inter** (`Inter, SF Pro Text, Segoe UI Variable Text, Segoe UI`).

Escada de peso **300 / 400 / 600 / 700**, com **500 deliberadamente ausente**.
Título é 600, nunca 700.

| Papel | Tamanho | Peso | Entrelinha |
|---|---|---|---|
| Título de tela | 28 | 600 | 34 |
| Número grande | 34 | 600 | — |
| Subtítulo / item | 17 | 600 | 21 |
| Parágrafo | 17 | 400 | 25 |
| Interface densa | 14 | 400 | 20 |
| Rótulo de seção | 11 | 500 | maiúsculas, `letter-spacing: 0.12em` |

**Corpo é 17px, não 16.** O pixel a mais muda o ritmo de "escaneando" para "lendo".

Títulos pedem `letter-spacing` levemente negativo (−0.01em). No WPF isso não existe —
`TextBlock` não expõe a propriedade. Registre a lacuna, não simule.

## Forma

Raio: **8 / 11 / 18 / pílula**. Nada entre esses valores.

- 8 — botão utilitário, campo, bloco pequeno
- 11 — cartão interno, área rolável
- 18 — cartão principal, janela de diálogo
- pílula — botão de ação principal

No WPF, pílula **não é 9999**: o `Border` não limita o raio à metade da altura, e um
valor enorme vira elipse achatada. Use metade da altura real do botão.

## Respiro

Base 8. Cartão tem 24 de padding interno. Entre seções, 48 — o documento da Apple pede
80, mas num painel utilitário isso vira rolagem infinita.

## Elevação

**Praticamente não existe.** Separação é borda de 1px (`borda-suave` dentro de um
cartão, `borda` quando precisa aparecer). Sombra só em coisa que flutua de verdade —
menu suspenso e diálogo modal — e mesmo assim discreta.

## Gramática de botão — só duas

1. **Ação principal**: pílula, fundo `acento`, texto `acento-escuro`, 17px/400,
   padding 22×11.
2. **Utilitário**: retângulo de raio 8, fundo neutro ou só borda, 14px, padding 15×8.

Mais uma variante de perigo (borda e texto em `critico`, fundo transparente) e uma
fantasma (só texto). **Não invente uma quinta.**

Microinteração do sistema: **pressionar encolhe para 95%** em 80ms, volta em 120ms.
Desabilitado é opacidade 0.38.

## Vocabulário de componentes

Construa estes e reutilize — não crie variações soltas:

- **Cartão** — superfície + fio de 1px + raio 18 + padding 24
- **Selo** — pílula pequena, fundo tonal 15%, texto na cor cheia, **sempre com palavra**
- **Número** — valor 34/600 + rótulo + nota opcional + ícone à direita num quadrado neutro
- **Rótulo de seção** — 11px maiúsculo espaçado, em `texto-suave`
- **Vazio** — ícone em círculo, título, uma frase do porquê, e a ação quando couber.
  Tela sem dado nunca fica em branco: quem olha não sabe se carregou, quebrou, ou se
  não há nada.
- **Aviso** — faixa com ícone à esquerda, fundo tonal, para consequência ou contrapartida
- **Esqueleto** — bloco `superficie-2` com varredura em `transform`, com o **título real
  escrito** (título não depende de consulta; escondê-lo inventa uma espera)

## Ícones

Desenhados à mão em SVG/Path, 24×24, traço 1.6, pontas e junções arredondadas, sem
preenchimento. Formas fechadas e pouco detalhe — ícone de navegação precisa ser
reconhecível de relance. Nada de biblioteca de ícones.

## Movimento

Discreto e sempre em `transform`/`opacity` (o navegador anima fora da thread
principal). Transição de cor em hover, 150ms. Respeite `prefers-reduced-motion`
globalmente zerando durações — e garanta que o resultado parado ainda comunique.

## Não faça

- Gradiente decorativo, sombra em texto, moldura ornamental
- Segunda cor de marca
- Peso 500, ou título em 700
- Raio fora da escala
- Biblioteca de UI pronta (Material, shadcn, Bootstrap) ou de animação (framer-motion)
  — peso no caminho crítico para disfarçar lentidão é o oposto do objetivo
- Cor como única portadora de significado

## Notas de plataforma

**Tailwind v4** — tokens em `@theme inline` no `globals.css`, sem `tailwind.config`.
Defina `--color-*` apontando para as variáveis CSS e use `bg-superficie`, `text-texto-suave`.

**WPF** — `ResourceDictionary` com `Color` + `SolidColorBrush` por token, e `Style`
com `x:Key` por papel tipográfico. Cuidado: `ControlTemplate` customizado sem
`ContentPresenter` descarta o `Content` em silêncio — a caixa de seleção fica sem
rótulo e ninguém percebe.

**Os mesmos números nos dois lados.** Se há app e site, a paleta é idêntica: o cliente
vai de um para o outro na mesma sessão, e duas identidades parecem dois produtos.

## Dívida conhecida no PhantomBoost

App e site já divergiram na escada de superfícies: o app tem `Surface #191919` e
`Card #1C1C1C`; o site tem `superficie #1c1c1c` e `superficie-2 #232323`. As bordas
também — app `#3D3D3D`, site `#333333`. Fundo, textos e acento batem. Os valores
acima são os do site, que são os mais recentes.
