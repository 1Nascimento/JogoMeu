# Automação glacial — 0.6

Implementação integrada à cena `Assets/_MeltAntarctica/Scenes/Beta.unity`, no Unity 6000.7.0f1. Equipamentos são comprados na central e gerados a partir do estado da expedição; não são adereços exclusivos das capturas. Nenhum prédio adicional de funil, recarga ou distribuição é necessário.

## Equipamentos e parâmetros iniciais

| Equipamento | Preço | Capacidade e operação |
|---|---:|---|
| Usina básica | $2.500 | 30 m³, 4 kWh; 0,02 m³/s; 1 kWh/m³; saída 60 kW; uma doca a 30 kW |
| Usina avançada | $8.000 | 90 m³, 16 kWh; 0,055 m³/s; 1,6 kWh/m³; saída 180 kW; duas docas a 60 kW |
| Quebrador básico | $3.000 | Caçamba 3 m³; bateria 0,32 kWh; 2,1 m/s; tração 3 kW; trabalho 12 kW |
| Quebrador avançado | $7.500 | Caçamba 8 m³; bateria 0,8 kWh; 3 m/s; tração 5 kW; trabalho 20 kW |
| Esteira modular de 5 m | $200 | Reta ou curva de 90°; 1,1 m/s; 2 m³ por trecho; lotes até 0,4 m³; 1 kW |
| Derretedor polar | $4.000 | Bateria 0,5 kWh; 2 m/s; tração 3 kW; trabalho 12 kW; potência térmica 15 |

Preços e rendimento são de desenvolvimento, sem validação de balanceamento comercial. Usinas processam cristais do gelo anormal, conforme a ficção do jogo; não são hidrelétricas. A geração básica nominal é 72 kW, e a avançada 316,8 kW, quando há estoque e espaço energético. A potência de saída continua limitada separadamente.

## Comprar, posicionar e operar

1. Dentro da central, use **E** no balcão de equipamentos e abra **Automação glacial**. A compra entra no inventário; não aparece automaticamente no terreno. O modo de dinheiro infinito existente ignora somente o preço.
2. Prepare uma área de solo/rocha firme com as ferramentas manuais. Abra **B**, selecione a usina e **Posicionar**. A prévia translúcida indica validade e motivo de bloqueio. **Q** gira 90°, clique confirma, **Esc** cancela mantendo o equipamento. Deixe acesso às docas e saídas laterais.
3. Posicione a esteira com sua saída encaixada na entrada da usina. Monte do destino para a origem: cada novo trecho encaixa no anterior. Use a roda do mouse para alternar reta/curva esquerda/curva direita. Setas amarelas indicam o fluxo. A entrada livre do primeiro trecho é a descarga do quebrador.
4. Posicione o quebrador perto da doca. Em **B**, selecione explicitamente **Usina** e **Entrada de esteira**, clique **Associar**, depois **Marcar extração**. Mire no terreno, ajuste o raio com a roda e confirme. O círculo laranja identifica extração mecânica. O robô carrega, extrai, retorna, bascula a caçamba e descarrega lotes reais.
5. Associe o derretedor à usina e marque sua área de limpeza, identificada pelo círculo ciano e pelo texto. Ele mira em superfícies acessíveis, usa o calor existente e retorna para recarregar. O lança-chamas manual continua mais forte num ponto.
6. **E** mirando numa máquina próxima também abre sua gestão. Consulte estoque, carga, energia, geração/saída, tarefa e motivo de pausa. Use **Ligar/Pausar**; **Recolher/reposicionar** exige proximidade e preserva recursos e conexões lógicas. Uma conexão recolhida para o transporte até ser restaurada.

Não coloque usinas sobre neve nem reserve corredores estreitos entre a doca e a área de trabalho. Os robôs precisam de percurso caminhável; não escalam paredes para alcançar alvos altos. A marcação limita a escolha de alvos, não cria gelo nem remove uma coluna inteira.

## Energia, massa e recuperação

- Energia em kWh; potência em kW; débito/crédito por `kW × segundos / 3600`. A usina só processa o volume que cabe no armazenamento energético. Sem gelo ou com bateria interna cheia, o processamento para.
- Uma usina nova recebe **0,6 / 1,2 kWh** uma única vez. Recolher, reposicionar e carregar não renovam a carga. Robôs novos recebem apenas **0,02 kWh** de entrega para alcançar a doca; precisam recarregar antes de trabalhar. Recursos e marca de concessão ficam no save.
- Prioridade de saída: esteiras, recarga dos quebradores, depois derretedores. A carga exige presença física na doca, com fila e saída de robôs já carregados. Não existe transmissão ilimitada à distância.
- Extração remove massa real e respeita resistência neve 1× / gelo 4×. Neve removida é descartada, nunca combustível. Só gelo vai para a caçamba. Extração conta remoção uma vez e não cria crédito térmico. Transporte e processamento não remuneram o mesmo material novamente. O derretedor usa os contadores normais do operador para o relatório na central.
- Sem energia, segure **F** para extrair gelo manualmente, a até 3 m, com custo de energia do personagem. Capacidade manual inicial: 6 m³. Use **Entregar gelo manual** perto da usina. Também é possível **Recuperar carga manualmente** da caçamba, preservando o restante, ou recolher o robô sem bateria e reposicioná-lo na doca.
- Esteira interrompida, sem energia ou com depósito cheio conserva lotes. Recolher um módulo conserva os lotes vinculados a ele, que reaparecem quando recolocado; não há descarte silencioso nem objetos físicos por voxel.

