# Relatório de testes

## Tráfego e lotes do reservatório — 18-12-2026

**75/75 Edit Mode e 18/18 Play Mode** aprovados. XMLs finais em `Docs/Validation/traffic-EditMode.xml` e `traffic-PlayMode.xml`. Novas regressões: seis robôs em duas docas por 240 s simulados, aproximação de doca reservada sem apropriação por um veículo passando ao lado, retomada de trabalho marcado após recarga, envio persistido e venda de 5.000 L com capacidade instantânea de 2.000 L, sem venda espontânea nem perda/duplicação.

Na demo com colisões reais, os seis veículos foram iniciados no limiar de reserva de retorno. **6/6 recarregaram, 6/6 saíram e 6/6 retomaram trabalho.** Operação completa separada confirmou coleta, entrega, processamento, recarga, calor e reconstrução do mundo, com mais de 14 m³ extraídos em vários ciclos. A linha de água conservou os estoques no save/reload e reconstruiu 12/12 conexões. Detalhes, tentativas que revelaram bloqueios adicionais e limitações em [Docs/AutomationTraffic/README.md](Docs/AutomationTraffic/README.md).

Não houve avaliação visual interativa do painel nem novo benchmark de FPS. Ajuste final de posição dos resumos evita a área dos botões; compilado na build. As medições e demais evidências das seções seguintes são históricas e pertencem às revisões indicadas.

Build Windows final concluída com sucesso, 38 verificações BetaTests aprovadas, copiada para `Builds/Windows`. DLL copiada conferida contra a saída produzida. Resumo em `Docs/Validation/traffic-summary.txt`.

## Venda manual de água — 18-12-2026

**71/71 Edit Mode** e **1/1 cenário Play Mode direcionado** aprovados. XMLs em `Docs/Validation/manual-sale-EditMode.xml` e `manual-sale-PlayMode.xml`. O teste novo verifica save antigo com `autoSell=true`, recusa de autorização à distância, recusa de nova autorização enquanto há lote ativo, persistência da autorização e preservação da água chegada após o pedido. Os testes anteriores de demo e conservação foram adaptados para solicitar venda explicitamente.

Na demo executada, nenhuma água foi vendida nos primeiros 60 s simulados. Depois, comandos reais autorizaram os estoques dos dois terminais; o processamento continuou por 20 s, com energia e velocidade normais. Produção, purificação, venda autorizada, estoque limpo positivo, 12 conexões e conservação ao salvar/recarregar foram conferidos. Não há reserva especial de 250 L na nova preparação da demo. Os resultados de desempenho e os 17 testes da seção anterior pertencem à revisão anterior; o benchmark não foi repetido para esta alteração. A nova interface não recebeu inspeção visual interativa.

Build Windows atualizada com sucesso e 38 verificações BetaTests aprovadas. Copiada para `Builds/Windows`, com DLL conferida contra a saída produzida. Resumo em `Docs/Validation/manual-sale-summary.txt`.

## Desempenho, indicadores de água e recarga — 18-12-2026

**70/70 Edit Mode** e **17/17 Play Mode** aprovados na cópia isolada do projeto. XMLs finais em `Docs/Validation/performance-EditMode.xml` e `performance-PlayMode.xml`. Incluem recarga de robô carregado, docas com ordem invertida, saída de recarga versus descarga, FPS por tempo decorrido, preferências persistidas, três malhas com assinaturas anteriores preservadas, cache de tubulação com parede real, fragmentos sob alterações distantes e navegação custosa distribuída entre quadros.

Na cena da demo, após 80 s simulados: estoque real de água limpa **250 L**, purificador acumulado **3853,65675 L**, **12/12** conexões físicas e seis robôs apoiados. Save/reload conservou o volume armazenado e reconstruiu as conexões. O cenário separado de operação completa confirmou coleta, transporte, processamento, recarga, derretimento e reload. Uma tentativa anterior falhou por arredondamento negativo de aproximadamente 1,49e-8 m³ na contabilidade de neve; corrigido na origem da massa inicial e na contabilização da extração. O XML final passou com validação de save ativa.

Build Windows final concluída com sucesso em Unity 6000.7.0f1 e **38 verificações BetaTests** aprovadas; copiada para `Builds/Windows`. A DLL copiada corresponde à DLL produzida e medida. O último ajuste do painel preserva também estoque de neve/gelo e preços de venda; foi compilado na build final. Editor principal e alterações pessoais de `.vscode/settings.json` preservados.

Medições e limitações em [Docs/Performance/README.md](Docs/Performance/README.md). Não houve inspeção visual interativa dos novos textos/FPS. Teste automatizado de mundo não equivale a avaliação visual ou playtest prolongado. As medições em janela oculta são de tempo de quadros/CPU; os contadores de renderização retornaram zero e não sustentam conclusão sobre FPS visível limitado pela GPU.

