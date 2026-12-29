# Histórico

## Os drones não param mais no meio do trabalho

- Eles miravam em restos de gelo que nem aparecem na tela e ficavam parados no ar para sempre. Agora só miram no que dá para derreter e limpam a área até o chão.
- A área marcada para drones e quebradores conta só o gelo que aparece, então ela chega mesmo a "concluída".
- O aviso do drone diz quando ele terminou e pede outra área, e quando está só recarregando.

## Dinheiro infinito só na demonstração

- No Play do Unity, as partidas normais tinham dinheiro infinito. Agora ele fica só na demonstração; partidas salvas mantêm o saldo e o que já foi comprado.
- A opção do Inspector e o argumento `-infiniteMoney` saíram.

## O quebrador quebra tudo o que alcança

- Ele não fica mais preso na vala que ele mesmo cava em gelo baixo, dizendo que está sem acesso. Agora quebra primeiro tudo o que alcança de onde está e, se ficar cercado, abre uma saída.
- Gelo vem primeiro. Quando não há mais gelo ao alcance, ele remove a neve também, em vez de parar.
- Gelo raso também: a borda baixa em volta do pátio sai até o chão.
- Área marcada atrás do gelo: ele abre, da usina de energia até lá, uma passagem da largura dele.
- Se o gelo travar as rodas, ele quebra o que está no caminho. Sem nada ao alcance, volta para perto da usina e tenta de novo.
- Longe da base ele anda só por chão limpo, para não ficar sem volta com a caçamba cheia.
- Quando não há mesmo o que fazer, a mensagem diz para mudar o quebrador de lugar ou marcar outra área.

## Três melhorias por equipamento, compradas uma vez

- Cada equipamento de derreter tem só **potência**, **bateria** e **raio**. Cada uma é comprada uma única vez e a diferença é grande: o dobro de potência, o dobro de bateria e 50% a mais de raio.
- Melhorar agora compensa: quem melhora chega ao lança-chamas uns 10 minutos antes de quem só junta dinheiro.
- Preços novos: secador profissional $ 450, soprador $ 1.500, pistola $ 4.000 e lança-chamas $ 11.000.
- Saves antigos são convertidos sozinhos, e o que foi pago além dos preços novos volta em dinheiro.

## Linha de água simples e que vale a pena

Montar a linha agora são quatro peças: usina de energia, quebrador, usina de água e terminal, $ 7.000 ao todo. Elas se ligam sozinhas quando ficam perto e a água é vendida sem nenhum clique.

- A usina de energia é o coração da base: alimenta tudo a até 40 m e mostra "usando X de Y kW". Se ficar sem gelo e sem energia, um gerador pequeno religa a linha sozinho.
- O quebrador procura gelo e trabalha sozinho assim que é colocado. Marcar a área no mapa continua possível.
- Os canos aparecem sozinhos entre máquinas a até 12 m. A esteira é opcional: o quebrador despeja direto na usina.
- A usina avançada e o quebrador avançado saíram da loja. Cada máquina tem uma melhoria no painel **B**: usina de energia $ 5.000, quebrador $ 6.000, usina de água $ 8.000 (o dobro de gelo por minuto).
- O purificador ($ 5.000) é opcional e deixa o litro valendo o dobro. Uma usina de água por jogador.
- Água a $ 0,40 por litro (era 0,06) e purificada a $ 0,80 (era 0,14). A linha de $ 7.000 rende cerca de $ 950 por minuto e se paga em uns 8 minutos.
- Divisor, reservatório e cano avulso saíram do jogo.
- Quebradores não ficam mais parados um de frente para o outro, na fila de descarga, tentando sair da recarga, insistindo em gelo sem caminho ou diante de uma saliência estreita. Antes a linha podia parar de render depois de meia hora.
- Saves antigos: usina e quebrador avançados viram a máquina normal já melhorada; divisor, reservatório e cano são reembolsados com a água e o gelo que tinham dentro.

## Partida salva protegida e tutorial