## Onde ajustar no Inspector

Selecione [Catalog.asset](../../Assets/_MeltAntarctica/Resources/Automation/Catalog.asset), em `Assets/_MeltAntarctica/Resources/Automation`. Em **Rules → Specs**, a ordem é básica, avançada, quebrador básico, quebrador avançado, esteira, derretedor. Ajuste `price`, `stock`, `energy`, `processRate` (m³/s), `yieldKWh`, `outputKW`, `chargeKW`, `seed`, `docks`, `battery`, `cargo`, `speed`, `workPower`, `driveKW` e `workKW`. Campos gerais: `beltSpeed`, `beltCapacity`, `lotSize`, `beltKW`, `manualCargo`, `manualEffort`.

As regras são copiadas ao criar a automação da expedição e persistem no save; mudar o catálogo não reequilibra uma operação já salva. Para comparar parâmetros novos, crie nova expedição. A potência térmica automática é limitada a 65% do lança-chamas manual, mesmo que o catálogo seja aumentado. Resistências térmicas continuam em `Cryosphere.asset`.

## Origem efetivamente usada

`BetaGame.StartGame → Expedition.Automation → BetaWorld.Generate → AutomationWorld.Sync → AutomationModels.Build`. A cada atualização, os atores são reconciliados por ID com o estado autoritativo. Clientes interpolam poses recebidas; somente o host extrai, move carga, gera ou consome energia. `BetaAutomation` integra compra, posicionamento, interação e gestão.

`AutomationEngine` executa logística e energia; `RobotNavigation` calcula percursos limitados; `VolumeWorld.Extract` faz remoção mecânica separada de `Heat`. `AutomationState` salva máquinas, tarefas, vínculos, lotes, estoques e bateria. O protocolo de rede passa a **6**; todos precisam desta versão. O schema de save permanece **5**, com campo opcional de automação compatível com saves anteriores.

## Modelos, texturas e áudio originais

Seis modelos 3D próprios, com carcaças de seções curvas/chanfradas, peças torneadas, articulações, mangueiras, radiadores, pneus e caçambas. Usina avançada tem duas câmaras e duas docas; quebrador avançado tem seis rodas e caçamba maior. O derretedor tem corpo e emissor próprios. A esteira possui malha contínua reta/curva, roletes, motor, suportes e marcação de direção. Lotes azuis são malhas visuais reutilizadas por pooling.

Onze materiais persistentes: `White`, `Yellow`, `Teal`, `Steel`, `Rubber`, `Dark`, `Glass`, `Ice`, `Signal`, `Hot`, `Belt`. Cada um usa PNGs próprios `*-base`, `*-normal`, `*-mask` em 256², com UVs e tangentes nas malhas. Normal maps são importados como tal; máscaras lineares usam R para metalicidade e A para suavidade no URP. Seis ícones de compra, máscara `HotAir` e material `ThermalVapor` completam a arte. Arquivos já estão conectados via Resources; o gerador `Editor/AutomationAssets` cria somente os ausentes, sem exigir download.

Rodas, cabeçote, basculamento, rotor das câmaras, roletes, direção da fita, carga e emissão acompanham o estado. Sons originais distintos de tração, impacto, descarga, esteira, processamento, contato de recarga e ar térmico. Fontes são espaciais, com alcance de 19 m e limite de oito fontes próximas; pausar interrompe o loop. Nenhuma alteração ao volume do sistema ou à mixagem global existente.

## Evidências e limites da validação

Veja [TEST_REPORT](../../TEST_REPORT.md) e os XMLs em `Docs/Validation`. A operação automática executa a cena principal, compra e posiciona equipamentos por comandos reais, extrai, transporta, processa, recarrega e limpa. Salva durante a operação e reconstrói o mundo, preservando massa em estoque/trânsito. A preparação do terreno e o saldo da fixture são diagnósticos, restritos ao teste/argumento `-captureAutomation`; não são concedidos na partida normal e não sobrescrevem o save do usuário.

As imagens abaixo são capturas renderizadas do executável. Não são imagens geradas nem representam uma partida humana. O HUD IMGUI não aparece nas capturas offscreen. Tentativas de capturar os painéis em janela oculta retornaram imagens pretas em D3D12 e D3D11: compra/comandos/prévia foram testados, mas a composição visual desses painéis ainda exige revisão interativa.

![Descarga e transporte reais](conveyor-delivery.png)

![Quebrador avançado em descarga](model-AdvancedBreaker.png)

![Operação após carregar o save](operation-after-load.png)

Outras capturas: [usina básica](model-Plant.png), [avançada](model-AdvancedPlant.png), [quebrador básico](model-Breaker.png), [esteira](model-Belt.png), [derretedor](model-Melter.png), [extração](mechanical-extraction.png), [início](operation-start.png) e [fim](operation-final.png). [Áudio gravado do listener](operation-audio.wav): sinal não nulo e sem clipping; sem avaliação subjetiva de timbre pelo assistente.

Navegação A* local, grade de 0,8 m, degrau máximo de 0,4 m, normal de apoio ≥0,78 e orçamento de 2.400 nós: grandes desvios ou corredores bloqueados podem exigir abrir caminho/recolher e reposicionar. Colisões de robôs/usinas são aproximações compostas. Limites: 64 máquinas e 256 lotes por expedição. Não houve benchmark de FPS, quatro PCs físicos, rede adversa ou playtest humano prolongado. Economia e aparência final comercial continuam sujeitas a avaliação humana.