Player final: diagnóstico concluído nas três posições, 4.542 quadros em 30 segundos medidos; zero quadros acima de 33,33/50/100 ms; máximo de 22,72 ms. P99 anterior → final: água 45,71 → 14,22 ms; robôs 75,00 → 15,43 ms; central 67,76 → 13,64 ms. Dados brutos em `Docs/Performance/before.json` e `after.json`. Carregamento inicial e aquecimento excluídos. Não é afirmação de eliminação universal do stuttering.

## Refinamento da expansão de água — 18-12-2026

Correção sobre o commit 720cc37. Origem runtime atualizada: reservatório alto com visor de nível, purificador com filtros/membranas, câmara térmica, tremonha, terminal, divisor e aspiradores com canister de neve. Tubos com flanges e colisões usam os mesmos bocais/traçados consultados pela transferência. Navegação aérea removida dos seis robôs; estados antigos descem sob gravidade, inclusive pausados e sem associação.

Edit Mode: **62/62** aprovados, incluindo seis casos de recuperação de robôs suspensos sem perda de bateria/carga, quatro orientações de bocais/tangentes e interrupção/conservação de água com caminho bloqueado ou nó recolhido. Testes anteriores de conservação, rede TCP, calor e progressão permaneceram aprovados.

Play Mode final: **14/14** aprovados em sessão separada (09:22:24–09:24:26 UTC). A cena principal da demonstração foi executada por 80 s simulados, com seis robôs apoiados e 12/12 conexões reconstruídas após save/reload. Também há teste de parede física bloqueando todas as rotas possíveis e da conexão voltando a ser válida ao retirar a parede. A operação anterior de compra, extração, esteira, processamento, recarga, calor e reload passou novamente. Malhas, materiais, animações e testes volumétricos existentes passaram. Durante a integração foram corrigidos um falso bloqueio por SphereCast iniciado no próprio bocal, sincronização inicial de colisões e o cruzamento dos dois dutos do divisor. As tentativas anteriores com 11/12 ligações falharam; a execução final com os 14 testes passou.

Build Windows gerada pela Unity 6000.7.0f1 em cópia isolada do projeto; zero erros e 38 verificações BetaTests aprovadas. Executável renderizado com `-captureAutomationRefinement`: produção, purificação e venda reais; 12/12 conexões; seis robôs no solo; conservação do total armazenado ao salvar/carregar. Estoques iniciais da demonstração são finitos e explicam vendas superiores à produção adicional durante o teste. Nenhum save pessoal é sobrescrito. XMLs, resumo e hashes em `Docs/Validation/refinement-*`.

As capturas novas foram inspecionadas: reservatório e purificador lado a lado, bocais/tubos unidos, demais máquinas com silhuetas próprias e veículos com rodas no terreno. As referências do usuário foram preservadas sem edição, mas não têm câmeras idênticas às capturas de diagnóstico. Modelos e materiais são os efetivamente gerados pelo jogo. O último ajuste de captura apenas aponta a câmera para a posição real de cada robô, em vez de enquadrar uma área já vazia após seu deslocamento; não altera a simulação.

Neve, terreno, montanhas, céu, clima, shaders, configuração gráfica global, ferramentas e central sem alterações nesta correção. A modificação preexistente em `.vscode/settings.json` foi preservada. Não houve novo teste de quatro PCs, benchmark de FPS ou avaliação subjetiva do áudio. Colisões são aproximadas, navegação é local e não há simulação de pressão. Detalhes e imagens em `Docs/AutomationRefinement/README.md`.

## Automação glacial — 0.6 / 17-12-2026

Unity 6000.7.0f1, Windows x64, mesma cena Beta. Validação feita numa cópia isolada do projeto, preservando a instância original do Editor e as alterações existentes do usuário. Executável final copiado para Builds/Windows. Build Succeeded, zero erros, 191.477.650 bytes; 38 verificações BetaTests aprovadas. Hashes em Docs/Validation/automation-build-hashes.json.

Test Runner: **48/48 Edit Mode** (16:24:34–16:24:41 UTC), **12/12 Play Mode** (16:12:16–16:13:40 UTC) e **2/2 testes da automação repetidos numa nova sessão do Play Mode** (16:20:28–16:21:03 UTC). A repetição usa o acabamento final com tangentes para normal maps e verifica novamente a cadeia na cena principal. XMLs automation-EditMode.xml, automation-PlayMode.xml e automation-repeat-PlayMode.xml em Docs/Validation.

