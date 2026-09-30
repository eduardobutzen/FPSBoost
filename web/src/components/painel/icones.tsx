/**
 * Os icones do painel.
 *
 * Separados dos da landing porque respondem a outra pergunta: la eles ilustram um
 * recurso, aqui eles marcam um lugar para onde se vai. Um item de navegacao precisa
 * ser reconhecivel de relance, entao sao formas mais fechadas e menos detalhadas.
 */

export type IconePainel =
  | "visao"
  | "assinatura"
  | "pedidos"
  | "computadores"
  | "download"
  | "novidades"
  | "sair"
  | "copiar"
  | "seta"
  | "certo"
  | "aviso"
  | "chave";

const FORMA: Record<IconePainel, React.ReactNode> = {
  visao: (
    <>
      <rect x="3.5" y="3.5" width="7" height="7" rx="1.5" />
      <rect x="13.5" y="3.5" width="7" height="7" rx="1.5" />
      <rect x="3.5" y="13.5" width="7" height="7" rx="1.5" />
      <rect x="13.5" y="13.5" width="7" height="7" rx="1.5" />
    </>
  ),

  assinatura: (
    <>
      <rect x="2.5" y="5" width="19" height="14" rx="2.5" />
      <path d="M2.5 9.8h19" />
      <path d="M6.5 14.5h3.5" />
    </>
  ),

  pedidos: (
    <>
      <path d="M5 2.8h14v18.4l-2.3-1.6-2.4 1.6-2.3-1.6-2.4 1.6L7.3 19.6 5 21.2V2.8Z" />
      <path d="M9 8h6M9 12h6" />
    </>
  ),

  computadores: (
    <>
      <rect x="2.5" y="4" width="19" height="13" rx="2" />
      <path d="M9 20.5h6M12 17v3.5" />
    </>
  ),

  download: <path d="M12 3.5v12M7 10.5l5 5 5-5M4 20.5h16" />,

  novidades: (
    <>
      <path d="M6 2.8h8l4.5 4.5v13.9H6V2.8Z" />
      <path d="M13.8 2.8v4.8h4.7" />
      <path d="M9 13h6M9 16.5h4" />
    </>
  ),

  sair: <path d="M9.5 20.5H5.2a1.7 1.7 0 0 1-1.7-1.7V5.2a1.7 1.7 0 0 1 1.7-1.7h4.3M15.5 16.5l4.5-4.5-4.5-4.5M20 12H9.5" />,

  copiar: (
    <>
      <rect x="8.5" y="8.5" width="12" height="12" rx="2" />
      <path d="M15.5 5.5a2 2 0 0 0-2-2h-8a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2" />
    </>
  ),

  seta: <path d="M4.5 12h15M13.5 6l6 6-6 6" />,

  certo: <path d="m4.5 12.5 5 5 10-11" />,

  aviso: (
    <>
      <circle cx="12" cy="12" r="8.5" />
      <path d="M12 7.5v5.2" />
      <circle cx="12" cy="16.3" r="0.7" fill="currentColor" stroke="none" />
    </>
  ),

  chave: (
    <>
      <circle cx="7.8" cy="16.2" r="3.8" />
      <path d="m10.6 13.5 8-8M16.5 7.6l2.1 2.1M19 5.1l2.1 2.1" />
    </>
  ),
};

export function Icone({
  nome,
  className = "size-[17px]",
}: {
  nome: IconePainel;
  className?: string;
}) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
      aria-hidden="true"
    >
      {FORMA[nome]}
    </svg>
  );
}
