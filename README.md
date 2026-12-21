# Relab

Mod para Kerbal Space Program 1.12.5. Acelera o tempo até o laboratório encher, para, envia a ciência e repete até o alvo escolhido.

- Aba **Lab**: lista de experimentos com desenhos do instrumento e do planeta, mapa que gira e aproxima, botões e andamento. Os experimentos guardados na nave aparecem em cima: marque quais viram dado.
- Modo Otimizado: 85% da ciência em menos de 1/3 do tempo.
- Para antes de manobras, trocas de astro e alarmes do jogo.
- Recarrega a bateria quando falta energia para enviar pela antena.
- Aba **Relay**: manda experimentos da nave no controle para outra nave que tenha onde guardar ciência.
  - Escolhe sozinho o caminho de sinal mais forte, direto ou por satélites, e desenha no mapa. Antes da escolha aparece a rede inteira; depois, só o caminho: pontilhado antes, linha cheia com um cometa durante o envio.
  - A ciência vai em pacotes. Cada satélite aguenta o que a antena de relay dele aguenta, e o trecho mais lento do caminho manda na velocidade. Com mais de um satélite ligado, os pacotes se dividem por até três caminhos e as velocidades se somam, até o limite da antena de quem envia. Com todos os trechos fortes há bônus de até 1,5x.
  - Sinal fraco só deixa o envio mais lento. Nenhum dado se perde: o experimento só sai da nave depois de chegar inteiro.
  - Gasta a energia da antena, continua com a janela fechada e pausa acima de 1x. Sem energia, sinal ou antena por 3 segundos, o envio é cancelado e um aviso diz o motivo.
- No Centro Espacial e na Estação de Rastreamento dá para escolher a nave que envia, mesmo distante.
- Rota sugerida pelo sinal; clicar nos satélites do mapa liga e desliga cada um, e com mais de um os pacotes se dividem.
- Páginas no manual do jogo (KSPedia), categoria Relab.
- Desenhos animados com a velocidade: a antena solta ondas durante o envio e o frasco borbulha conforme o warp. O total de ciência fica no alto.
- Barra de energia nas duas abas; clique para trocar entre porcentagem e unidades.

## Instalar

Copie `GameData/Relab` para a pasta `GameData` do jogo. Requer ModuleManager.

## Compilar

`build.ps1` usa o compilador do .NET Framework e as DLLs do jogo. Use `-Ksp` para indicar a pasta do KSP.
