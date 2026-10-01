/**
 * Os tipos e textos do suporte, sem nada que toque o banco.
 *
 * <p>Existe por uma razao concreta: o formulario de abrir chamado e componente de
 * cliente, e importar estes textos de <code>tickets.ts</code> arrastava o modulo do
 * Postgres para dentro do pacote do navegador - a compilacao parou com "nao consigo
 * resolver 'fs'". Separar o que e texto do que e consulta resolve na raiz, em vez de
 * duplicar as constantes.</p>
 */

export type Assunto = "hardware" | "pagamento" | "tecnico" | "outro";
export type StatusTicket = "aberto" | "respondido" | "resolvido";

export const ASSUNTOS: { valor: Assunto; texto: string; dica: string }[] = [
  {
    valor: "hardware",
    texto: "Troquei de peca ou de computador",
    dica: "A licenca vale para uma maquina. Conte o que mudou e liberamos a nova.",
  },
  {
    valor: "pagamento",
    texto: "Pagamento ou assinatura",
    dica: "Cobranca que nao reconheco, cancelamento, troca de plano.",
  },
  {
    valor: "tecnico",
    texto: "O painel nao funciona como esperado",
    dica: "Erro, travamento, ou uma otimizacao que nao fez o que prometia.",
  },
  { valor: "outro", texto: "Outro assunto", dica: "Qualquer coisa que nao cabe acima." },
];

export const NOME_DO_ASSUNTO: Record<Assunto, string> = {
  hardware: "Hardware",
  pagamento: "Pagamento",
  tecnico: "Tecnico",
  outro: "Outro",
};
