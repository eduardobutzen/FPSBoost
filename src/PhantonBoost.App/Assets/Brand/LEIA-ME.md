# Logotipo do PhantonBoost

Coloque o logotipo aqui com o nome `logo.png` (ou `logo.jpg`).

Formato: quadrado, com fundo transparente de preferencia, 256x256 ou maior. O
painel mostra a 40x40 na trilha lateral.

Enquanto o arquivo nao existir, a trilha mostra a letra P sobre a cor primaria.
Nao e preciso mexer em codigo.

## Depois de colocar o arquivo

```
dotnet build PhantonBoost.slnx -c Debug --no-incremental
```

O `--no-incremental` importa: arquivo incluido por curinga nem sempre dispara
recompilacao, e a etiqueta continua mostrando o estado antigo.
