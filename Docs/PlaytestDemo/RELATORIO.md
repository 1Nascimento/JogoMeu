# Observação interativa da demo — 18/12/2026

Foram abertas duas sessões novas da demo na build de teste mais recente, entre aproximadamente 22:50 e 22:58. A primeira partiu do menu; a segunda usou a opção existente `-expeditionMapPreview` para observar o mapa. Não foram usados os saves pessoais nem alterado código nesta rodada. As instâncias de teste foram encerradas e a Unity original permaneceu aberta.

Build observada: `.validation-project/Builds/Windows/MeltAntarctica.exe`. Identificador da DLL de jogo: `7D4264858B77E43662995588B8841EDDC7DEAF9843BE6E31AA9D5D0C4C4A729C`.

## Problemas visuais reproduzidos

1. **Menu:** o título “Mundo de demonstração” invade a descrição abaixo. Ocorre antes de entrar na demo. [Print](01-menu-texto-sobreposto.jpg).
2. **Neve/gelo:** a montanha à direita apresenta grandes manchas azuis dispostas em faixas geométricas repetidas. Há um padrão semelhante, menor, à esquerda. A imagem comprova o resultado visual; não determina sozinha se a origem é classificação de material, interpolação ou textura. [Print](02-neve-com-manchas-geometricas.jpg).
3. **Mapa:** identificadores de máquinas e ícones se sobrepõem, inclusive em zoom aproximado de 2,1×. Rótulos claros sobre o terreno branco ficam pouco legíveis. [Visão geral](05-mapa-icones-e-textos-sobrepostos.jpg), [após zoom e arrasto](06-mapa-identificadores-ilegiveis.jpg).
4. **Gestão:** a linha de ajuda/resumo inferior fica fora do fundo do painel, desenhada sobre o mundo e o equipamento em primeira pessoa. [Print](07-gestao-resumo-fora-do-painel.jpg).

## Comportamentos que precisam de confirmação adicional

- **Contato do aspirador com o solo:** houve uma sequência em que um aspirador à direita aparentou ficar suspenso e mudar de inclinação acima de terreno plano. Prints separados por sete segundos: [primeiro](03-robo-suspenso-durante-deslocamento.jpg), [segundo](04-robo-continua-suspenso.jpg). A sequência é evidência visual para investigar pose/apoio; não confirma a causa nem prova suspensão permanente.
- **Aspirador avançado #21:** permaneceu uma parte longa da observação com carga/progresso zero, alternando planejamento e deslocamento. Mais tarde houve deslocamento no mapa e queda de bateria de 85% para 78%. Portanto, não foi confirmado travamento permanente. [Estado na gestão](08-aspirador-avancado-sem-coletar.jpg), [estado final no mapa](09-aspirador-avancado-observacao-final.jpg).

## Verificações positivas e limites

O reservatório #12 acumulou 3.000 L reais; a venda permaneceu em zero sem autorização. O aspirador básico exibiu retorno com neve. Zoom, arrasto, cancelamento de prévia e retorno à gestão responderam aos cliques do mouse.

Os atalhos enviados pela automação não responderam na primeira sessão; isso não foi classificado como bug de teclado do jogo, porque pode ser uma limitação da entrada automatizada. O mapa foi então aberto pela opção de prévia existente. Não foi feita medição de frame pacing nem conclusão sobre ausência de stuttering.

Os nove prints são capturas originais da janela do jogo, sem cortes, anotações ou alteração de conteúdo. Foram preservados em JPEG, formato retornado pela captura. Este relatório registra observações; não é uma entrega de correções.