Cobertura de regras: extração real com neve descartada, gelo 4× resistente, capacidade da caçamba, impossibilidade de coletar o mesmo volume novamente, ausência de crédito térmico por extração; conversão kW/kWh, geração sem desperdício com armazenamento cheio, falta de gelo/energia, estabilidade temporal, carga inicial única no recolhimento/save e dinheiro infinito restrito ao custo financeiro. Operação de 600 s verifica conservação de massa e balanço energético. Estoques/cargas/lotes passaram a double após o teste encontrar deriva por transferências repetidas em float.

Logística: trechos retos/curvos entregam lotes uma vez; depósito cheio para a correia; ligação interrompida e módulo recolhido conservam material. Caminho bloqueado e bateria vazia não teleportam nem apagam a carga. Área vazia informa conclusão e alvo alto inacessível informa bloqueio. Recuperar carga manualmente, abastecer usina zerada e reposicionar robô sem bateria na doca retoma recarga sem crédito térmico. Testes adicionais confirmam saída do robô carregado para liberar o posto (corrigiu um bloqueio real encontrado durante integração) e impedem recarga a distância vertical com o mesmo XZ.

Save e rede: round-trip mantém energia, estoques, caçambas, vínculos, área e progresso dos lotes. Snapshot inválido é rejeitado antes da mutação. TCP real com host e três peers confirma compra cobrada pela autoridade, rejeição sem dinheiro/propriedade e replicação de recursos/tarefas. O protocolo mudou para 6. Teste adicional de quatro executáveis Windows: helper PASS e saídas 0; host e clientes 2/3 observaram quatro jogadores, cliente 1 observou dois antes do encerramento. Não equivale a quatro PCs físicos nem teste de uma partida longa pela rede.

Execução renderizada do binário final, argumento -captureAutomation: collect/transport/process/recharge/melt/reload=True. Resultado desta execução controlada: **36,0000 m³ de gelo extraído**, **10,4283 m³ processado**, **14,9006 kWh gerados** e **40,6471 m³ de crédito térmico do derretedor**. O terreno da área diagnóstica é preparado pela fixture; o saldo de compra é semeado apenas nela. A simulação usa os comandos reais e Physics da cena. Save durante transporte preserva o total de material e reconstrói a operação. O teste não sobrescreve o save do usuário. Pequenas diferenças entre execuções decorrem da simulação/renderização e da reconstrução física; a conservação das transferências é verificada separadamente pelo teste determinístico de 600 s.

Arte efetivamente aplicada: seis malhas de equipamentos, onze materiais com arquivos base/normal/mask, ícones e máscara térmica. Capturas da cena executada inspecionadas após a última build: extração, descarga, modelos e retomada. Play Mode confirma materiais válidos e tangentes nas malhas com normal map, animação de cabeçote e caçamba, seis volumes visuais de carga e áudio interrompido ao pausar. Sete clipes têm nomes/sinais distintos. Gravação do listener real está em Docs/Automation/operation-audio.wav; métricas em automation-audio-summary.txt. Nenhum volume do sistema foi alterado. Não houve avaliação subjetiva de timbre pelo assistente.

Limitações verificadas: capturas de shop/control/placement IMGUI em janela oculta ficaram pretas tanto em D3D12 quanto em uma execução diagnóstica forçada D3D11. Esses arquivos não foram apresentados como evidência visual válida. A prévia relatou posição válida e cancelamento preservou o inventário; comandos de compra/operação passaram, mas composição visual dos painéis ainda precisa de revisão interativa. Modelos e terreno foram capturados por renderização offscreen real. Não houve mudança de backend/configuração gráfica global do projeto.

Não houve benchmark de FPS, playtest humano prolongado, rede adversa ou validação comercial de ritmo/visual. A* local e colliders compostos têm os limites descritos em KNOWN_ISSUES.md. Fontes TMP e ProjectSettings previamente modificados pelo usuário foram preservados e não fazem parte da alteração.

## Correção de pontas e recortes triangulares

Build Windows sem erros; 38 verificações de regras/rede aprovadas. Test Runner final: 28/28 Edit Mode e 10/10 Play Mode. Novos testes verificam malha fechada sem arestas abertas/duplicadas, orientação e área das faces, mesmos pontos/normais entre chunks e malha unificada, interpolação sem overshoot, invalidação das dependências, densidade sem inflação ao perder apoio e núcleo parcial representado até zerar. Testes de túnel, collider, fragmento em queda e material em runtime continuam aprovados.