- Com partida salva, o menu destaca **Continuar**, com o dinheiro e a % derretida. "Nova expedição" e "Criar sala LAN / IP" perguntam antes de trocar de partida.
- Ao começar outra, a anterior é copiada para a pasta `old-expeditions`, ao lado do save, e volta pelo menu em **Partidas antigas**. Se a cópia falhar, a partida nova não começa. Ao recuperar uma, a atual fica guardada no lugar dela.
- **Excluir** apaga de vez a partida de "Continuar" ou uma das antigas. Pergunta antes, porque não tem volta.
- Um save que não abre não vira mais partida nova por cima dele. Uma sala que não abre (porta em uso) também não grava mais por cima do save.
- Tutorial em toda partida nova, um passo de cada vez, sem travar o jogo: andar e olhar, derreter a neve marcada com um círculo, recarregar, ler o mapa, juntar o valor, enviar o relatório e comprar a primeira melhoria. Cada passo avança quando a pessoa faz a ação e destaca na tela o que explica. Segurar **T** pula; a primeira compra encerra. "Continuar" retoma do mesmo passo. Dá para desligar em Configurações.
- Testes e execuções automáticas usam uma pasta de save própria e não tocam na partida de quem joga.

## Relatórios perto da porta e valores das melhorias

- Os dois computadores trocaram de lugar: Relatórios fica perto da porta e Equipamentos, no fundo da base.
- Cada ferramenta, exoesqueleto e máquina que derrete ou quebra gelo mostra a **Força** e uma barra comparando com a mais forte da lista. A força da ferramenta já conta as melhorias. A dos quebradores é convertida para a mesma escala: é o calor que tiraria a mesma quantidade de gelo.
- Cada melhoria mostra o valor de agora e o do próximo nível, como "2,4 → 3,2". Eficiência aparece em segundos de uso contínuo e Recarga, em segundos para encher segurando R.
- Os valores da tela e os da simulação saem da mesma regra (`ToolRules`). Preços e potências não mudaram.

## Um carro térmico só, com piloto automático

O carro que se dirige e o carro automático viraram um só. Você sempre pode dirigir; o piloto automático é uma melhoria que faz o carro trabalhar sozinho na área marcada no mapa. Entrar assume o volante e sair devolve o trabalho ao piloto.

- Carro $ 150.000 (como na progressão v3) e piloto $ 60.000: o carro que trabalha sozinho continua custando $ 210.000 ao todo.
- O piloto anda sobre neve e gelo, não só em rocha limpa, e derrete a face mais alta que enxerga. Antes ficava parado a maior parte do tempo. Também derrete o gelo que fica entre ele e a área, em vez de rodear a montanha.
- Ritmo medido: de 85 a 100 m³/s dirigindo e cerca de 70 m³/s no piloto, em montanha alta. O piloto também limpa a película fina de neve que fica sobre a rocha.
- Saves antigos: o carro automático vira o carro com o piloto instalado, com a mesma bateria e a mesma área.
- Salvar com o canhão apontado para baixo não invalida mais o save.

## Um som para cada equipamento

- Os dois secadores, o soprador amarelo, o vermelho a bateria e os dois exoesqueletos têm cada um o seu som, no lugar do sopro único, todos no mesmo volume.
- Ao ligar, volume e tom sobem juntos; ao soltar, caem juntos, no tempo de cada equipamento. Na troca, o som antigo termina enquanto o novo começa, sem corte. Os colegas se ouvem do mesmo jeito, em 3D.
- O lança-chamas virou um rugido forte, mais alto que as outras ferramentas, com uma explosão de partida a cada vez que acende. Cliques repetidos não empilham explosões: há um intervalo mínimo de 0,5 s.

## Gelo e neve molhados ao derreter

- Onde o calor encosta, a neve e o gelo escurecem um pouco e ganham brilho de molhado, com transição suave. Quando o calor sai, secam em cerca de 5 s. Vale também para os colegas e os exoesqueletos.
- O vapor antigo, azulado no gelo, saiu. Ficaram poucos fiapos claros e transparentes que sobem do ponto quente e somem em até 1,6 s, sem tapar a visão.
- O brilho laranja que piscava no gelo aquecido também saiu.
- Só a aparência mudou: a quantidade e a velocidade do derretimento são as mesmas.

## Som novo de derreter

