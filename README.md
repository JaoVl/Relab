<div align="center">

# Relab

**O laboratório do KSP sem espera, e a ciência indo de nave em nave.**

Kerbal Space Program 1.12.5 · Português e inglês

<img src="docs/lab.gif" width="800" alt="Aba Lab: o tempo acelera enquanto as bolhas levam a ciência do frasco até o átomo">

</div>

O Relab junta duas coisas em uma janela só:

- **Lab** acelera o tempo até o laboratório encher, para, envia a ciência e repete até a meta que você escolher.
- **Relay** manda experimentos de uma nave para outra, passando pelos seus satélites.

## Lab

Escolha a meta e deixe o laboratório trabalhar:

| Meta | O que faz |
|---|---|
| **Até encher** | Para quando o laboratório ficar cheio |
| **Metade dos dados** | Trabalha até gastar metade dos dados |
| **Otimizado** | 85% da ciência em menos de 1/3 do tempo |
| **Até acabar os dados** | Vai até o fim |

- O warp para sozinho antes de manobras, trocas de astro e alarmes do jogo.
- Se faltar energia para enviar pela antena, ele recarrega a bateria e tenta de novo.
- Os experimentos guardados na nave aparecem na lista: marque quais viram dado.

Quando a ciência sai pela antena, o átomo gira mais rápido quanto mais perto de 100%. Se o envio falhar, ele trava e volta como uma mola.

<div align="center">
<img src="docs/ciencia.gif" width="760" alt="O átomo solta ondas e gira cada vez mais rápido enquanto a ciência é enviada">
</div>

## Relay

A ciência vai em pacotes, e o mapa mostra por onde ela passa.

<div align="center">
<img src="docs/relay.gif" width="800" alt="Envio de uma nave na Mun para outra em Kerbin, por dois satélites ao mesmo tempo">
</div>

O Relab sugere o caminho de sinal mais forte, evitando passar pela superfície. Para mudar a rota, clique nos satélites:

<div align="center">
<img src="docs/rotas.gif" width="800" alt="Clicar nos satélites do mapa troca a rota do sinal">
</div>

- **Mais satélites, mais velocidade.** Os pacotes se dividem por até três caminhos, até o limite da antena de quem envia.
- **O trecho mais lento manda.** Cada satélite aguenta o que a antena de relay dele aguenta.
- **Nada se perde.** O experimento só sai da nave depois de chegar inteiro. Sinal fraco só deixa o envio mais lento.
- **De qualquer lugar.** No Centro Espacial e na Estação de Rastreamento você escolhe qual nave envia, mesmo distante.

Passe o mouse em um experimento para enviar só ele, ou marque os que quiser. Sem nada marcado, vão todos.

<div align="center">
<img src="docs/experimentos.png" width="450" alt="Lista de experimentos com as opções Enviar só este e Marcar">
</div>

<details>
<summary><b>O que pode parar um envio</b></summary>
<br>

- O envio gasta a energia da antena e continua mesmo com a janela fechada.
- Acima de 1x de warp ele pausa, e volta quando o tempo normaliza.
- Sem energia, sinal ou antena por 3 segundos, ele é cancelado e um aviso diz o motivo.

</details>

## Instalar

1. Instale o [ModuleManager](https://github.com/sarbian/ModuleManager).
2. Copie a pasta `GameData/Relab` para a pasta `GameData` do jogo.

O manual fica dentro do próprio jogo, na KSPedia, categoria **Relab**.

## Compilar

```powershell
.\build.ps1 -Ksp "C:\caminho\do\Kerbal Space Program"
```

O script usa o compilador do .NET Framework e as DLLs do próprio jogo.