Executável renderizado pela cena principal: cinco direções de calor removeram 95,65508 m³, com captura de etapas e aproximação. Repetida a retirada controlada de neve no enquadramento da etapa anterior, preservando núcleo em 82,62121 antes/depois; capturadas cavidade, lado em sombra e fragmento. A inspeção mostra bordas mais arredondadas e elimina os grandes recortes triangulares dos enquadramentos reproduzidos. Fontes do shader/material, céu, clima, luz global, equipamentos e economia sem diff. Limites de grade e contorno material permanecem descritos em Docs/RoundedMelt/README.md; sem benchmark de FPS ou playtest humano prolongado.

Teste final com quatro processos Windows: helper PASS e saídas 0. Host e clientes 2/3 observaram quatro jogadores; o cliente 1 encerrou seu prazo com dois observados. Não equivale a quatro PCs físicos. Detalhes em rounded-melt-network-summary.txt.

## Distinção visual de neve e gelo

Build Windows sem erros; 38 verificações de regras/rede aprovadas. Test Runner: 22/22 Edit Mode e 10/10 Play Mode. Os testes novos verificam identificação de material pela massa, geometria preservada, coordenadas estáveis e conexão dos mapas reais a chunks e fragmentos, sem duplicar superfície. Resistências permanecem 1/4; fontes das regras e configurações gráficas sem diff.

Execução renderizada pela cena Beta: neve/gelo lado a lado no terreno perto e a aproximadamente 7 m com câmera a altura normal; cortes iluminados e em sombra; teto/paredes de cavidade e fragmento após queda. Massa de gelo medida permaneceu 82,62121 antes/depois da remoção de 56,45592 de neve. As capturas da revisão final foram inspecionadas; detalhes em Docs/FrozenSurface/README.md. Sem alteração da iluminação entre os testes; fixtures de corte/queda são controladas, sem salvar a partida. Não houve playtest humano nem benchmark. Avisos antigos de pow no shader do cenário de fundo persistem; nenhum erro de shader do novo material ou exceção na captura final.

## Versão 0.5 — criosfera volumétrica

Unity 6000.7.0f1 / Windows x64. Build final: Succeeded, zero erros. BetaTests: 38 verificações aprovadas. NUnit: 21/21 Edit Mode e 9/9 Play Mode aprovados. Quatro processos Windows (host + três clientes): helper PASS e saídas 0. Testes TCP adicionais sincronizaram fragmentos, pose, massa restante e flag de dinheiro infinito em três clientes.

Cobertura: neve revela núcleo; gelo exige 4× calor por volume equivalente; dose independe de subdivisão temporal; base não apaga topo remoto; parede intacta/alcance/obstáculo físico bloqueiam calor; túnel mantém teto e abre MeshCollider; apoio lateral atravessa chunks; separação destaca núcleo e neve, incluindo neve lateral órfã; Rigidbody cai e derrete na posição nova; queda/movimento não somam recompensa; massa restante só é paga uma vez no relatório. Compras gratuitas preservam saldo, preços e requisitos, e cobrança volta ao desligar. Save conserva saldo/material/pose e exclui o modo de teste; migração não concede renda retroativa; payload corrompido não muda estado ativo.

Captura real do executável pela entrada de runtime: montanhas normais e fixtures controladas de túnel/queda. Registro: teto antes=1 e depois=1; fragmento caiu de y=7,5 para aproximadamente y=2,16; recompensa por queda=0; massa do fragmento 108 → aproximadamente 95,508; saldo permaneceu 0 antes do relatório. As fixtures usam calor da API e gravidade real, mas não são uma partida humana. Imagens em Docs/Volumes/. Render offscreen exclui HUD. Editor Play Mode verificou ativação padrão e alternância da opção no componente BetaGame; builds exigem argumento explícito por regra de execução.

Durante a inspeção foram corrigidos: degraus excessivos da ocupação inicial, interpolação de material, bordas/gradientes de chunks, uma consulta de altura que colocava a sonda de passos acima do alcance e sustentação de neve lateral. A versão refinada foi compilada, renderizada e testada novamente. Fontes e ProjectSettings já modificados pelo usuário foram preservados fora dos commits desta alteração.

Limitações: grade lógica de 1 m; colisões dos fragmentos aproximadas por até oito caixas (concavidades dinâmicas podem não ser atravessáveis como a malha visual); até 48 fragmentos e 1.024 células por peça por padrão, com excedente em fila sem perda de massa. As bases/perímetro e montanhas de fundo continuam fixos. Snapshots esparsos completos ainda precisam profiling no fim de uma partida extensa. Não houve benchmark de FPS, playtest humano prolongado ou quatro PCs físicos. Não havia máquinas automáticas no projeto; as ferramentas existentes usam a mesma regra térmica.

Evidências: volume-EditMode.xml, volume-PlayMode.xml, volume-domain-tests.txt, volume-network-summary.txt, volume-capture-summary.txt e hashes em Docs/Validation. Seções seguintes são históricas.