- As ferramentas trocaram o zumbido sintético por um sopro quente em duas camadas: o grave entra primeiro, o ar abre aos poucos e, ao soltar, tudo some sem corte. As mais fortes soam mais graves e encorpadas. Vale também para o lança-chamas, as luvas dos exoesqueletos e os colegas, que se ouvem em 3D.
- Gotas, estalinhos e um chiado bem baixo tocam no ponto em que o calor encosta em neve ou gelo, e só ali. Ao parar, algumas gotas ainda caem por cerca de um segundo.
- Um pedaço grande (10 m³ ou mais) que se solta estala e depois cai na neve; o sopro abaixa enquanto isso. Há um intervalo mínimo de 4 s entre um e outro, e quem entrou na partida também ouve.
- O "plim" de zona limpa agora sai do mesmo sistema (`MeltSounds.PlayZoneClear`), com o mesmo volume de antes.
- Todos seguem o volume de efeitos. Passos, porta, cliques e vento não mudaram.

## Achados mais valiosos e veículo antigo no mapa

- O **Veículo antigo** (épico) agora está enterrado no gelo, à frente da porta da base. A Coleção pode ser completada: os seis tipos existem no mapa.
- Cada objeto tem valor próprio, pago uma única vez: Lata $ 150, Relógio $ 400, Sonda $ 600, Veículo antigo $ 3.000, Fóssil $ 6.000 e Fragmento anômalo $ 15.000. Os nove achados somam $ 26.750 (antes, os oito existentes somavam $ 875).
- Saves anteriores continuam abrindo e recebem o veículo. Se o gelo daquele ponto já derreteu, ele aparece no gelo mais próximo. O que já foi pago não é pago de novo nem recebe diferença.

## Partida nova começa em $ 0

Três objetos enterrados ficavam em pontos sem gelo e contavam como achados logo no início, o que dava $ 210 e três descobertas sem derreter nada. Eles foram para pontos próximos com gelo e só contam quando esse gelo derrete. Saves antigos continuam abrindo: quem já recebeu mantém o dinheiro e as descobertas, sem receber de novo.

## Base com dois computadores

A base passou de sete computadores para dois. Equipamentos reúne três menus: ferramentas (compra e melhorias na mesma tela), exoesqueletos e máquinas, este com as categorias à esquerda e um atalho para "Minhas máquinas". Relatórios mostra só o que foi derretido desde o último envio e o valor a receber.

- O valor dos objetos recuperados é pago junto com o relatório; não há mais venda separada.
- Saíram os computadores de oficina, recuperação, arquivo, expedição e energia. A coleção continua no Tab e a ferramenta recarrega sozinha ou com R.
- Os dois exoesqueletos e as cinco ferramentas ficam em exposição na base.
- O preço das melhorias mostrado na tela agora é o mesmo que é cobrado.

## Desempenho: sem limite de FPS e jogo bem mais leve

O limite de FPS agora vem como "sem limite" (configurações antigas com 30, 60 ou 120 passam para sem limite uma vez); o botão nas opções alterna entre sem limite, 30, 60, 120, 144 e 240.

Medido numa build de desenvolvimento a 1920x1080 com GTX 1060 3GB, na base de demonstração: na qualidade Alta o jogo foi de 64 para 113 FPS olhando as máquinas e de 55 para 97 FPS derretendo uma montanha com o lança-chamas. Na Ultra (o visual de antes) foi de 64 para 97 FPS.

- Terreno de gelo: a leitura do volume para os pedaços que vão ser refeitos e o cozimento das colisões do PhysX rodam em paralelo nos núcleos livres. O custo no processador principal caiu de 5 ms para 1,3 ms por frame.
- Shader do gelo: o ruído usa uma textura pequena em vez de oito cálculos por amostra, as rachaduras usam um hash sem seno, e grãos finos, bolhas e microfissuras menores que um pixel deixam de ser calculados ao longe (lá eles só tremiam). A aparência continua a mesma.
- Simulação: os drones derretem em passos de 1/30 s (mesma quantidade de calor, mas o trabalho não cresce com o FPS), a busca de rota dos robôs usa no máximo 1 ms por frame e o laço do calor descarta primeiro as células fora do alcance. A automação caiu de 1,9 ms para 0,8 ms por frame.
- Qualidade gráfica: Baixa, Média, Alta e Ultra agora mudam de verdade a renderização (antes só havia um nível no PC). Baixa: 70% da resolução com FSR, uma cascata de sombra. Média: 85% com FSR, duas cascatas. Alta: resolução cheia, duas cascatas, sem oclusão de ambiente. Ultra: o visual completo de antes, com oclusão de ambiente e quatro cascatas. As mudanças vão para uma cópia do pipeline em memória; os assets do projeto não são alterados.
- Novo teste de desempenho (ProfileDemoFrame, ou o executável com -frameProfile) mede o frame sem limite e lista o custo de cada sistema.

