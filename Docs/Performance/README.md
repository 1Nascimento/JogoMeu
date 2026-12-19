# Desempenho, água e recarga

Revisão local de 18-12-2026, sobre 664f588. As mudanças estão nas origens runtime do jogo; não dependem de editar uma cena salva.

## Água

Os indicadores sobre as máquinas e o painel B distinguem água limpa e água bruta em estoque. O purificador também mostra litros purificados acumulados, pois seu estoque instantâneo pode ficar em zero ao encaminhar a produção. Seu pequeno visor usa os mesmos dados. Os campos adicionais são opcionais no save: `MachineState.processedLitres` e `waterReserve`.

O terminal agora acumula água sem vender sozinho, inclusive em saves antigos que tinham venda automática ligada. Aproxime-se dele, abra B, selecione o terminal e pressione **Vender lote disponível**. O comando autoriza somente o volume disponível naquele momento, incluindo lotes previamente enviados pelos reservatórios; a venda respeita a velocidade e a energia da máquina. Água que chegar depois não amplia o lote autorizado. O botão mostra o volume restante e fica indisponível até concluir o lote. Autorização e estoque persistem no save. Quando o terminal enche, o fluxo para ele é limitado pela capacidade e os reservatórios a montante acumulam água.

A reserva especial de 250 L foi removida da preparação da demo. Os estoques continuam reais e finitos. `pendingSaleLitres` é opcional em saves antigos, começando em zero; a antiga flag `autoSell` é ignorada e desativada pela simulação.

## Robôs

Robôs carregados podem voltar para recarga antes de descarregar quando a reserva de bateria exige isso. Cada doca carrega o robô fisicamente presente, inclusive se a ordem dos identificadores não corresponder à ordem das docas. Ocupantes mantêm seu posto, robôs cheios liberam a doca e veículos ociosos tentam afastar-se do corredor. Um robô carregado e com bateria cheia no ponto de entrega não entra repetidamente na saída da doca. Não há teletransporte nem recarga a distância; usina sem energia e caminho bloqueado continuam impedindo a operação.

## Tempo dos quadros

- Malhas volumétricas reutilizam buffers e meshes. Três assinaturas de malhas anteriores à otimização continuam iguais.
- Reconstrução visual e colisões do terreno têm fila, com padrão de dois chunks e alvo de 4 ms por quadro no Inspector de `VolumetricLandscape`. O alvo é verificado entre chunks; um chunk individual pode ultrapassá-lo. A sincronização forçada usada na criação/validação continua completa.
- Fragmentos esperam apenas as colisões locais relevantes, sem ficarem suspensos por alterações distantes contínuas.
- A mesma rota de tubulação é reutilizada pela simulação e pelo visual. Cache de 100 ms, invalidado por alterações nas máquinas e colisões locais; testes mantêm paredes efetivas como bloqueio.
- Navegação tenta caminho direto apoiado antes de A*. Em runtime, buscas são retomadas entre quadros, com alvo compartilhado de 2 ms, verificado a cada 16 passos diretos ou 32 expansões. Um lote individual pode ultrapassar o alvo. Limites de busca, apoio, inclinação e verificações de colisão foram preservados. Candidatos de trabalho são retidos enquanto a busca aguarda processamento.
- Textos e indicadores numéricos atualizam a 5 Hz; animações continuam por quadro. Consultas físicas usam buffers reutilizados, com fallback quando estes lotam.
- Configurações → Mostrar FPS exibe FPS e ms, atualizados a 4 Hz. Aplicar e salvar persiste a opção. Limite de FPS e VSync continuam disponíveis separadamente.

Não foram alterados formatos das montanhas, materiais, clima, resolução padrão nem opções gráficas globais para produzir o ganho.

## Medição e limites

`before.json` registra a referência anterior às otimizações. `after-initial.json` registra a primeira rodada de otimizações, antes das correções finais de água, recarga e navegação incremental. Não devem ser confundidos com a revisão final.

`after.json` registra a revisão de desempenho anterior à mudança para venda manual: três amostras de 10 segundos, totalizando 4.542 quadros medidos, após aquecimento. Nenhum quadro medido acima de 33,33 ms, 50 ms ou 100 ms. A criação inicial do mundo e os intervalos de aquecimento não entram nesses números. Este benchmark não foi repetido para a alteração de venda manual.

| Posição | P99 anterior | P99 final | Máximo final | Alocação média anterior → final |
| --- | ---: | ---: | ---: | ---: |
| Linha de água | 45,71 ms | 14,22 ms | 22,72 ms | 3.188.210 → 39.046 bytes/quadro |
| Pátio dos robôs | 75,00 ms | 15,43 ms | 22,06 ms | 3.598.121 → 40.664 bytes/quadro |
| Central | 67,76 ms | 13,64 ms | 16,65 ms | 2.966.322 → 39.794 bytes/quadro |

P99 é o tempo abaixo do qual ficaram 99% dos quadros da amostra. Máximo e contagens de picos não foram registrados na referência anterior; não há comparação inventada para essas métricas. São execuções separadas e curtas, sem garantia de ausência de travadas em sessões longas ou em outro computador.

O diagnóstico `-benchmarkPerformance` executa três posições da demo em 1280×720, qualidade 2, sem limite de FPS/VSync somente nesse diagnóstico. Salva média, percentis e marcadores CPU em `Builds/TestResults/Performance/after.json`. A revisão final também registra máximo e contagens acima de 33/50/100 ms. Computador medido: Ryzen 7 5700X3D, GTX 1060 3 GB, Unity 6000.7.0f1. O player é executado em janela oculta. Contadores de batches/triângulos retornaram zero: estes resultados não comprovam desempenho GPU em uma janela visível, nem substituem playtest prolongado. O Editor principal permanece aberto e pode interferir nas medidas.

Não houve inspeção visual interativa do novo marcador ou dos textos nesta revisão. Os testes executam o mundo e conferem valores reais, colisões e recarga; não equivalem à avaliação visual da interface.