## Entrada DEGELO e porta deslizante

Build Windows final Succeeded, zero erros, 36 verificações de regras/transporte aprovadas. Play Mode 9/9 aprovados: entrada livre, paredes/solo, ferramentas, telas, piso sonoro e porta sem início repetido nem duplicação na inversão. Capturas executadas no jogo incluem frente e verso da entrada, porta aberta e fechada; uma câmera diagnóstica externa inicialmente ficou dentro do gelo e foi reposicionada sobre a plataforma de chegada, sem alterar relevo. Fontes de terreno, shaders externos, rede e regras permanecem sem diff.

Logo DEGELO é geometria vetorial original, sem fonte comum ampliada. Material de fachada usa arquivos PNG reais de cor/normal/máscara. Renderers antigos foram desativados na geração runtime; colliders e transforms funcionais mantidos. Imagens de referência do usuário em Docs/BeforeEntrance/; resultado em EntranceFront.png, EntranceInside.png e EntranceInsideClosed.png. Enquadramentos comparáveis, não câmeras idênticas às referências do usuário. Capturas offscreen não incluem IMGUI.

A gravação atualizada StationAudio.wav contém saída real do listener do Unity. Não foi possível ouvir neste ambiente; não se declara validação subjetiva do novo timbre. Redução de passos e sequência dos eventos foram verificadas em código/testes. Não houve benchmark de FPS ou playtest humano prolongado. Evidências em Docs/Validation/entrance-PlayMode.xml, entrance-audio-summary.txt, build e hashes. O teste de quatro processos anterior da revisão de setores continua histórico; não foi repetido para esta alteração visual/sonora.

## Setores digitais e áudio

Build Windows: Succeeded, zero erros, 36 verificações de regras/transporte aprovadas. Play Mode: 9/9 aprovados em duas execuções da revisão. Testes novos verificam sete conteúdos distintos com dados semeados (energia 32/100 e carga 210), sete telões, fonte carregada; porta sem reinício repetido nem duplicação na inversão; piso detectado por colisão, neve externa e ausência de passo sem chão. Testes anteriores mantêm entrada, solo, equipamentos e interação espacial. Host e três clientes em processos Windows distintos passaram (quatro jogadores, saída 0). Ajustes finais de posição/encaixe de títulos e berços foram compilados e inspecionados por novas capturas.

Execução renderizada real da cena principal, com sete closes de setores, enquadramentos anteriores e ferramentas. As primeiras capturas revelaram títulos encobertos por pilares e texto longo cortado; fixações avançadas e ajuste de tamanho corrigiram ambos antes da entrega. Fachada/ambiente e fontes do HUD não foram modificados. Comparação: Docs/BeforeSectorDisplays/ e Docs/Central*.png; detalhes em Docs/Sectors/.

Áudio: gravação de 7,4 s da saída do listener Unity, com porta/inversão, passos internos, neve e interações. Captura inicial no modo batch foi silenciosa; gravação final foi feita em execução normal com listener diagnóstico isolado e tem sinal não nulo, sem clipping. O ambiente não permitiu audição pelo assistente; não há avaliação subjetiva do timbre/mixagem. Arquivo para ouvir: Docs/StationAudio.wav. Nenhuma gravação de microfone ou alteração de volume do sistema. Eventos foram validados por testes, não pela escuta.

Evidências: Docs/Validation/station-PlayMode.xml, station-network-summary.txt, station-audio-summary.txt e hashes/build. Não houve playtest humano prolongado, quatro PCs físicos ou benchmark comparativo de FPS. Render offscreen não inclui IMGUI. A inspeção visual usa o runtime, e não assets isolados.

## Bancada completa integrada em runtime

Build Windows final: Succeeded, zero erros; 36 verificações de regras/transporte aprovadas. Play Mode automatizado: 6/6 passaram. Nova sessão independente de Play Mode: teste da bancada repetido, 1/1 passou. O teste entra pela mesma classe BetaGame, verifica geração, material/PNG de 1024 px e aproximação ao balcão sem obstrução. Foram executados entrada e encerramento do Play Mode pelo Test Runner, sem operar a janela pessoal do usuário.

Execução renderizada da cena principal Windows: capturas concluídas e inspecionadas visualmente, incluindo bancada isolada via -benchPrototype antes da replicação, depois sete setores, telas, fachada e cinco ferramentas. A inspeção do protótipo detectou UV espelhado, corrigido antes da captura final. Um erro inicial de compilação no Quaternion foi corrigido antes do build final. Logs finais sem exceções, com CAPTURE_BETA_SUCCESS; relatório real da fixture preservado (15,75 m² → $393).

