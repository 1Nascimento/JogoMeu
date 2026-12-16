# Arquitetura

## Dados e autoridade

`Expedition` implementa as regras sem depender de GameObjects. `ExpeditionState` contém 4.096 trechos de espessura (64 × 64), estados das regiões e até quatro operadores. `EquipmentCatalog` é um ScriptableObject editável com cinco ferramentas. Cada operador possui seis níveis independentes por ferramenta. Preço, alcance, potência, área, energia e níveis são calculados na autoridade.

`BetaGame` adapta Input System, câmera, CharacterController, menus, áudio e apresentação ao domínio. `BetaWorld` constrói montanhas, base, contêineres, geleiras facetadas, veículos, marcadores, segunda estação e aurora. Separação futura recomendada: extrair menus e controlador de BetaGame à medida que o produto crescer.

## Gelo

`IceLandscape` define o terreno de 192 × 192 m (36.864 m² de degelo), com 4.096 trechos de 3 × 3 m. Cada topo segue a mesma função de relevo para compor uma superfície contínua inicialmente. Durante o degelo, cada trecho rebaixa sua altura até o solo; faces laterais cobrem as diferenças de altura entre vizinhos, permitindo cortes visíveis sem buracos na malha. Um trecho com remaining = 0 tem altura de solo e deixa de ser alvo de calor. A validação acontece antes de consumir energia e antes de calcular recompensas.

`FrozenLandscape` agrupa o terreno em 64 setores de malha. Frações visuais interpolam exponencialmente até o estado autoritativo; os setores alterados e seus vizinhos são atualizados por frame, e apenas colisões sujas são refeitas, no máximo a cada 0,1 s. Trechos finalizados convergem exatamente a zero. Vapor com textura circular original, brilho térmico e HUD mostram a parte atingida e sua porcentagem restante; o HUD indica área limpa ao terminar.

O shader opaco combina ruído procedural, neve, gelo e solo mineral exposto por cores de vértice; usa luz direcional e sombras URP. Estruturas e oito descobertas esparsas já existem soterradas. Paredões de neve de aproximadamente 32 a 48 m delimitam o perímetro e uma crista de neve obstrui a passagem principal à segunda região até seu desbloqueio. Essas superfícies visíveis têm MeshCollider. Foram removidas as travas de coordenadas no controlador e a rejeição de movimento por fronteira regional. Limites amplos de sanidade continuam na rede para rejeitar posições inválidas, fora do perímetro normalmente acessível. Não há simulação de fluidos, túneis ou saliências.

Recompensas por gelo usam diferenças de limiares inteiros, evitando perda de frações por frame. Descobertas são pagas apenas na transição para zero. Metas usam volume original ponderado pelo tamanho. A resistência afeta energia térmica necessária, não o volume usado no cálculo de conclusão.

## Rede

`LanSession`: TCP direto usando bibliotecas do .NET incluídas na Unity. Não foram instaladas dependências externas. Escolha inicial reduz necessidade de serviços/credenciais; custo: transporte próprio experimental exige revisão e testes adicionais antes de uso comercial. Interface de plataforma e voz reservam pontos de integração; não há implementação Steam nem captura de voz.

Mensagens JSON UTF-8 com tamanho prefixado e protocolo 3. Conexão recebe identidade do host. O cliente envia intenção de aquecimento, postura, compras e interação; nunca valores monetários, potência ou IDs de gelo escolhidos. Host valida e envia snapshots a 5 Hz. `NetSnapshot` transmite apenas as 4.096 frações e estados dinâmicos, em vez de repetir posições e geometria estática; isso mantém os frames abaixo do limite de 128 KiB. A configuração estática é reconstruída pelo cliente da mesma versão. Movimento envia a 20 Hz; avatares são interpolados. Limites de tamanho e frequência reduzem abusos. TCP síncrono ainda pode provocar pausas sob rede adversa. Deltas, transportes Steam/UDP e autenticação são evolução futura.

## Persistência

JSON versão 3, com validação, substituição atômica e backup. Saves 1 e 2 são convertidos preservando dinheiro, ferramentas, melhorias, coleção e porcentagem regional; a distribuição espacial anterior é convertida em cobertura média no mapa ampliado. O operador volta à base. Dentro do schema 3, trechos limpos são salvos como zero e permanecem limpos após carregar. O arquivo permanece expedition-v1.json para localizar saves existentes. Perfis convidados persistentes continuam pendentes. Todos os participantes precisam da build de protocolo 3.

## Automação

BetaBuilder gera ponto de entrada e catálogo somente se ausentes, configura URP e cenas do build, valida, testa e compila Windows x64. BetaAutomation permite consumir `Temp/melt-build.request` pelo editor aberto; não fecha processos e não apaga locks. Esse mecanismo só executa a operação fixa de build, sem executar conteúdo arbitrário do arquivo.
