import Image from "next/image";
import Link from "next/link";

import logo from "@/../public/logo.png";

/**
 * A marca, num lugar so.
 *
 * <p>E o mesmo arquivo que o app desktop usa em <code>Assets/Brand/logo.png</code>:
 * o cliente vai do site para o app na mesma sessao, e duas marcas diferentes fazem
 * parecer dois produtos.</p>
 *
 * <p>Sem o nome escrito ao lado, por decisao. O nome continua no titulo da aba, nos
 * textos da pagina e no endereco - o que sai e so a repeticao em cima do simbolo.</p>
 *
 * <p>Importado como modulo em vez de <code>src="/logo.png"</code> para o Next conhecer
 * as dimensoes na compilacao: sem isso a pagina pula quando a imagem chega, e o
 * cabecalho e justamente onde esse pulo e mais visivel.</p>
 */
export function Marca({
  href = "/",
  tamanho = 30,
  className = "",
}: {
  href?: string;
  tamanho?: number;
  className?: string;
}) {
  return (
    <Link href={href} aria-label="PhantomBoost" className={`flex shrink-0 items-center ${className}`}>
      <Image
        src={logo}
        alt="PhantomBoost"
        width={tamanho}
        height={tamanho}
        // O simbolo e a primeira coisa que aparece em toda tela: carregar depois do
        // resto faria o cabecalho nascer com um buraco.
        priority
        className="select-none"
      />
    </Link>
  );
}

/** O simbolo sozinho, sem link. Para dentro de botao, selo ou cartao. */
export function Simbolo({ tamanho = 24, className = "" }: { tamanho?: number; className?: string }) {
  return (
    <Image
      src={logo}
      alt=""
      aria-hidden="true"
      width={tamanho}
      height={tamanho}
      className={`select-none ${className}`}
    />
  );
}