Cooperativo: quatro executáveis Windows, host e três clientes, helper PASS, quatro jogadores sincronizados e saídas 0. Sem alteração aos fontes de gelo/terreno, shaders externos, rede, regras, BetaWorld ou GraphicsSettings. Em BetaGame, somente captura adicional.

Comparação no mesmo enquadramento: Docs/BeforeBench/CentralCommand.png e Docs/CentralCommand.png; interior idem. Close final: Docs/CommandBench.png. As capturas são do runtime, não renders de assets isolados, mas não incluem IMGUI. A textura de tela é explicitamente ambiental; dados e ações reais permanecem no painel [E]. Evidências: bench-PlayMode.xml, bench-reenter-PlayMode.xml e bench-network-summary.txt em Docs/Validation.

Limitações: não houve playtest humano prolongado, operação manual da janela do editor, quatro PCs físicos ou benchmark comparativo de FPS/VRAM. A qualidade visual foi inspecionada por capturas reais; não se declara qualidade comercial final. Colliders existentes foram preservados; não se implementou física detalhada de cada gaveta ou tecla.

## Acabamento industrial de equipamentos e central

- Windows x64: Succeeded, zero erros, 36 verificações de regras/transporte aprovadas.
- Play Mode: 5/5 aprovados, incluindo entrada, piso, sete estações, equipamentos, efeitos e superfície contínua.
- Executável renderizado: captura controlada de fachada, interior e cinco equipamentos concluída, sem exceções. Cenário de relatório preservado: 15,75 m² → $393.
- Cooperativo: host e três clientes Windows independentes sincronizaram quatro jogadores; helper PASS e saídas 0.
- Escopo: diff dos shaders externos, terreno/gelo, controlador/HUD/regras, rede e GraphicsSettings vazio. Somente iluminação local interior ajustada; colliders e transforms funcionais mantidos.

Antes/depois dos mesmos pontos: `Docs/BeforeIndustrial/` e `Docs/CentralInterior.png`, `CentralExterior.png`, `Flamethrower.png`. Capturas offscreen excluem HUD. As ferramentas usam os mesmos sockets, escala e enquadramento do rig. Partes estáticas são combinadas por material; fan e valve são excluídos da combinação. Materiais e malhas de componentes são compartilhados.

O primeiro build interrompeu na persistência da referência de texturas do material de variantes; a criação foi corrigida e o build final passou. Nenhum pacote novo foi instalado. Evidências: `industrial-PlayMode.xml`, `industrial-network-summary.txt`, build e hashes em Docs/Validation.

Não houve playtest humano prolongado, teste em quatro PCs físicos ou benchmark comparativo de FPS/VRAM. Não se afirma ausência de regressão de desempenho medida. A revisão permanece arte 3D estilizada e original.

## Revisão visual — neve e modelos

Build Windows final com zero erros e 36 verificações de domínio/transporte aprovadas. Cinco testes Play Mode passaram após introduzir as novas malhas e texturas; ajustes finais de cor, intensidade das ondulações, repetição do piso e material das janelas foram compilados novamente. Captura offscreen controlada inspecionou central, neve, solo limpo e cinco equipamentos. Ela não inclui IMGUI e não substitui playtest humano nem medição de FPS. Evidência de execução: Docs/Validation/visual-PlayMode.xml. Arte permanece estilizada e procedural.

## Ajuste de passos, HUD e autonomia dos secadores

Build Windows recompilada com sucesso e zero erros; 36 verificações de domínio/transporte aprovadas. Removidos texto/barra de gelo restante; passos de neve com ataque suave e ruído filtrado; catálogo salvo e padrão com consumo doméstico de 3,5 energia/s e profissional de 5. Testes Edit/Play e quatro processos abaixo referem-se à validação anterior da 0.4, não foram repetidos para este ajuste. A percepção do áudio ainda depende de avaliação humana.

## Versão 0.4 — ferramentas, degelo fino, central e relatórios

Validado em 16/12/2026, Unity 6000.7.0f1 / Windows x64. Build atual: Builds/Windows.

| Verificação | Resultado |
|---|---|
| BetaTests.Run | 36 verificações aprovadas |
| Edit Mode | 17/17 aprovados |
| Play Mode | 5/5 aprovados |
| Build Windows | Succeeded, 0 erros |
| Host + três clientes independentes | 4 jogadores sincronizados, saída 0 |
| Cenário controlado de relatório | 15,75 m² → $393, envio aceito |

