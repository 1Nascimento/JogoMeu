# Arquitetura

## Dados e autoridade

`Expedition` implementa as regras sem depender de GameObjects. `ExpeditionState` contém a malha lógica de 84 chunks, estados das regiões e até quatro operadores. `EquipmentCatalog` é um ScriptableObject editável com cinco ferramentas. Cada operador possui seis níveis independentes por ferramenta. Preço, alcance, potência, área, energia e níveis são calculados na autoridade.

`BetaGame` adapta Input System, câmera, CharacterController, menus, áudio e apresentação ao domínio. `BetaWorld` constrói montanhas, base, contêineres, geleiras facetadas, veículos, marcadores, segunda estação e aurora. Separação futura recomendada: extrair menus e controlador de BetaGame à medida que o produto crescer.

## Gelo

Chunks irregulares de 54 triângulos laterais mais topo, com geometria facetada original e shader URP transparente. O volume restante determina escala pela raiz cúbica. Transparência e escala variam progressivamente. BoxColliders acompanham a escala; chunks esgotados são desativados. Objetos internos ficam visíveis antes de sua recuperação final. Não existe simulação de fluidos. Partículas são limitadas a 80 e reutilizadas por um único emissor.

Recompensas por gelo usam diferenças de limiares inteiros, evitando perda de frações por frame. Descobertas são pagas apenas na transição para zero. Metas usam volume original ponderado pelo tamanho. A resistência afeta energia térmica necessária, não o volume usado no cálculo de conclusão.

## Rede

`LanSession`: TCP direto usando bibliotecas do .NET incluídas na Unity. Não foram instaladas dependências externas. Escolha inicial reduz necessidade de serviços/credenciais; custo: transporte próprio experimental exige revisão e testes adicionais antes de uso comercial. Interface de plataforma e voz reservam pontos de integração; não há implementação Steam nem captura de voz.

Mensagens JSON UTF-8 com tamanho prefixado e protocolo versionado. Conexão recebe identidade do host. O cliente envia intenção de aquecimento, postura, compras e interação; nunca valores monetários, potência ou IDs de gelo escolhidos. Host valida e envia snapshots a 5 Hz. Movimento envia a 20 Hz; avatares são interpolados. Limites de tamanho e frequência reduzem abusos. TCP síncrono tem timeout curto para envio, mas ainda pode provocar pausas sob rede adversa. Deltas, transportes Steam/UDP e autenticação são evolução futura.

## Persistência

JSON versão 1, validação de schema e valores, escrita temporária e substituição atômica com backup do arquivo anterior. Recuperação tenta principal e backup. Settings ficam em arquivo independente. Migrações futuras devem ser adicionadas antes de incrementar versão. Arquivos futuros de perfis convidados devem usar identidade persistente autenticada, em vez dos slots atuais. O slot do host é restaurado; convidados não reaproveitam dados de terceiros.

## Automação

BetaBuilder gera ponto de entrada e catálogo somente se ausentes, configura URP e cenas do build, valida, testa e compila Windows x64. BetaAutomation permite consumir `Temp/melt-build.request` pelo editor aberto; não fecha processos e não apaga locks. Esse mecanismo só executa a operação fixa de build, sem executar conteúdo arbitrário do arquivo.
