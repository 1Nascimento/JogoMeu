# Arquitetura

## Dados e autoridade

`Expedition` implementa as regras sem depender de GameObjects. `ExpeditionState` contém 480 amostras de espessura, estados das regiões e até quatro operadores. As amostras são dados de uma superfície única, não blocos visíveis. `EquipmentCatalog` é um ScriptableObject editável com cinco ferramentas. Cada operador possui seis níveis independentes por ferramenta. Preço, alcance, potência, área, energia e níveis são calculados na autoridade.

`BetaGame` adapta Input System, câmera, CharacterController, menus, áudio e apresentação ao domínio. `BetaWorld` constrói montanhas, base, contêineres, geleiras facetadas, veículos, marcadores, segunda estação e aurora. Separação futura recomendada: extrair menus e controlador de BetaGame à medida que o produto crescer.

## Gelo

`IceLandscape` define uma altura contínua por interpolação bilinear das 480 espessuras (24 × 20). A costa contém 288 amostras e a estação 192. O mapa inclui geleiras, encostas, vales e montanhas integrados na mesma malha, sem peças separadas. O host traça o calor contra essa superfície e reduz as espessuras locais segundo a influência da ferramenta. `FrozenLandscape` aplica os mesmos dados à malha e ao MeshCollider. Renderização é atualizada até cerca de 8 Hz quando o gelo muda; colisão, até cerca de 3 Hz. Não há recálculo de terreno quando nada derrete.

O shader opaco combina neve, gelo e basalto exposto por cores de vértice. Estruturas e oito descobertas esparsas já existem soterradas, sendo reveladas geometricamente pelo rebaixamento da superfície. O relevo distante e a plataforma de chegada são cenário congelado permanente, fora da meta de derretimento. Não existe simulação de fluidos. A aproximação por heightfield não permite túneis, cavernas escaváveis ou saliências; isso exigirá uma solução volumétrica futura.

Recompensas por gelo usam diferenças de limiares inteiros, evitando perda de frações por frame. Descobertas são pagas apenas na transição para zero. Metas usam volume original ponderado pelo tamanho. A resistência afeta energia térmica necessária, não o volume usado no cálculo de conclusão.

## Rede

`LanSession`: TCP direto usando bibliotecas do .NET incluídas na Unity. Não foram instaladas dependências externas. Escolha inicial reduz necessidade de serviços/credenciais; custo: transporte próprio experimental exige revisão e testes adicionais antes de uso comercial. Interface de plataforma e voz reservam pontos de integração; não há implementação Steam nem captura de voz.

Mensagens JSON UTF-8 com tamanho prefixado e protocolo versionado. Conexão recebe identidade do host. O cliente envia intenção de aquecimento, postura, compras e interação; nunca valores monetários, potência ou IDs de gelo escolhidos. Host valida e envia snapshots a 5 Hz. Movimento envia a 20 Hz; avatares são interpolados. Limites de tamanho e frequência reduzem abusos. TCP síncrono tem timeout curto para envio, mas ainda pode provocar pausas sob rede adversa. Deltas, transportes Steam/UDP e autenticação são evolução futura.

## Persistência

JSON versão 2, validação de schema e valores, escrita temporária e substituição atômica com backup do arquivo anterior. Arquivos versão 1 são convertidos preservando dinheiro, equipamentos, melhorias, coleção e porcentagem de cada região; a distribuição espacial antiga é convertida em cobertura média no novo mapa. O operador volta à base para evitar surgir dentro de montanhas. O nome físico do arquivo permanece expedition-v1.json para localizar saves existentes. Settings ficam em arquivo independente. Perfis convidados persistentes continuam pendentes. Protocolo de rede 2 rejeita executáveis da versão anterior.

## Automação

BetaBuilder gera ponto de entrada e catálogo somente se ausentes, configura URP e cenas do build, valida, testa e compila Windows x64. BetaAutomation permite consumir `Temp/melt-build.request` pelo editor aberto; não fecha processos e não apaga locks. Esse mecanismo só executa a operação fixa de build, sem executar conteúdo arbitrário do arquivo.
