# Icones dos jogos

Coloque aqui os tres arquivos, com exatamente estes nomes:

| Arquivo        | Jogo             |
| -------------- | ---------------- |
| `cs2.png`      | Counter-Strike 2 |
| `fortnite.png` | Fortnite         |
| `gtav.png`     | GTA V            |

Formato: PNG quadrado, de preferencia 128x128 ou maior. O painel reduz para 20x20
e arredonda os cantos, entao a arte pode ser quadrada e sem borda.

Enquanto um arquivo nao existir, a etiqueta daquele jogo continua aparecendo como
texto. Nao e preciso mexer no codigo: o `.csproj` ja inclui `Assets/Games/*.png`
como recurso, e o painel detecta sozinho o que esta presente.

## Depois de colocar os arquivos

Compile com rebuild:

```
dotnet build PhantonBoost.slnx -c Debug --no-incremental
```

O `--no-incremental` importa. Os arquivos entram por curinga, e a compilacao
incremental as vezes nao percebe que a pasta mudou - foi verificado aqui: os
logotipos continuavam embutidos no executavel depois de apagados, e so sairam com
rebuild. Se as etiquetas nao mudarem, e quase sempre isso.

## Sobre as marcas

Os logotipos pertencem a Valve, Epic Games e Rockstar Games. Aqui eles servem so
para identificar a qual jogo cada otimizacao se aplica - uso descritivo, que e o
mesmo que qualquer lista de compatibilidade faz. Nao sugerem patrocinio nem
vinculo com as empresas.
