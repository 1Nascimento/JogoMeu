# Tráfego dos robôs e envio de água

## Operação dos robôs

A descarga não obriga uma nova recarga se a bateria ainda tem reserva suficiente. Depois de entregar, o robô procura trabalho novamente. Estados antigos de retorno sem carga e com bateria suficiente também são liberados.

Cada usina reserva suas docas para os robôs que estão chegando. A reserva continua durante a saída, até o veículo avançar 5,8 m para fora da doca. As duas docas avançadas têm saídas paralelas, e a espera fica afastada desses corredores. Robôs com área de trabalho retomam a tarefa após liberar a doca. O estacionamento é opcional: um destino inacessível não mantém o robô nesse estado indefinidamente.

Passagem ocupada provoca tentativa de desvio com movimento normal, apoio, colisões e consumo de bateria. Rotas bloqueadas são invalidadas, evitando reutilizar por dois segundos um resultado já desatualizado. Faces sem remoção de material são temporariamente descartadas para procurar outra posição. A área escolhida durante uma busca incremental acompanha os candidatos retidos, em vez de voltar à área antiga enquanto o trajeto está sendo calculado. A cápsula física consultada pelo trajeto usa o raio do equipamento e altura de 1,8 m, reduzindo entrada em passagens menores que o veículo.

Não há teletransporte, remoção fictícia de gelo ou recarga a distância. Usina sem energia, área esgotada ou sem passagem com largura suficiente continuam sendo impedimentos reais. A navegação é local e não substitui preparar acesso para um veículo terrestre.

## Enviar e vender um reservatório

1. Conecte a saída do reservatório ao terminal; trechos de tubulação podem ficar entre eles. O trajeto deve estar livre e as máquinas ligadas/com energia.
2. Aproxime-se do reservatório, abra **B**, selecione-o e clique em **Transferir estoque ao terminal conectado**.
3. No terminal, use **Vender lote disponível**. Esse número inclui o estoque do terminal e os lotes já enviados pelos reservatórios.

Um reservatório de 3.000 L mais um terminal com 2.000 L pode autorizar uma única venda de 5.000 L. A capacidade física do terminal continua em 2.000 L: o envio abastece conforme a venda libera espaço. Velocidade, energia, preço e conservação de água continuam valendo. Autorizar envio não autoriza venda. A água produzida depois dos pedidos não amplia automaticamente o lote.

Reservatórios com destino final de venda passam a aguardar envio manual. Reservatórios que alimentam o purificador continuam seguindo o fluxo de produção. Caminho interrompido ou terminal cheio pausa o envio, preservando a água. Lote, destino e tipo da água persistem no save e na replicação. Campos adicionados: `MachineState.transferTerminal`, `transferRemaining`, `transferPure`; `pendingSaleLitres` pode incluir a água em envio, acima da capacidade instantânea.

## Origem das mudanças

- `RobotTraffic.cs`, `AutomationEngine.cs`, `RobotNavigation.cs`, `AutomationWorld.cs`: reservas, corredores, recuperação, seleção e consultas físicas de navegação.
- `WaterAutomation.cs`, `AutomationState.cs`, `BetaAutomation.cs`: comando de envio, transferência física validada, lote e botões no painel existente.
- `RobotTrafficValidation.cs` e testes: regressões com frota, retomada de tarefa e venda de 5.000 L.

Neve, montanhas, materiais, clima, iluminação e configurações gráficas globais preservados. A interface desta revisão não recebeu inspeção visual interativa; os testes verificam regras e mundo em execução.

## Validação

75/75 Edit Mode e 18/18 Play Mode aprovados na cópia isolada do projeto. Incluem seis veículos disputando duas docas por 240 s simulados, veículo passando perto de uma doca já reservada, retomada de uma tarefa marcada depois da recarga e venda de 5.000 L com terminal limitado a 2.000 L instantâneos. O envio foi preservado na serialização e a água recém-produzida continuou armazenada após concluir a autorização.

Na cena real da demo, uma bateria reduzida à reserva de retorno inicia a ida à usina. Os seis veículos confirmaram recarga, saída e trabalho novamente, com terreno e colisões reais. O cenário separado completou extração, transporte, processamento, recarga, calor, save e reconstrução, coletando mais de 14 m³ em vários ciclos. A demo de água reconstruiu 12 conexões e conservou estoques após salvar/carregar.

Tentativas anteriores do novo teste detectaram estacionamento inacessível e apropriação de doca por um veículo passando nas proximidades; ambas foram corrigidas antes da rodada final. Um ensaio inicial também forçava baterias abaixo da reserva necessária para o trajeto; o ensaio final usa o limiar real de retorno. Não há criação de energia para resgatar um veículo esgotado distante da usina.

XMLs e resumo em `Docs/Validation/traffic-*`. Os benchmarks de FPS anteriores não foram repetidos nesta revisão de tráfego. As linhas de resumo do painel B foram afastadas dos botões para evitar sobreposição; esse ajuste final foi compilado na build, sem inspeção visual interativa.
