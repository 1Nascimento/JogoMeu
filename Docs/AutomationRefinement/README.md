# Máquinas distintas, conexões físicas e robôs no solo

Correção sobre a expansão de água recebida no commit `720cc37`. A origem executada permanece `Beta.unity → BetaGame → AutomationWorld.Sync → AutomationModels.Build`; modelos são reconstruídos em runtime a partir do estado. As mudanças estão nesse caminho, não em assets isolados do Editor. Neve, montanhas, céu, clima, iluminação, equipamentos manuais e central não foram redesenhados nesta revisão.

## Mudanças visuais

- **Reservatório:** vaso cilíndrico alto com extremidades curvas, cintas, pés, acesso superior, escada, válvulas e visor graduado. O nível acompanha os litros realmente armazenados.
- **Purificador:** estrutura aberta de aço, três cartuchos filtrantes, dois tubos de membranas, bomba, manifolds, válvula e instrumento que mostra os estoques reais de água bruta e purificada.
- **Derretedor industrial:** câmara horizontal com camisa térmica, suportes, aletas de troca de calor, alimentação separada e exaustão.
- **Estação de neve:** tremonha afunilada, boca de recebimento, grelha e descarga de alimentador.
- **Terminal de venda:** gabinete de medição e quiosque com litros vendidos/receita reais, mangueira e conexão de despacho.
- **Divisor:** bandeja de recebimento com dois braços e palheta que acompanha a proporção configurada.
- **Tubulação:** tubo contínuo de cinco metros com suportes e flanges nas duas extremidades; deixou de receber por engano as colisões de uma esteira.
- **Aspiradores:** reservatório fechado de neve, janela de carga branca e mangueira de sucção. Não usam a mesma caçamba aberta de gelo dos quebradores.

Malhas próprias por perfis curvos, chapas chanfradas e tubos, com UVs/tangentes e materiais persistentes de `Resources/Automation`. Aço, pintura, borracha e vidro usam seus mapas base/normal/mask existentes. Não houve download de assets, pacote novo nem alteração gráfica global. A autoria é do projeto; não foram copiados modelos externos.

## A tubulação agora participa do funcionamento

`AutomationPlumbing` define coordenadas dos bocais, tangentes e rotas. `WaterModels` coloca as mesmas conexões nos equipamentos; `PlumbingWorld` constrói a parede do tubo, flanges e colisões sobre esse traçado. A transferência usa exatamente a mesma consulta de conexão e obstáculos. As linhas azuis/amarelas que ligavam centros foram retiradas; associação elétrica continua no painel e conserva o sistema energético existente.

Ao usar **Conectar saída** em B, são oferecidos destinos compatíveis a até sete metros. Os tubos seguem os bocais com curvas arredondadas, testando rotas alternativas sem atravessar construções ou terreno sólido. Dutos separados levam neve e gelo aos processadores; não apresentam esse material como água. Recolher um nó ou impedir uma conexão suspende o fluxo e conserva o material. O estado salvo continua armazenando IDs e posições; a geometria é reconstruída a partir deles no carregamento.

O sistema representa vazão em litros, não pressão hidráulica ou líquido dentro de cada curva. Uma ligação entre dois nós pode ser um trecho adaptador automático; para distâncias maiores, use módulos de cinco metros. A associação elétrica não simula um circuito por cabos físicos.

## Por que os robôs voavam

A expansão anterior selecionava superfícies superiores e chamava `FlyMove` para aspiradores e para robôs em áreas automáticas, marcando `airborne=true`. Isso permitia que veículos com rodas subissem sobre as montanhas. Esse caminho foi removido. Todos os seis robôs usam o mesmo A* terrestre, apoio, limite de degrau e verificação de passagem; só trabalham em faces que conseguem alcançar.

Estados antigos com `airborne=true` são corrigidos pela simulação do host: o robô desce sob gravidade até o apoio, sem apagar bateria/carga e sem teleportar para o trabalho. Isso também funciona se estiver pausado ou sem usina associada. Alvos altos, áreas bloqueadas ou sem material pausam com mensagem; prepare o caminho ou marque outra área.

## Arquivos principais

`Scripts/Automation/AutomationEngine.cs`, `WaterAutomation.cs`, `AutomationPlumbing.cs`, `AutomationModels.cs`, `WaterModels.cs`, `AutomationWorld.cs`, `PlumbingWorld.cs`, `BetaAutomation.cs` e `AutomationRefinementValidation.cs`. `BetaGame.cs` conecta o diagnóstico opcional `-captureAutomationRefinement`. Testes em `Tests/EditMode/AutomationRefinementTests.cs` e `Tests/PlayMode/AutomationWorldTests.cs`.

Parâmetros econômicos e capacidades permanecem em `Resources/Automation/Catalog.asset`. Geometria dos bocais/limite de conexão fica em `AutomationPlumbing`; perfis e detalhes visuais em `WaterModels`. Não houve alteração do formato do save ou dos campos de rede nesta correção; clientes precisam do protocolo 7 da expansão.

## Referências do problema

Imagens fornecidas pelo usuário, preservadas sem edição. As capturas novas usam câmeras de diagnóstico e não são enquadramentos idênticos aos destes prints.

![Referência: recipientes semelhantes e linhas ilustrativas](reference-water.png)

![Referência: veículos com rodas voando](reference-flying.png)

## Verificações e capturas

62/62 testes Edit Mode e 14/14 Play Mode aprovados na Unity 6000.7.0f1. A operação anterior de extração foi preservada na regressão. A nova demonstração exercitou os 16 tipos por 80 segundos simulados, seis robôs apoiados, 12 conexões, produção/purificação/venda e reconstrução do save sem mudar o volume armazenado. O teste de parede usa colisão real, não apenas um retorno simulado de função.

Executável Windows reconstruído sem erros e executado com `-captureAutomationRefinement`. Imagens offscreen reais inspecionadas; a captura não inclui o HUD IMGUI. O diagnóstico prepara somente a demonstração e não salva sobre a partida pessoal. Resultados/hashes em `Docs/Validation/refinement-*`; relatório detalhado em [TEST_REPORT](../../TEST_REPORT.md).

![Reservatório e purificador com formas distintas e tubos unidos](water-front.png)

![Reservatório com flanges e visor](model-Tank.png)

![Purificador com filtros e membranas](model-Purifier.png)

![Quebrador apoiado no terreno após trabalhar](grounded-Breaker.png)

Outros enquadramentos: [aspirador](model-Vacuum.png), [câmara térmica](model-WaterMelter.png), [estação de neve](model-SnowStation.png), [venda](model-Seller.png), [divisor](model-Splitter.png), [tubulação](model-Pipe.png), [linha conectada](connected-line.png) e [após carregar](after-reload.png).

## Limites da simulação e da avaliação

Navegação A* local com grade de 0,8 m, degrau de 0,4 m e até 2.400 nós. Seleção automática procura faces próximas e baixas; não resolve montanhas inteiras sem acesso preparado. Colisões de máquinas são aproximações; tubos têm segmentos de cápsula sobre a rota real. Não houve simulação de pressão, benchmark de FPS, avaliação humana prolongada ou teste em quatro PCs físicos nesta revisão. A composição dos painéis IMGUI permanece com a limitação de captura já registrada na entrega anterior.