## Visual novo dos equipamentos e robôs

Máquinas, robôs, drones, carros térmicos, máquinas de água e ferramentas de mão trocaram as formas arredondadas por peças de acabamento industrial: chapas com chanfro, carcaças lisas e uniformes, perfis quadrados em trilhos, alças e estruturas, e parafusos sextavados. Rodas, mangueiras, canos e cabos continuam redondos. As ferramentas de mão foram remodeladas (carcaça fundida, grade de entrada com aletas, aletas de refrigeração, gaiola quadrada no cano, empunhadura emborrachada com ressaltos, bateria e luzes de status), e os robôs ganharam barra de faróis, para-lamas, degraus, antena e placas de aviso.

As texturas novas (1024 px cobrindo 2 m) têm painéis com emendas e rebites, tampas de inspeção, tinta lascada mostrando o aço, primer nas bordas, riscos, sujeira escorrendo das emendas e pintura com textura de casca de laranja. O aço é escovado e a borracha é fosca. A cor fica gravada na textura e oclusão, metal e brilho vêm de um mapa só. Para desempenho, as chapas usam malhas compartilhadas por tamanho, as texturas são comprimidas e o número de materiais não mudou. Os 20 modelos passaram de 220 mil para 89 mil triângulos.

## Neve e gelo reformulados

O derretimento agora escava cavidades lisas e arredondadas. A causa das ondulações, manchas e fragmentos era dupla: uma célula com qualquer resto de massa continuava desenhada como cheia e sumia de uma vez, e o feixe escolhia só células expostas e visíveis, o que derretia de forma salteada. Agora a superfície desce de forma contínua conforme a massa sai, o feixe derrete uma esfera suave em volta do ponto atingido (mais fundo com mais tempo e potência), restos que já seriam invisíveis são limpos e migalhas soltas de menos de 1,5 m³ derretem em vez de virar blocos flutuantes. As normais vêm do campo de densidade suavizado, sem dobras na luz, e a colisão continua acompanhando a malha.

A neve virou uma camada clara sobre o gelo: na parede da cavidade aparece a faixa de neve com borda cristalina e o gelo azul abaixo, separados por uma linha curva calculada por pixel a partir da base original da camada. O shader novo dá à neve grãos finos, cristais que brilham ao sol, ondulações de vento, variações de branco, cinza-claro e azul frio, e acabamento fosco. O gelo glacial tem azul profundo e ciano, rachaduras irregulares, estrias, bolhas de ar em camadas internas, brilho controlado e uma translucidez aparente barata.

Ajuste: o calor de cada equipamento (ferramenta do jogador, drones, canhões, exoesqueleto) agora derrete de fora para dentro: só a superfície que o feixe alcança perde massa, com mais força nas faces voltadas para ele, e cada célula encolhe aos poucos. Antes o interior escondido era esvaziado junto e depois partes inteiras sumiam de uma vez. A malha em volta do ponto aquecido é refeita inteira, dez vezes por segundo, em vez de pedaço por pedaço, e a superfície fica molhada e brilhante em volta do feixe.

Ajuste: o gelo agora derrete só onde o fogo ou o ar quente passa, acompanhando o feixe a cada frame. A malha em volta de cada ponto aquecido (as duas mãos do exoesqueleto, o lança-chamas, máquinas) é refeita em threads paralelas e trocada inteira de uma vez, sem atraso e sem frestas entre pedaços. O gelo cortado não se solta mais em placas flutuantes; quebras estruturais ficam desligadas por padrão, como as avalanches. O custo por frame com o lança-chamas caiu pela metade.

Correção: derretendo com as duas mãos do exoesqueleto aparecia um corte transparente na superfície. Parte dos pedaços em volta do calor ficava esperando na fila com a superfície antiga ao lado da nova. Agora todos os pedaços que o calor alcança são refeitos juntos, e um pedaço cuja reconstrução falhe volta para a fila em vez de ficar preso.