Cobertura: raio circular e alcance próprios; raio maior limpa área maior; terreno concluído não gasta energia nem registra m² novamente; dinheiro só no relatório e sem duplicação; estação correta e presença dentro da central; vendas e recarga; precisão de zero do codec; migrações 1–3; save com superfície e finanças; replicação do campo fino; contadores inválidos; loops e passos diferentes. Play Mode cobre transição de degelo e colisão final, continuidade entre malhas, sete setores/porta/piso/neve e modelos/partículas distintos.

Capturas controladas executam calor real da simulação e registram central, cinco ferramentas e dez etapas de transição. Não são playtest humano. Render offscreen exclui IMGUI; HUD não foi inspecionado visualmente nesse método. O corte pequeno ainda evidencia a discretização da superfície e exige polimento artístico adicional.

O primeiro teste de quatro executáveis excedeu a espera de 25 s ao rodar junto à captura e ao editor; os quatro logs chegaram a maxPlayers=4 e encerraram. A espera do helper foi ampliada para 45 s; a repetição isolada passou com todos os códigos de saída 0. Não houve benchmark de FPS, rede adversa ou PCs distintos.

Evidências: Docs/Validation/central-EditMode.xml, central-PlayMode.xml, central-network-summary.txt, report-scenario.txt, domain-tests.txt, build.txt e build-hashes.json. Capturas em Docs/Central*.png, Docs/Equipment/ e Docs/MeltFrames/. Seções seguintes são históricas.

## Versão 0.3 — mapa ampliado, neve física e degelo por partes

Executado em 16/12/2026, Unity 6000.7.0f1 / Windows x64. Build atual em `Builds/Windows/`.

| Verificação | Resultado |
|---|---|
| Regras e transporte (`BetaTests.Run`) | 30 verificações aprovadas |
| Edit Mode | 10/10 testes aprovados |
| Play Mode | 3/3 testes aprovados |
| Build Windows | Succeeded, 0 erros, incluindo shaders |
| Host e três clientes em processos distintos | 4 jogadores e 4.096 trechos sincronizados |

Os testes novos verificam: terreno concluído continua sem gelo, sem novo gasto de energia nem pagamento; mapa superior a 30.000 m²; travas antigas de x/z ausentes nas validações de movimento; paredes de neve com altura e colisão físicas; migração de saves 1 e 2; transição visual intermediária de degelo; convergência exata a zero; collider final coincide com o solo exposto; terreno e bordas visíveis persistem.

As capturas de inspeção incluem visão inicial, panorama, detalhe antes/depois e oito etapas da animação em `Docs/MeltFrames/`. O cenário descongelado das capturas é uma configuração controlada para inspeção visual, não uma partida humana; calor real, conclusão e replicação foram executados pelos testes automatizados. Render offscreen exclui o HUD. Não foi medido FPS de referência em 1080p nem realizado playtest humano prolongado.

Durante a verificação foram encontrados e corrigidos: include URP ausente no shader de iluminação; criação do collider enquanto a malha ainda estava zerada; teste de solo posicionado na borda do laboratório, onde o raio acertava corretamente o telhado. O teste foi movido para terreno desocupado. A automação de build agora falha também com totalErrors > 0, pois a Unity pode indicar Succeeded mesmo com erro de shader. Os testes foram repetidos após as correções.

Evidências: `Docs/Validation/excavation-EditMode.xml`, `excavation-PlayMode.xml`, `excavation-network-summary.txt`, `domain-tests.txt`, `build.txt` e hashes dos executáveis. A validação abaixo é histórica, de versões anteriores.

## Versão 0.2 — mapa congelado contínuo

Executado em 16/12/2026, Unity 6000.7.0f1, Windows. A build em `Builds/Windows/` foi substituída pela versão 0.2.

| Verificação atual | Resultado |
|---|---|
| Suite de domínio e transporte | 30 verificações aprovadas |
| Edit Mode | 7/7 aprovados |
| Play Mode | 2/2 aprovados |
| Build Windows x64 | Succeeded, 0 erros |
| Quatro executáveis simultâneos | Host e três clientes observaram 4 jogadores e 480 amostras de gelo |
| Captura renderizada | Visão inicial, panorama do vale e estado com caminho descongelado inspecionados |

Novos testes verificam continuidade da altura entre células e entre regiões, diferença de relevo superior a 15 m, poucas descobertas esparsas, migração do schema 1 preservando dinheiro/equipamento/progresso regional, redução da superfície após derretimento, permanência da malha de terreno e atualização do MeshCollider. Os testes de calor e replicação agora atingem a superfície contínua por ray marching, em vez de selecionar blocos.

O teste TCP precisou processar os sockets de todos os clientes durante a transmissão dos snapshots maiores; deixar clientes sem ler provocava desconexões artificiais no próprio teste. Após ajustar o bombeamento dos peers, a suíte e quatro executáveis passaram. Não foram alterados os limites de mensagem para ocultar essa falha.

