/**
 * Reescreve as notas das versoes ja publicadas como topicos curtos.
 *
 * O painel passou a desenhar cada linha das notas como um item de lista. As notas
 * antigas eram paragrafos, entao viravam tres bolinhas com um texto enorme ao lado -
 * que e pior do que o paragrafo que eram antes.
 *
 * Fica como script, e nao como migracao: e correcao de redacao de conteudo ja
 * publicado, nao mudanca de esquema. Rodar de novo sobrescreve as mesmas linhas.
 */

import postgres from "postgres";

const sql = postgres(process.env.DATABASE_URL, { max: 2, prepare: false });

/** Uma ideia por linha, curta o bastante para ler de relance num cartao estreito. */
const NOTAS = {
  "1.0.0": [
    "Primeira versao publica.",
    "Mede FPS medio, 1% low e frametime.",
    "54 otimizacoes, todas reversiveis.",
    "Perfis para CS2, Fortnite e GTA V.",
    "Limpeza, inicializacao e desinstalacao.",
    "Backup com ponto de restauracao.",
  ],
  "1.0.1": [
    "O painel mostra a sua conta.",
    "Nome e foto vem do site.",
    "O avatar abre o seu perfil no navegador.",
  ],
  "1.0.2": [
    "A versao aparece no canto do painel.",
    "O executavel virou PhantomBoost.exe.",
    "O zip traz uma pasta so.",
  ],
  "1.0.3": [
    "Agora e instalador, nao mais pasta com arquivos.",
    "Entra no menu Iniciar como qualquer programa.",
    "A logo e os icones de jogo voltaram.",
  ],
  "1.0.4": [
    "A foto de perfil aparece de verdade.",
    "As novidades vem do site.",
    "Sem internet, mostra a lista do programa.",
  ],
  "1.0.5": [
    "O log diz quando a rede responde no lugar do servidor.",
    "Esse tipo de falha nunca tira o seu acesso.",
  ],
  "1.0.6": [
    "Icone proprio: a marca em branco sobre azul.",
    "Seis tamanhos, nitido em qualquer lugar.",
    "A logo dentro do painel continua a mesma.",
  ],
  "1.0.8": [
    "Corrigido o erro 740 na instalacao.",
    "A permissao e pedida ao abrir, nao antes.",
    "O instalador ganhou tela propria.",
  ],
};

try {
  for (const [versao, linhas] of Object.entries(NOTAS)) {
    const r = await sql`
      update versoes set notas = ${linhas.join("\n")}
       where versao = ${versao}
      returning versao`;

    console.log(`${versao}: ${r.length > 0 ? `${linhas.length} topicos` : "nao publicada"}`);
  }
} finally {
  await sql.end();
}