Ajuste: um pedaço de gelo e neve que fica totalmente solto (por exemplo o topo de uma montanha cortado por baixo) não fica mais flutuando. Ele cai acelerando, uma célula por vez, e pousa como parte do terreno, onde continua derretível. Não é criada placa rígida, e as quebras de saliências por peso continuam desligadas.

O deslizamento granular da neve e os desabamentos estruturais do gelo ficaram desligados por padrão (o código continua, atrás das opções `snowSliding` e `structuralCollapse`). A neve sem nada embaixo ainda cai reto, para nunca flutuar. Um teste novo derrete terreno plano e encosta de montanha e confere a profundidade ao longo do tempo, a ausência de migalhas, a colisão e o material mostrado.

## Física do gelo

O gelo agora tem resistência estrutural. Perto de cada remoção, o jogo mede a distância de cada bloco de gelo até um apoio real (chão ou rocha). Subir por uma coluna não conta; cada passo para o lado ou pendurado conta 1. O gelo a mais de 8 m de um apoio se solta e cai como bloco. Isso vale para a ponta de uma ponte que perdeu um pilar e para o meio do teto de um túnel largo. Túneis estreitos continuam de pé. O bloco que cai pode ser derretido no ar e, quando para, volta para o terreno para ser limpo normalmente. A checagem olha só uma caixa em volta de cada remoção, uma por tick, e custou no máximo 2 ms nos testes. O gelo apoiado na rocha também conta como sustentado, e massas que assentam não atravessam mais a rocha. O laboratório de neve ganhou uma ponte de gelo de 12 m para testar isso.

## Física da neve

A neve agora é granular e simulada na própria grade de voxels, sem corpos rígidos. Quando o gelo abaixo some, ela cai, em vez de desaparecer ou ficar flutuando. A neve que já se moveu escorrega pelas encostas com mais de 45° e se acumula nas superfícies de baixo, formando montes. A neve compactada que nunca se moveu fica presa nas bordas e só cai quando perde o apoio. Só as células afetadas por uma mudança são processadas, em passadas de até 3000 células (20 por segundo); um mundo parado não custa nada. A neve caída continua removível e o deslocamento não conta como remoção, então não há recompensa duplicada. Ao carregar um save, a neve volta a se mover de onde parou.

Ajuste: a neve perto de onde algo foi removido agora também desliza encosta abaixo quando o terreno cai de forma íngreme. O alcance é de poucas células, então abrir um buraco solta a neve em volta e não a montanha inteira. A neve que cai solta um pó visível (um único sistema de partículas).

O mundo de demonstração ganhou um laboratório de neve (F5 leva até ele, F6 reconstrói) com pilar, beiral, escada de gelo e neve encostada numa parede, para derreter o gelo e ver a neve cair e deslizar.

## Desempenho em sessões longas

Corrigida a queda de FPS depois de alguns minutos de jogo. O derretimento à distância, de canhões e drones, verificava a linha de visão de cada célula desde o emissor, então ficava mais caro à medida que o alvo se afastava: num teste de 6 minutos a simulação ia de 8 ms para 63 ms por quadro. Agora a verificação parte de um ponto do próprio feixe, perto da zona de trabalho, e a busca de alvo do canhão só traça as melhores colunas, mantendo a simulação estável em 5 a 6 ms. Blocos de gelo soltos voltam ao terreno quando param, em vez de seguirem como corpos físicos para sempre, e a verificação de sustentação não repete o mesmo trabalho a cada quadro quando o limite de blocos soltos é atingido. Há um teste de desempenho longo, sob demanda, na categoria Performance.

## Mundo de demonstração

O mundo de demonstração tem todas as máquinas atuais funcionando ao entrar: quebradores, drones, estações, canhões básico e avançado, usinas, esteiras e as duas linhas de água. A energia infinita vem ligada (as usinas nunca ficam abaixo de 75%) e alterna com F4 para testar as prioridades com a energia real. Esse modo nunca é salvo, então não afeta a partida normal.

## Prioridades de energia

