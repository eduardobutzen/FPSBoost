import type { Icone } from "@/lib/conteudo/produto";

/**
 * Os icones da landing, desenhados aqui mesmo.
 *
 * Nenhuma biblioteca: sao quinze formas simples, e um pacote de icones traria milhares
 * para o bundle e mais uma dependencia para manter. Todos partilham a mesma grade de
 * 24 e a mesma espessura de traco, que e o que faz um conjunto parecer um conjunto.
 */

const FORMA: Record<Icone, React.ReactNode> = {
  raio: <path d="M13 2 4 14h7l-1 8 10-12h-7l1-8Z" />,

  alvo: (
    <>
      <circle cx="12" cy="12" r="8.5" />
      <circle cx="12" cy="12" r="3.5" />
      <circle cx="12" cy="12" r="0.6" fill="currentColor" />
    </>
  ),

  faisca: (
    <>
      <path d="M12 3.5 13.6 8 18 9.6 13.6 11.2 12 15.7 10.4 11.2 6 9.6 10.4 8 12 3.5Z" />
      <path d="M18.5 15.5 19.2 17.3 21 18l-1.8.7-.7 1.8-.7-1.8L16 18l1.8-.7.7-1.8Z" />
    </>
  ),

  controle: (
    <>
      <rect x="2.5" y="7" width="19" height="10.5" rx="5.25" />
      <path d="M7 10.5v4M5 12.5h4" />
      <circle cx="16" cy="11.2" r="1.05" fill="currentColor" stroke="none" />
      <circle cx="18.2" cy="13.6" r="1.05" fill="currentColor" stroke="none" />
    </>
  ),

  lixeira: (
    <>
      <path d="M4 6.5h16M9.5 6.5V4.5h5v2M6.5 6.5l1 13h9l1-13" />
      <path d="M10.5 10v6M13.5 10v6" />
    </>
  ),

  escudo: <path d="M12 2.5 20 5.2v6.1c0 4.9-3.3 8.4-8 10.2-4.7-1.8-8-5.3-8-10.2V5.2L12 2.5Z" />,

  relogio: (
    <>
      <circle cx="12" cy="12" r="8.5" />
      <path d="M12 7v5.3l3.4 2" />
    </>
  ),

  rede: (
    <>
      <circle cx="12" cy="4.5" r="2.5" />
      <circle cx="5" cy="19" r="2.5" />
      <circle cx="19" cy="19" r="2.5" />
      <path d="M12 7v4.5M12 11.5 6 16.8M12 11.5l6 5.3" />
    </>
  ),

  olho: (
    <>
      <path d="M2 12s3.8-6.5 10-6.5S22 12 22 12s-3.8 6.5-10 6.5S2 12 2 12Z" />
      <circle cx="12" cy="12" r="2.8" />
    </>
  ),

  disco: (
    <>
      <rect x="2.5" y="4.5" width="19" height="15" rx="2.5" />
      <path d="M2.5 13h19" />
      <circle cx="17.5" cy="16.2" r="0.9" fill="currentColor" stroke="none" />
      <path d="M6 16.2h6" />
    </>
  ),

  engrenagem: (
    <>
      <circle cx="12" cy="12" r="3.2" />
      <path d="M12 2.5v3M12 18.5v3M21.5 12h-3M5.5 12h-3M18.7 5.3l-2.1 2.1M7.4 16.6l-2.1 2.1M18.7 18.7l-2.1-2.1M7.4 7.4 5.3 5.3" />
    </>
  ),

  tela: (
    <>
      <rect x="2.5" y="4" width="19" height="13" rx="2" />
      <path d="M9 20.5h6M12 17v3.5" />
    </>
  ),

  mouse: (
    <>
      <rect x="6.5" y="2.5" width="11" height="19" rx="5.5" />
      <path d="M12 6.5v4" />
    </>
  ),

  grafico: (
    <>
      <path d="M3.5 20.5h17" />
      <path d="M7 20.5v-6M12 20.5V8M17 20.5v-9" />
    </>
  ),

  voltar: (
    <>
      <path d="M3.5 12a8.5 8.5 0 1 0 2.6-6.1" />
      <path d="M3.5 4.5V10h5.5" />
    </>
  ),

  camadas: (
    <>
      <path d="M12 3 21 7.5 12 12 3 7.5 12 3Z" />
      <path d="m3 12.2 9 4.5 9-4.5M3 16.7l9 4.5 9-4.5" />
    </>
  ),

  cpu: (
    <>
      <rect x="6.5" y="6.5" width="11" height="11" rx="1.5" />
      <rect x="10" y="10" width="4" height="4" rx="0.6" />
      <path d="M9.5 3.5v3M14.5 3.5v3M9.5 17.5v3M14.5 17.5v3M3.5 9.5h3M3.5 14.5h3M17.5 9.5h3M17.5 14.5h3" />
    </>
  ),

  alerta: (
    <>
      <path d="M12 3.8 21.2 19.5H2.8L12 3.8Z" />
      <path d="M12 10v4" />
      <circle cx="12" cy="16.8" r="0.7" fill="currentColor" stroke="none" />
    </>
  ),
};

export function Simbolo({ nome, className = "size-5" }: { nome: Icone; className?: string }) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.6"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
      // Decorativo: o nome do recurso ja esta escrito ao lado, e um leitor de tela
      // anunciando "icone de raio" antes de "Plano de energia" so atrapalha.
      aria-hidden="true"
    >
      {FORMA[nome]}
    </svg>
  );
}

export function Certo({ className = "size-4" }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.2"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
      aria-hidden="true"
    >
      <path d="m4.5 12.5 5 5 10-11" />
    </svg>
  );
}

export function Seta({ className = "size-4" }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
      aria-hidden="true"
    >
      <path d="M4.5 12h15M13.5 6l6 6-6 6" />
    </svg>
  );
}

export function Baixar({ className = "size-4" }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
      aria-hidden="true"
    >
      <path d="M12 3.5v12M7 10.5l5 5 5-5M4 20.5h16" />
    </svg>
  );
}

/** O losango de quatro painéis. Basta para dizer "Windows" no tamanho de um selo. */
export function Janelas({ className = "size-4" }: { className?: string }) {
  return (
    <svg viewBox="0 0 24 24" fill="currentColor" className={className} aria-hidden="true">
      <path d="M3 5.4 11 4.3v7.2H3V5.4Zm9-1.2 9-1.2v8.1h-9V4.2ZM3 12.5h8v7.2L3 18.6v-6.1Zm9 0h9v8.1l-9-1.2v-6.9Z" />
    </svg>
  );
}
