Analise o projeto atual do MeltAntarctica, desenvolvido na Unity 6, e implemente as seguintes melhorias.

Antes de começar, crie um checkpoint no Git, preservando todo o progresso atual. Não recrie o projeto, não remova funcionalidades existentes e não altere sistemas que já funcionam sem necessidade.

# 1. Diferenciação visual entre neve e gelo

Atualmente, o gelo está muito misturado com a neve, dificultando a identificação visual dos dois materiais.

Corrija esse problema.

## Neve

- Coloração predominantemente branca.
- Material opaco e fosco.
- Textura granulada e natural.
- Aparência macia e acumulada.
- Reflexos discretos.
- Camada superficial claramente identificável.

## Gelo

- Coloração azul-clara ou azul-glacial.
- Aparência sólida e compacta.
- Rachaduras internas e superficiais.
- Reflexos mais evidentes.
- Translucidez moderada, quando tecnicamente viável.
- Textura completamente diferente da neve.

A neve deve cobrir o gelo naturalmente, mas os dois materiais precisam ser facilmente distinguíveis.

Quando a neve for removida, o gelo abaixo deve aparecer claramente.

Preserve a ambientação externa atual, a iluminação, a atmosfera da Antártida e o formato geral das montanhas.

Não resolva o problema apenas alterando as cores. Trabalhe também os materiais, texturas, shaders e propriedades das superfícies.

# 2. Correção da locomoção dos robôs aspiradores

Atualmente, os robôs aspiradores não conseguem alcançar a neve localizada no topo das montanhas porque encontram gelo em suas bases.

Implemente um sistema de escalada autônoma.

O robô aspirador deve conseguir utilizar superfícies de gelo como caminho para alcançar a neve, sem quebrar, derreter ou aspirar esse gelo.

Seu comportamento deve seguir esta sequência:

1. Identificar a neve disponível dentro da área de trabalho.
2. Calcular um caminho até a neve.
3. Escalar a superfície da montanha, mesmo que ela seja composta por gelo.
4. Alcançar a camada de neve.
5. Aspirar exclusivamente a neve.
6. Procurar automaticamente a próxima região com neve.
7. Retornar à estação quando estiver cheio ou precisar recarregar.
8. Descarregar, recarregar e retornar automaticamente ao trabalho.

Adicione pequenos propulsores auxiliares para situações em que a inclinação impossibilite a escalada convencional.

Os propulsores devem servir como auxílio de locomoção, não como substituição permanente da escalada.

O robô deve acompanhar a inclinação das superfícies de maneira natural, com animações coerentes.

Não permita que atravesse montanhas, teletransporte ou flutue sem justificativa visual.

Caso o terreno seja modificado durante o trabalho, recalcule automaticamente a rota.

Ao encontrar gelo sem neve, procure outra região válida dentro da área autorizada.

O jogador não deve precisar corrigir manualmente a rota do robô.

# 3. Mapa interativo de gerenciamento de automação

Substitua ou aprimore o sistema atual de marcação das áreas de trabalho dos robôs.

Ao selecionar a opção de definir área de trabalho, abra uma interface de mapa interativo em tela cheia, mostrando o mundo atual em visão superior.

O mapa deve representar o terreno real da partida, incluindo:

- Montanhas.
- Neve.
- Gelo.
- Áreas já limpas.
- Central de comandos.
- Máquinas.
- Usinas.
- Esteiras.
- Estações de descarga.
- Robôs.

Não utilize uma imagem estática que deixe de representar o mundo conforme o terreno é modificado.

O mapa deve acompanhar as alterações realizadas pelos jogadores e pelos robôs.

# 4. Controles do mapa

Implemente os seguintes controles:

- Scroll do mouse para aproximar e afastar o mapa.
- Arrastar com o mouse para navegar.
- Botão esquerdo para posicionar a área de trabalho.
- Controle ajustável para aumentar ou diminuir o raio do círculo.
- Botão para confirmar a área.
- Botão para cancelar.
- ESC para fechar o mapa.