Esteiras, robôs, linhas de água, estações de drones e canhões têm prioridade de energia configurável no painel: alta, média ou baixa. O padrão automático é alta para extração e água, média para estações e canhão básico, e baixa para canhão avançado. Cada nível abaixo da alta deixa uma reserva na usina (25% para média, 50% para baixa), então as prioridades maiores continuam rodando quando falta energia. Quando falta energia, as máquinas pausam com segurança: robôs mantêm a tarefa, drones ficam na estação e canhões interrompem o disparo. Todos retomam o trabalho quando a energia volta. A tela mostra um aviso com o número de máquinas aguardando energia, e o painel da usina resume os consumidores por prioridade.

## Mapa de seleção

Cada máquina tem um raio máximo de área: quebrador básico 8 m, avançado 14 m, drone básico 10 m, avançado 18 m e canhão avançado 16 m. A autoridade da partida valida esse limite. O mapa mostra o setor bloqueado enquanto a Estação 02 não é liberada, tem legenda de neve, gelo e rocha limpa, e o controle de raio respeita o limite da máquina selecionada.

## Canhões térmicos

Novos canhões térmicos básico (somente manual) e avançado (manual ou automático). Qualquer jogador da equipe pode operar um canhão com G: o cano segue a mira da câmera e o clique dispara um feixe que consome energia da usina ligada. Afastar-se libera o controle. O modelo avançado em modo automático limpa sozinho uma área marcada dentro do alcance (70 m), mirando sempre o ponto mais alto visível, e só usa o excedente acima de 25% da usina. O derretimento rende dinheiro e progresso, nunca gelo ou água. O mundo de demonstração tem um canhão de cada tipo.

## Drones térmicos

Os derretedores terrestres foram substituídos por drones térmicos básico e avançado, com estação de recarga de quatro plataformas ligada a uma usina. Os drones voam acima do relevo e da central, derretem a área marcada de cima para baixo sem sobrepor o trabalho de outros drones, voltam para recarregar e retomam a tarefa; ao terminar, pousam na base. O derretimento rende volume para relatório (dinheiro e progresso), nunca gelo ou água. A estação só usa o excedente acima de 25% do armazenamento da usina, então esteiras e quebradores têm prioridade. Saves antigos devolvem o preço integral dos derretedores terrestres. Protocolo de rede 9.

## Quebradores e neve

Os quebradores agora removem a neve que cobre o gelo (descartada) quando não há face de gelo exposta, em vez de ficarem sem acesso.

## Correção do terreno

A camada de neve agora é medida na vertical de cada coluna e fica mais espessa nas encostas íngremes, eliminando as faixas de gelo azul que apareciam entre colunas de neve nas montanhas. Massas grandes que perdem apoio (topo de montanha escavado por baixo) assentam na própria grade e descem até tocar o material abaixo, preservando gelo e neve; antes viravam dezenas de corpos físicos sobrepostos que eram arremessados e sumiam. Pedaços pequenos continuam caindo como fragmentos físicos.

## Remoção da automação exclusiva de neve

Removidos o aspirador básico, o aspirador avançado, a estação de neve e a navegação de escalada criada só para eles, com loja, painéis, modelos, sons de sucção e linhas do mundo de demonstração. A neve continua no terreno e nas ferramentas manuais; os quebradores seguem descartando a neve e coletando apenas gelo. O derretedor industrial agora aceita só gelo sólido. Os números desses tipos ficam reservados: saves antigos carregam sem erro, as máquinas são retiradas, o preço volta uma única vez ao dono e a neve estocada é descartada sem pagamento. Protocolo de rede passa a 8.

## Refinamento da expansão de água

Reservatório cilíndrico com escada/visor, purificador de membranas, câmara térmica horizontal, tremonha, terminal de medição, divisor em dois braços e canister de neve dos aspiradores substituem os recipientes genéricos. Tubos com bocais, curvas, flanges e colisões substituem linhas ilustrativas; transferência depende do mesmo caminho físico desobstruído. Corrigidas colisões de esteira indevidamente aplicadas aos módulos de tubo. Removida navegação aérea dos seis robôs; seleção de trabalho e deslocamento usam o solo, e saves antigos suspensos descem sem perder carga/bateria. Cena, operação, obstrução e save/reload validados, com capturas e regressão.

## 0.6 — automação glacial

Integradas usinas básica/avançada, quebradores básico/avançado, esteira modular reta/curva e um derretedor. Compra na central, prévia de posicionamento, associação explícita, áreas, navegação, extração mecânica real, caçambas, lotes, processamento, energia kW/kWh, filas físicas de recarga, recuperação manual, pausa e reposicionamento com recursos preservados. Extração e calor possuem contabilidade separada. Carga inicial concedida uma única vez; dinheiro infinito não fornece energia/material.

