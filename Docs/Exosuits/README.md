# Exoesqueletos com mãos térmicas

Os dois exoesqueletos derretem gelo usando fogo simultâneo nas duas palmas. Não possuem ataque mecânico, broca, coroa de impacto ou coleta de gelo. A coleta manual com F é bloqueada pelo host enquanto o traje está equipado. Cargas obtidas anteriormente são preservadas.

| Traje | Preço | Bateria | Calor total | Alcance | Raio térmico |
|---|---:|---:|---:|---:|---:|
| EX-1 Demolidor | $45.000 | 360 | 370 | 18 m | 6 m |
| EX-2 Colosso | $110.000 | 900 | 820 | 24 m | 7,5 m |

Balanceamento de progressão: o avançado custa 2,44× o básico e entrega 2,22× o orçamento térmico total. Consumo de fogo: 24/36 unidades por segundo; carga cheia dura 15/25 s sem propulsão. Os propulsores têm consumo adicional. Medições históricas abaixo não representam esta revisão; consulte Docs/Balanceamento/README.md para os testes atuais.

O calor total é dividido entre as duas palmas. Cada jato verifica o caminho e os obstáculos usando o sistema térmico existente; a resistência da neve/gelo e a contabilização dos relatórios permanecem nesse sistema. Não há extração mecânica.

Compre no balcão de equipamentos da central, em **EXO · EXOESQUELETOS**. Use **6/7** para equipar, **X** para guardar, **mouse segurado** para fogo nas duas mãos, **Espaço segurado** para propulsão e **R** para recarregar.

## Modelos e enquadramento

As mãos têm palmas com emissores cerâmicos embutidos, quatro dedos com três falanges, polegar articulado, juntas, tendões aparentes, microatuadores, contatos de diagnóstico e pequenas proteções removíveis. O avançado acrescenta dissipadores compactos. Não há canhões ou carcaças grandes nos antebraços em primeira pessoa. As mãos ficam abaixo da mira, com um pequeno movimento de caminhada e articulação dos dedos ao disparar.

A armadura do corpo tem silhueta humana esguia: cada membro é uma forma anatômica lisa e as placas são recortes dessa mesma superfície, levantados poucos milímetros. O EX-1 é laranja e grafite, com visor em fenda única, luz vertical no peito e propulsores nas panturrilhas. O EX-2 é branco e petróleo, com viseira alta, duas barras de luz, ombros em camadas e mais dois propulsores nas costas. Na base os trajes ficam com os braços abaixados; pilotados, levantam as palmas. As peças estáticas são combinadas por material, preservando os dedos e as articulações animadas. O desenho é original do projeto e não deve copiar capacete, reator ou cores de personagens existentes.

## Teste ao vivo

`Tools/Watch-ExosuitTests.ps1` abre a versão em `Builds/ExosuitTest` com o argumento `-exosuitLiveTest`. A janela de 800 × 450 é somente observação: não controla o personagem, não captura o cursor, não grava vídeo nem imagens e não se torna jogável ao terminar. Usa uma expedição temporária, sem carregar o save pessoal nem alterar a demo.

O cenário verifica dois emissores, ocupação das mãos menor que 18% da imagem, centro da mira livre, derretimento efetivo, carga de gelo inalterada, recusa da coleta manual, propulsão, pouso, colisão, salvamento e snapshot serializado. O resultado é `EXOSUIT_LIVE_PASSED` em `Logs/exosuit-spectator-player.log`. A checagem de snapshot não equivale a testar quatro computadores conectados.

Validação executada no jogo Windows em 19/12/2026, concluída às 04:12: os dois trajes apresentaram dois emissores e zero gelo coletado. O Demolidor derreteu 28,46 m³ e o Colosso 85,31 m³ nas etapas de oito segundos deste cenário. Os retângulos projetados das duas mãos somaram 14,13% e 15,32% da imagem, respectivamente; ficaram abaixo da metade vertical e fora do centro horizontal da mira. Essa medição inclui os espaços vazios dentro dos retângulos, não é uma contagem de pixels opacos. O enquadramento e as duas chamas foram conferidos visualmente durante a execução. Propulsão, pouso, colisão, persistência e snapshot passaram; o log terminou com `EXOSUIT_LIVE_PASSED`, sem exceções registradas. Os volumes dependem da geometria, bateria e duração desta etapa, e não representam uma taxa universal.

## Arquivos

- `Equipment/Exosuits.cs`: especificações, compra, equipamento e simulação térmica autorizada pelo host.
- `Equipment/ExosuitHands.cs`: mãos robóticas e emissores embutidos.
- `Equipment/ExosuitModels.cs` e `ExosuitArmour.cs`: montagem, placas e capacetes.
- `Equipment/ExosuitForm.cs`: formas do corpo, geração das placas e acabamentos dos trajes.
- `Equipment/ExosuitVisual.cs`: duas chamas, dedos, áudio e propulsores.
- `Equipment/BetaExosuits.cs`: comandos, loja, enquadramento e visor de observação.
- `Equipment/ExosuitLiveValidation.cs`: teste real em execução.
- `Equipment/RemoteExosuits.cs`: apresentação dos outros jogadores.
- `Core/Expedition.cs`, `Core/BetaGame.cs`, `World/BetaWorld.cs`: integração com estado, partida, relatórios e salvamento.
