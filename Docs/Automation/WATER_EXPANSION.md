# Expansão glacial: água e automação — implementação experimental

Revisão local: robôs com rodas usam navegação no solo; o voo experimental foi removido. Máquinas de água têm modelos distintos e conexões 3D entre bocais, usadas também na validação do fluxo. Detalhes, capturas e verificações em [refinamento dos equipamentos](../AutomationRefinement/README.md). Os registros da implementação inicial no fim deste documento são históricos.

## Abrir e experimentar

Use o projeto Unity existente, `Assets/_MeltAntarctica/Scenes/Beta.unity` (Unity 6000.7.0f1). Pressione Play e inicie uma expedição. Não é necessário montar outra cena: a automação cria os atores em runtime.

### Mundo de demonstração pronto

No menu principal, escolha **Entrar na demonstração** para carregar uma expedição temporária, com os 16 tipos de equipamento já colocados e conectados, as duas usinas, seis robôs, uma esteira direta e outra com divisor, e dois circuitos independentes de venda de água bruta e purificada. As máquinas têm estoques e baterias iniciais finitos para começar a operar logo na entrada; o modo usa a simulação de produção normal. O dinheiro infinito serve apenas para testar compras adicionais.

Use **F1** para visitar as usinas e esteiras, **F2** para visitar a produção e a venda de água, **F3** para observar a área de trabalho dos robôs e **B** para consultar e controlar os equipamentos. Saia pelo menu de pausa e entre novamente para reiniciar a demonstração. Ela não lê nem grava o save da expedição normal.

O preparo é definido em `Scripts/Automation/AutomationDemo.cs`; o teste `DemoContainsAllMachinesAndBothWaterSaleChains` verifica a presença de todos os tipos, conexões e a produção/venda após um segundo de simulação.

No balcão da loja, abra **Automação Glacial**. As seis páginas correspondem a energia, extração/coleta, transporte, água, venda e degelo. Compre os equipamentos e abra **B** para selecionar um item do inventário e posicioná-lo em rocha limpa. **Q** gira, clique confirma e **Esc** cancela. O modo de dinheiro infinito continua afetando apenas o preço de compra.

1. Instale uma usina, depois a esteira com a seta apontando para a entrada da usina. Associe o quebrador à usina e à esteira no painel B. A primeira usina recebe a carga inicial; as seguintes precisam de gelo. **F** coleta gelo manualmente, que pode ser entregue à usina.
2. Coloque a estação de neve, o derretedor industrial, reservatório, purificador, segundo reservatório e terminal de venda. Deixe espaço entre os equipamentos. Na interface, associe cada equipamento ativo à usina pelo botão Energia. Selecione um destino compatível e confirme **Conectar saída**. Um tubo com flanges e curvas liga os bocais reais; estações e divisores usam dutos de material. O traçado exige espaço livre e até 7 m entre centros; intercale módulos de tubulação para distâncias maiores. Uma ligação bloqueada ou recolhida interrompe a transferência e preserva o estoque. Não existe simulação de pressão ou água por partículas.
3. Associe o aspirador à estação de neve e à usina. O robô procura material no setor autorizado; é possível restringir o trabalho com uma área manual. O aspirador não extrai gelo.
4. Conecte: estação → derretedor → reservatório → purificador → reservatório → venda. Para vender água bruta, omita o purificador. O terminal é ligado em modo de venda automática inicialmente; o botão permite pausá-lo. A água usa litros no estoque, não partículas físicas.
5. Opcionalmente, associe um divisor à usina; conecte sua saída 1 e sua saída 2 a uma usina e a um derretedor. Instale a esteira apontando para a entrada do divisor. O painel oferece porcentagens em intervalos de 25% e desvio quando uma saída enche.
6. O derretedor polar (básico ou avançado) é associado a uma usina; não carrega água e mantém os créditos normais do relatório de limpeza.

## Configuração

`Assets/_MeltAntarctica/Resources/Automation/Catalog.asset` contém 16 tipos, preços e parâmetros de robôs e máquinas. Os parâmetros `snowLitres`, `iceLitres`, `rawPrice`, `purePrice`, `purificationYield` e `pipeFlow` são configuráveis. Valores iniciais experimentais: 300 L/m³ de neve, 900 L/m³ de gelo, $0,20/L bruta, $0,55/L purificada, 90% de rendimento e 120 L/s de vazão. A perda de produção na purificação é registrada separadamente; centavos da venda acumulam até completar a unidade monetária inteira do jogo. O catálogo é copiado para o save; ajustar o asset vale para novas expedições.

## Arquivos

- `AutomationState.cs`, `AutomationCatalog.cs` e `Catalog.asset`: catálogo, campos serializados, validação e expansão do catálogo de seis equipamentos.
- `AutomationEngine.cs` e `WaterAutomation.cs`: ciclo autoritativo, estoque, energia, navegação terrestre, conexões, processamento e venda. `AutomationPlumbing.cs` define bocais e traçados compartilhados entre simulação e visual.
- `VolumeWorld.cs`: extração mecânica opcional apenas de neve, preservando a extração de gelo e contadores do terreno.
- `BetaAutomation.cs`: loja categorizada, controles de conexão e indicadores.
- `AutomationModels.cs`, `WaterModels.cs`, `AutomationWorld.cs`, `PlumbingWorld.cs` e `Resources/Automation/Icon6.png` a `Icon15.png`: modelos originais, tubulações físicas, visor de nível, instrumentos funcionais, ícones e áudio. Robôs não possuem propulsores de voo.
- `LanSession.cs`: protocolo 7 para evitar misturar clientes antigos com o catálogo expandido. Todos os participantes devem usar a mesma versão.
- `AutomationTests.cs`: testes de extração seletiva, água, venda, conservação e suspensão quando falta energia.

## Registro histórico da implementação inicial, antes do refinamento

- Os assemblies Runtime e EditModeTests foram compilados com Roslyn da Unity 6000.7.0f1, saída 0; há avisos UAL preexistentes de ciclo de vida de campos estáticos. `git diff --check` não encontrou problemas de espaços.
- A tentativa de execução dos testes de Edit Mode em uma cópia temporária do mesmo projeto falhou antes do início, pois o Editor não conseguiu conectar ao IPC do Unity Package Manager local. Não houve teste de partida, render, áudio, save/reload executado, quatro jogadores nem benchmark. Os testes novos foram compilados, não executados.
- O voo, a seleção automática de faixas e a reserva energética precisam de playtest em montanhas reais. As linhas de energia e água representam vínculos lógicos; falta validar encaixes hidráulicos e geometria modular de curvas. Os modelos e sons são protótipos, não arte comercial aprovada. A receita total é exibida; ainda falta a taxa de receita por minuto medida em janela móvel.
- Não foram adicionados minérios ou cadeias de fabricação avançada. A engine, cena e sistemas anteriores foram mantidos, mas a operação anterior também precisa de regressão em Play Mode.

Backup pré-alteração: `C:\Users\vitor\AppData\Local\Temp\MeltAntarctica-backup-20261217-224422.zip` (85.572.571 bytes), contendo Assets, Packages, ProjectSettings, Docs, Tools e .vscode. O commit-base observado foi `05a6e6b`; não foi realizado commit porque a pasta `.git` está protegida contra escrita nesta sessão.
