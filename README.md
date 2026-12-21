# Lab Relay

Mod para Kerbal Space Program 1.12.5. Acelera o tempo até o laboratório encher, para, envia a ciência e repete até o alvo escolhido.

- Aba **Lab**: lista de experimentos com desenhos do instrumento e do planeta, mapa que gira e aproxima, botões e andamento.
- Modo Otimizado: 85% da ciência em menos de 1/3 do tempo.
- Para antes de manobras, trocas de astro e alarmes do jogo.
- Recarrega a bateria quando falta energia para enviar pela antena.
- Aba **Relay**: manda experimentos da nave no controle para outra nave que tenha onde guardar ciência.
  - Escolhe sozinho o caminho de sinal mais forte, direto ou por satélites, e desenha no mapa: pontilhado antes, linha cheia com um cometa durante o envio.
  - Velocidade = antena × (10% + 90% do sinal) × bônus de até 1,5x quando todos os trechos do caminho são fortes.
  - Sinal fraco só deixa o envio mais lento. Nenhum dado se perde: o experimento só sai da nave depois de chegar inteiro.
  - Gasta a energia da antena, continua com a janela fechada e pausa acima de 1x.
- Barra de energia nas duas abas; clique para trocar entre porcentagem e unidades.

## Instalar

Copie `GameData/LabRelay` para a pasta `GameData` do jogo. Requer ModuleManager.

## Compilar

`build.ps1` usa o compilador do .NET Framework e as DLLs do jogo. Use `-Ksp` para indicar a pasta do KSP.
