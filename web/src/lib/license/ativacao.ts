/**
 * As regras de ativacao, separadas do banco e da rota.
 *
 * Elas decidem coisas que custam dinheiro - quem pode usar, em quantas maquinas, por
 * quanto tempo - e por isso precisam ser testaveis sem subir Postgres nem servidor. A
 * rota fica sendo tradutora: le do banco, chama isto, grava o que foi decidido.
 */

export type LicenseStatus = "ativa" | "inadimplente" | "suspensa";

export interface LicencaConhecida {
  id: string;
  plano: "mensal" | "anual";
  status: LicenseStatus;
  maxMaquinas: number;
  /** Ate quando o periodo pago vai. */
  validaAte: Date;
}

export interface MaquinaAtivada {
  impressaoDigital: string;
  /** Preenchido quando o cliente soltou a maquina. */
  soltaEm: Date | null;
}

export type Decisao =
  | { permite: true; motivo: "nova-maquina" | "maquina-ja-conhecida" }
  | {
      permite: false;
      motivo: "licenca-suspensa" | "licenca-vencida" | "sem-vagas";
      /** Texto pronto para a tela do app. Erro que nao diz o que fazer gera chamado. */
      mensagem: string;
    };

/**
 * Pode esta maquina ativar esta licenca?
 *
 * <p>Reativar uma maquina ja conhecida nunca consome vaga nova: se consumisse, quem
 * formatasse e restaurasse, ou simplesmente reinstalasse o app, gastaria o limite sem
 * ter trocado de PC.</p>
 */
export function podeAtivar(
  licenca: LicencaConhecida,
  maquinas: readonly MaquinaAtivada[],
  impressaoDigital: string,
  agora: Date = new Date(),
): Decisao {
  if (licenca.status === "suspensa") {
    return {
      permite: false,
      motivo: "licenca-suspensa",
      mensagem:
        "Esta licenca foi cancelada. Se voce acha que e engano, fale com o suporte pela sua area de cliente.",
    };
  }

  if (licenca.validaAte <= agora) {
    return {
      permite: false,
      motivo: "licenca-vencida",
      mensagem: "Sua assinatura venceu. Renove na sua area de cliente para voltar a usar.",
    };
  }

  // Inadimplente ainda ativa de proposito: e a janela em que a cobranca esta sendo
  // tentada de novo. Cortar o acesso antes disso puniria quem so teve cartao recusado.

  const jaConhecida = maquinas.some(
    (m) => m.impressaoDigital === impressaoDigital && m.soltaEm === null,
  );

  if (jaConhecida) {
    return { permite: true, motivo: "maquina-ja-conhecida" };
  }

  const ocupadas = maquinas.filter((m) => m.soltaEm === null).length;

  if (ocupadas >= licenca.maxMaquinas) {
    return {
      permite: false,
      motivo: "sem-vagas",
      mensagem:
        `Esta licenca ja esta em ${ocupadas} maquina(s), que e o limite do seu plano. ` +
        "Solte uma delas na sua area de cliente e tente de novo.",
    };
  }

  return { permite: true, motivo: "nova-maquina" };
}

/**
 * Ate quando o token offline deve valer.
 *
 * Nunca passa do fim do periodo pago: um token de sete dias emitido na vespera do
 * vencimento daria seis dias de uso nao pago, todo mes.
 */
export function validadeDoToken(
  licenca: LicencaConhecida,
  diasOffline: number,
  agora: Date = new Date(),
): Date {
  const limiteOffline = new Date(agora.getTime() + diasOffline * 24 * 60 * 60 * 1000);

  return limiteOffline < licenca.validaAte ? limiteOffline : licenca.validaAte;
}