O zoom deve ser suave e permitir visualizar tanto regiões pequenas quanto grandes extensões do mundo.

# 5. Marcação circular da área de trabalho

Ao selecionar um robô, permita definir sua área de trabalho diretamente pelo mapa.

O jogador deve conseguir:

- Posicionar um círculo em qualquer região válida.
- Alterar o tamanho do círculo.
- Visualizar a área antes de confirmar.
- Reposicionar a área posteriormente.
- Identificar qual robô está associado àquela região.

O círculo deve possuir preenchimento semitransparente e bordas claramente visíveis.

Utilize cores diferentes para cada categoria:

- Azul: robôs aspiradores.
- Laranja: robôs quebradores.
- Vermelho: robôs derretedores.

Permita que vários robôs trabalhem na mesma região, mas implemente um sistema de distribuição de tarefas para evitar que tentem remover simultaneamente o mesmo volume de material.

# 6. Comportamento dentro da área marcada

O círculo representa uma área horizontal do mundo, abrangendo todas as alturas do terreno dentro de seus limites.

Portanto, se existir uma montanha dentro do círculo, o robô deve conseguir trabalhar em toda a sua altura.

O aspirador deve remover exclusivamente neve.

O quebrador deve procurar gelo sólido, respeitando seu sistema de coleta.

O derretedor deve remover neve e gelo, respeitando as propriedades de cada material.

Os robôs devem permanecer trabalhando dentro da área selecionada até que todo o material compatível seja removido.

Permita que saiam da área para retornar às estações, descarregar e recarregar.

Depois, devem voltar automaticamente.

# 7. Informações disponíveis no mapa

Ao selecionar um robô, mostre:

- Nome e modelo.
- Tipo de robô.
- Estado atual.
- Porcentagem da bateria.
- Capacidade de armazenamento.
- Área de trabalho.
- Progresso de limpeza.
- Estação associada.

Mostre também a posição atual do robô através de um ícone que acompanhe sua movimentação.

Adicione opções para editar a área, iniciar, pausar e cancelar o trabalho.

Quando a área estiver concluída, mostre uma indicação visual de conclusão.

# 8. Design da interface

Crie uma interface inspirada em sistemas modernos de monitoramento por satélite e gerenciamento de expedições científicas.

Utilize uma identidade tecnológica, limpa e profissional.

Adicione:

- Indicadores de zoom.
- Coordenadas.
- Bússola.
- Legenda dos equipamentos.
- Ícones próprios.
- Animações suaves.
- Fontes legíveis.
- Contornos de seleção.

Evite interfaces genéricas, botões desproporcionais e excesso de informações.

# 9. Desempenho, salvamento e multiplayer

Otimize a representação do mapa para não prejudicar o FPS.

Evite renderizar continuamente todo o mundo em resolução elevada apenas para manter o mapa atualizado.

Salve as áreas de trabalho selecionadas, as associações dos robôs e o progresso das tarefas.

No multiplayer, sincronize as áreas de trabalho e as alterações relevantes com os demais jogadores, respeitando a autoridade da partida.

Não permita duplicação de recursos quando vários robôs estiverem trabalhando juntos.

# 10. Testes obrigatórios

Teste efetivamente na Unity 6:

- Uma montanha de gelo coberta por neve.
- Um aspirador posicionado na base dessa montanha.
- A escalada automática até a neve.
- A remoção exclusiva da neve.
- A preservação do gelo abaixo.
- O retorno automático à estação.
- O zoom e a navegação pelo mapa.
- A marcação de áreas circulares.
- A alteração de áreas durante o trabalho.
- Vários robôs trabalhando simultaneamente.
- A atualização do mapa conforme o terreno é removido.

Não considere a implementação concluída apenas porque os scripts compilam.

Informe quais funcionalidades foram implementadas, quais arquivos foram alterados, quais testes foram executados e quais limitações ainda existem.