Modelos 3D originais com articulações e animações; onze conjuntos de material/texturas, ícones, telas de estoque/energia e sete sons espaciais. Integração à geração runtime, save 5 e protocolo TCP 6 autoritativo. Corrigidas deriva de massa nas transferências e ocupação indevida de doca após carga completa. Testes e capturas em Docs/Automation e Docs/Validation; navegação, interface e desempenho ainda têm limites documentados.

## Bordas derretidas arredondadas — 0.5

Substituída a extração por tetraedros por Surface Nets com reconstrução cúbica, pontos compartilhados, orientação consistente e suavização limitada. Corrigidos salto de densidade ao remover apoio e invalidação de chunks vizinhos. Colisões estáticas usam a nova malha; materiais, massa, resistências e economia mantidos. Evidências em Docs/RoundedMelt.

## Refinamento visual das camadas — 0.5

Neve branca e fosca versus gelo glacial azul opaco, com mapas próprios, BRDF dielétrica, fissuras/riscos e rugosidade variável. Material persistente conectado ao runtime, cavernas e fragmentos; identificação tridimensional da massa e texturas que acompanham os corpos. Capturas de luz/sombra e testes de integração em Docs/FrozenSurface.

## 0.5 — neve/gelo volumétricos e testes sem limite de saldo

Substituída a remoção por altura por campo volumétrico esparso, duas camadas reais, superfícies interpoladas e chunks locais. Neve 1× e gelo 4× em Cryosphere.asset. Calor bloqueado por superfície intacta/objetos, teto remoto preservado, cavidades e colisões. Conectividade do núcleo com base/rocha inclui laterais e fronteiras; material desconectado cai agrupado, com neve e dano preservados. Fragmentos continuam derretíveis, sem renda ao desprender/mover. Relatórios e progresso usam volume real. Schema/protocolo 5 e migração de saves anteriores. Dinheiro infinito transitório do host: padrão no Editor, preços/saldo reais preservados, desligado por padrão em builds. Limites físicos e ambiente externo mantidos.

## Nova entrada, identidade DEGELO e balanceamento sonoro

Cobertura laranja em cápsula e letreiro legado substituídos por marquise estrutural chanfrada e logotipo geométrico original DEGELO. Fachada e parede interna recebem caixilhos recortados, juntas, ventilação e chapa texturizada. Folhas deslizantes com faces recortadas, proteção inferior e visores, mantendo o mecanismo físico. Som da porta com deslizamento/servo, vedação e batente. Passos reduzidos: ganho global 0,55 → 0,30, multiplicador interno 0,60 → 0,40; ganho interno combinado cai de 0,33 para 0,12. Volume da porta 0,18 → 0,24. Neve/terreno/céu, HUD e regras sem alteração.

## Telões, conteúdo por setor e áudio da estação

Sete monitores com dados reais específicos do operador/expedição e pictogramas de função; sete telões em TextMeshPro com Liberation Sans SDF, sem alterar tipografia do HUD. Placas internas antigas removidas. Fixação evita pilares; títulos ajustam tamanho. Armários e caixa de transporte com apoios e fechos, ferramentas expostas com berços. Porta com motor espacial sincronizado e inversão sem reinício; feedback local de botões e confirmação por estado aceito. Passos internos com ganho de 60%, bota amortecida, fonte separada e detecção por colisão; neve externa preservada. Volumes em StationAudio.asset. Neve, cenário externo, mecânicas e protocolo sem alteração.

## Bancadas completas e texturas persistidas

Substituídos os volumes visuais dos balcões por conjuntos com tampo recortado fino, gabinetes, puxadores, pedestal de monitor, tela com UVs dedicados, teclado e cabos. Primeira bancada de relatórios inspecionada antes da replicação. Novas imagens/materiais URP em Resources/CommandArt são carregados em runtime. Telas com diagrama ambiental e cabeçalho substituem retângulos ciano; sem emissão aditiva. Placas menores e marcações de canto substituem tapetes grandes. Piso com chapas e relevo; acessórios por função. Equipamentos usam os mesmos materiais persistidos e têm junta de serviço no bocal. Neve, exterior global, mecânicas e rede sem alteração.

