import { defineConfig } from "vitest/config";

export default defineConfig({
  resolve: {
    // O mesmo atalho "@/" que o Next usa; sem isso os testes nao acham src/lib.
    // import.meta.dirname: __dirname nao existe em modulo ES, e a versao nova do
    // Vite avisa que o atalho antigo vai deixar de funcionar.
    alias: { "@": new URL("./src", import.meta.url).pathname },
  },
  test: {
    // Os testes de banco compartilham um Postgres de verdade: rodar em paralelo faria
    // um apagar os dados do outro na limpeza.
    fileParallelism: false,

    // O banco esta no Oregon e cada consulta atravessa o continente. Um teste que
    // encadeia seis idas e voltas passa folgado dos 5 segundos que o vitest da por
    // padrao - e isso e latencia, nao lentidao do codigo.
    testTimeout: 30_000,
    hookTimeout: 30_000,
  },
});
