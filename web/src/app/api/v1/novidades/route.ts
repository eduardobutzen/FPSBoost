import { desc, eq } from "drizzle-orm";
import { NextResponse } from "next/server";

import { db, versoes } from "@/lib/db";

/**
 * As novidades que o painel mostra na tela inicial.
 *
 * <p>As mesmas versoes publicadas que o cliente ve no site. Antes o app trazia uma
 * lista escrita dentro dele, com o comentario "quando houver servidor, troque a fonte
 * desta classe" - agora ha, e a lista some de dentro do executavel: publicar uma
 * versao passa a aparecer no painel de quem ja instalou, sem atualizar o programa.</p>
 *
 * <p>Sem token: nao ha nada aqui que nao esteja na pagina publica de changelog, e
 * exigir identificacao faria o painel ficar sem novidades justamente para quem ainda
 * nao autorizou a maquina - que e quem mais precisa de sinal de que o programa esta
 * vivo.</p>
 */
export async function GET() {
  try {
    const linhas = await db
      .select({
        versao: versoes.versao,
        notas: versoes.notas,
        publicadaEm: versoes.publicadaEm,
      })
      .from(versoes)
      .where(eq(versoes.canal, "estavel"))
      .orderBy(desc(versoes.publicadaEm))
      .limit(8);

    return NextResponse.json({
      ok: true,
      novidades: linhas.map((l) => ({
        versao: l.versao,
        notas: l.notas,
        publicadaEm: l.publicadaEm.toISOString(),
      })),
    });
  } catch (falha) {
    console.error("[novidades] falhou", falha);

    return NextResponse.json(
      { ok: false, codigo: "erro-interno", mensagem: "Nao foi possivel ler as novidades." },
      { status: 500 },
    );
  }
}