Evidências atuais: `Docs/Validation/landscape-EditMode.xml`, `landscape-PlayMode.xml`, `domain-tests.txt`, `build.txt` e `landscape-network-summary.txt`. Imagens em `Docs/Preview.png`, `LandscapeOverview.png` e `LandscapeThawed.png`. O estado descongelado da captura foi preparado programaticamente para inspeção visual, sem representar um playtest humano. O calor real foi executado nos testes de domínio/rede. Renderização offscreen exclui o HUD.

Limites: heightfield permite rebaixar relevo e abrir caminhos, mas não túneis ou saliências. Relevo de fundo e plataforma de chegada ficam fora do objetivo de derretimento. Ainda não foi medido desempenho 1080p nem realizado playtest humano prolongado. Voz, Steam e perfis persistentes dos convidados continuam pendentes.

## Histórico — validação da versão 0.1

Executado em 16/12/2026 com Unity 6000.7.0f1, Windows x64. Logs brutos ficam em `TestResults/`, ignorada pelo Git; XML e resumos também foram preservados em `Docs/Validation/`.

| Verificação executada | Resultado |
|---|---|
| Compilação C# do editor e player | Sem erros de compilação |
| `BetaTests.Run` | 30 verificações aprovadas |
| Unity Test Framework Edit Mode | 5/5 aprovados, `TestResults/editmode.xml` |
| Unity Test Framework Play Mode | 2/2 aprovados após correção, `TestResults/playmode.xml` |
| Windows x64 Development Build | Gerada com 0 erros; `TestResults/build.txt` |
| Host + 1 cliente em executáveis distintos | Aprovado, ambos observaram 2 jogadores e 84 chunks |
| Host + 2 clientes em executáveis distintos | Aprovado, todos observaram 3 jogadores e 84 chunks |
| Host + 3 clientes em executáveis distintos | Aprovado, todos observaram 4 jogadores e 84 chunks |

A suíte de domínio cobre compra com saldo insuficiente, preço do servidor, compra duplicada, equipamento não adquirido, categorias inválidas, upgrades, NaN, teleporte, compra fora da base, região bloqueada, calor gradual, resistência, descoberta única, venda única, metas únicas, progresso volumétrico, round-trip, backup de arquivo corrompido, save inválido, quatro slots, quinto jogador rejeitado, snapshots TCP, derretimento replicado a outro cliente, compra inválida via rede, desconexão e rejeição de frame excessivo.

Edit Mode acrescenta descoberta concorrente por quatro operadores, teto de melhorias, bateria vazia e recarga, catálogo crescente e direção infinita. Play Mode instancia o cenário e confirma redução geométrica de 50% ao restar 12,5% do volume, collider presente, revelação e desativação do chunk; também valida entrada solo com CharacterController e 84 chunks.

## Falhas encontradas e corrigidas

1. Segunda Unity não podia abrir o projeto em uso. Usados automação no editor existente e checkout de validação local ignorado, sem apagar locks nem encerrar editor do usuário.
2. Primeiro Play Mode falhou: MaterialPropertyBlock era criado no inicializador de componente. Movido para Awake; os dois testes passaram na repetição. XML inicial preservado em `TestResults/playmode-initial-failure.xml`.
3. Primeiro executável após divisão em asmdef carregou referências à assembly anterior. Corrigidos identificadores da cena/catálogo e adicionados atributos MovedFrom. Build reconstruída; execuções com 2, 3 e 4 processos passaram sem os erros de script ausente.
4. Teste de transporte disputou porta 28787 com um teste de executáveis em andamento. A suíte em processo passou a usar uma porta efêmera; a porta de jogo permanece 28787.
5. Captura de framebuffer de janela oculta retornou preto. Não foi considerada evidência visual aprovada. Adicionado pedido explícito de renderização da câmera para inspeção do cenário.

A captura direta foi executada e inspecionada em `Builds/TestResults/coast.png`: cenário, montanhas, céu/aurora, geleiras transparentes e equipamento renderizados. O render offscreen não inclui IMGUI/HUD. A inspeção encontrou placas invertidas, corrigidas antes da build final. Menu/HUD ainda precisam de validação visual na janela interativa.

## Limites da evidência

Os testes de executáveis validam conexão, slots, snapshots e encerramento. Não substituem partida humana de quatro pessoas, teste de movimentação simultânea, derretimento/compras sob latência ou reconexão com inventário persistente. Não foram medidos FPS em 1080p, latência WAN, voz, Steam ou experiência de diversão. Ainda necessários: revisão visual integral do menu/HUD, playtests humanos, rede adversa, desconexão durante transações, soak e profiler.