## Acabamento industrial — equipamentos e central

Cinco ferramentas com carcaças segmentadas, chassis, grelhas, empunhaduras, proteção térmica, fixadores e placas. Lança-chamas com reservatórios retidos por cintas, conexões e mangueiras. Materiais compartilhados para metal pintado, aço exposto, borracha, polímero e vidro com mapas originais a 256². Central com revestimento modular, molduras, rodapés, consoles, armários e conduítes. Geometria visual independente das colisões; comportamento e emissões preservados. Nenhuma alteração à neve, ambientação externa, HUD, economia ou protocolo de rede.

## Revisão visual — neve, equipamentos e central

Neve com variação azulada, granulação e ondulações de vento; solo exposto mais escuro, terroso e pedregoso. Materiais com texturas originais geradas em runtime: pintura, borracha estriada, piso metálico e interface gráfica das telas. Carcaças de ferramentas curvas com perfil próprio, bocais e aros. Peças retangulares recebem malha chanfrada; central com colunas cilíndricas, cobertura arredondada, nervuras e controles físicos nos consoles. Modelos continuam 3D, com movimento e efeitos existentes.

## Ajustes 0.4 — neve e secadores

Removidos texto e barra de gelo restante da mira. Passos no gelo usam ruído filtrado com compressão e arrasto suaves de neve, sem o ataque seco anterior. Consumo do secador doméstico reduzido de 7 para 3,5 energia/s (cerca de 29 s de uso com carga básica); profissional de 9 para 5 (20 s). Catálogo salvo e valores padrão sincronizados.

## 0.4.0 — 16/12/2026

Degelo circular por raio/alcance do equipamento em campo fino 512², interpolação de superfície e detalhe de malha local, substituindo rebaixamento por blocos de 3 m. Cinco rigs animados com modelos e sons próprios, ar quente, fogo/fumaça/luz e passos por superfície. Uma central acessível com sete setores substitui casinhas de serviços. Removido dinheiro instantâneo por gelo: m² concluídos e bônus ficam pendentes até relatório ao chefe no balcão correto. Relatórios não pagam duas vezes. Schema/protocolo 4, compressão limitada e migração 1–3. Validação: 36 checks, 17 Edit Mode, 5 Play Mode e quatro executáveis.

## 0.3.0 — 16/12/2026

Área de degelo ampliada de 7.560 para 36.864 m². Removidas travas de coordenadas e barreira transparente; adicionados paredões físicos de neve e crista de neve na passagem regional. Implementadas 4.096 partes de gelo, interpolação de remoção por trecho, faces de escavação e solo permanentemente limpo ao finalizar. Calor, energia, vapor e pagamento são interrompidos sobre terreno concluído. Novos materiais procedurais com luz e sombra, textura circular de vapor, brilho térmico, indicador local no HUD, ferramentas menores e detalhes na base. Snapshot compacto de protocolo 3 e migração de saves 1/2 para schema 3. A validação de build agora rejeita também erros de shader mesmo se a Unity indicar Succeeded.

## 0.2.0 — 16/12/2026

Substituídas geleiras isoladas por uma única superfície congelada com montanhas, vales e cobertura contínua. Calor agora deforma a espessura local do terreno e atualiza MeshCollider; o basalto aparece na superfície descongelada. Laboratório e estação soterrados e oito descobertas esparsas substituem o padrão de um prêmio por bloco. Adicionada migração de saves 1 → 2 com preservação econômica e da porcentagem regional; protocolo de rede 2 para o novo mapa.

## 0.1.0 — 16/12/2026

Preservado template 6000.7.0f1 em Git. Adicionados domínio autoritativo, cinco ferramentas, melhorias, economia, gelo procedural gradual, coleção, duas regiões, salvamento com backup, sessão TCP até quatro operadores, controlador FPS, menus iniciais, áudio original e ferramentas de build/validação. Integrações Steam e voz permanecem contratos futuros.

Validados 30 checks de domínio/transporte, cinco testes Edit Mode, dois Play Mode e sessões com dois, três e quatro executáveis. Corrigidas inicialização de MaterialPropertyBlock, referências de assembly e orientação das placas. Prévia da cena renderizada em Docs/Preview.png, sem HUD por usar renderização offscreen.
