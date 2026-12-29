# Progressão e balanceamento v3

A revisão mede orçamento térmico total, limpeza real, raio, alcance e tempo de trabalho por carga. Equipamentos manuais pedem atenção contínua; automação tem um adicional de preço pelo trabalho sem pilotagem. Quebradores extraem gelo para a indústria; ferramentas térmicas remuneram relatórios. Esses produtos não são somados como se fossem a mesma atividade.

| Equipamento | Preço | Calor total/s | Alcance | Raio | Uso contínuo base |
|---|---:|---:|---:|---:|---:|
| Secador doméstico | 0 | 1 | 4,5 m | 0,35 m | 33,3 s |
| Secador profissional | 250 | 3,5 | 6 m | 0,6 m | 22,2 s |
| Soprador térmico | 800 | 10 | 8,5 m | 1,1 m | 15,4 s |
| Pistola térmica | 1.700 | 25 | 12 m | 2 m | 11,1 s |
| Lança-chamas Aurora | 4.500 | 60 | 16 m | 3 m | 8,3 s |
| EX-1 Demolidor | 45.000 | 370 | 18 m | 6 m | 15 s |
| EX-2 Colosso | 110.000 | 820 | 24 m | 7,5 m | 25 s |
| Drone térmico | 12.500 | 25 | voo autônomo | 2,8 m | consumo 14 kW + voo |
| Drone térmico avançado | 30.000 | 65 | voo autônomo | 3,8 m | consumo 28 kW + voo |
| Carro térmico (dirigindo) | 150.000 | 1.100 | 60 m | 4,2 m | consumo 80 kW + condução |
| Piloto automático (melhoria do carro, migração 4) | +60.000 | usa o canhão do carro | — | — | — |
| Disco térmico | 600.000 | 2.600 | emissor inferior | múltiplos emissores | consumo 180 kW + voo |

As potências acima são o total compartilhado pelos emissores, não por mão ou bocal. Calor/s não é m³/s: a resistência e o contato com a superfície alteram a produção. As melhorias atuais continuam funcionando; o lança-chamas maximizado também faz parte do teste para evitar comparar um traje com uma ferramenta incompleta.

## Indústria

Linha de água inicial, $ 7.000: usina de energia 2.500, quebrador 2.500, usina de água 1.500 e terminal 500. Opcionais: purificador 5.000 e esteira 250. Melhorias, uma por máquina: usina de energia 5.000 (até 240 kW, recarga de 90 kW), quebrador 6.000 (esforço 16, carga 8 m³), usina de água 8.000 (de 4,2 para 8,4 m³ de gelo por minuto). Estação de drones: 8.000; doca veicular: 12.000.

Água bruta: 0,40/L; purificada: 0,80/L, com rendimento de 90%; 900 L por m³ de gelo. O ritmo da usina de água, uma por jogador, é o teto do ganho, qualquer que seja o número de quebradores. A venda é automática.

Medido no simulador, com a busca de caminho em partes, como no jogo. A renda se mantém durante todo o teste:

| Linha | Custo | Duração do teste | $/min | Paga em |
|---|---:|---:|---:|---:|
| Inicial | 7.000 | 120 min | 954 | 7 a 8 min |
| 2 quebradores e purificador | 14.500 | 80 min | 2.497 | 6 min |
| 2 quebradores, purificador e todas as melhorias | 39.500 | 60 min | 4.966 | 8 min |
| 3 quebradores, purificador e todas as melhorias | 48.000 | 60 min | 5.176 | 9 min |

Partida inteira com o robô casual sozinho, já com o começo rápido, uma execução por caso:

| Semente | 99,9% sem água | 99,9% com a linha | Linha pronta | A linha vendeu |
|---|---:|---:|---:|---:|
| 1 | 4,55 h | 4,67 h | 52 min | $ 174.296 |
| 2 | 4,54 h | 4,53 h | 49 min | $ 407.882 |
| 3 | 4,48 h | 4,47 h | 52 min | $ 303.543 |

A linha rende muito mais do que custa e não encurta o jogo. O tempo total não muda porque a renda dela pesa no meio do jogo e some no fim: a partida toda rende perto de $ 6 milhões, e a última parte depende de quanto o disco derrete, não de dinheiro. Comprada antes do lança-chamas, ela o atrasa de 6 a 9 minutos. Comprada logo depois, não o atrasa: o EX-1 chega de 2 a 8 minutos mais tarde e o primeiro disco, de 1 a 6 minutos mais cedo (3 sementes). O robô monta tudo de uma vez, assim que tem o dinheiro; uma pessoa leva mais tempo.

## Persistência e co-op

AutomationRules.Validate aplica a migração 3 aos catálogos e às regras de saves antigos. Baterias, estoques e cargas existentes nunca são reduzidos; não há mudança em saldo, máquinas compradas ou água armazenada. IDs e preços de reembolso de equipamentos descontinuados são preservados. As regras continuam autoritativas no host e viajam no snapshot existente.

## Reproduzir testes

Na cópia isolada MeltAntartica-balance, menu Melt Antarctica / Balance / Run live comparison: Play Mode real, alvo idêntico restaurado, cinco segundos por item, bateria finita, neve e gelo. Inclui lança-chamas com todas as melhorias. Menu de automação: ciclos reais de navegação/recarga/trabalho/entrega com tempo de simulação acelerado, mais ensaios térmicos controlados. Os dois modos renderizam o jogo e produzem JSON e imagens, sem alterar saves do jogador.

Os resultados finais e eventuais limitações são registrados em resultados.md após a execução. Os testes são comparações controladas de produção; não substituem uma campanha completa de várias horas.

Melhorias: ver "Três melhorias únicas" no fim desta página. Consumo dos veículos reduzido para incluir recarga no desempenho sustentado: carro manual 80 kW e automático 90 kW, disco 180 kW. Não é necessário esperar uma carga completa para desatracar.

## Começo rápido (28/12)

Só mudam os cinco primeiros equipamentos, as melhorias dos quatro primeiros e o bônus das zonas. Preços e potências do EX-1 em diante continuam iguais. O bônus ganha 40% do valor do gelo da zona, com teto de $1.500, então pesa nas zonas pequenas perto da base.

Partidas do robô fora da Unity, com o derretimento do commit 8e26a04. Casual sozinho, em minutos:

| Compra | Antes | Agora (3 partidas) |
|---|---:|---:|
| Primeira melhoria | 4 a 5 | 2 a 3 |
| Secador profissional | 17 a 20 | 8 a 9 |
| Soprador térmico | 49 a 51 | 19 a 21 |
| Pistola térmica | 82 a 83 | 32 a 35 |
| Lança-chamas Aurora | 116 a 119 | 46 a 49 |

| Até 100% do mapa | Antes (h) | Agora (h) |
|---|---:|---:|
| Focado, sozinho | 4,0 | 3,0 |
| Casual, sozinho | 5,9 a 6,0 | 4,6 a 4,7 |
| Distraído, sozinho | 7,9 | 6,2 |
| Casual, 2 jogadores | 4,6 | 3,4 |
| Casual, 4 jogadores | 4,3 | 2,7 |

## Três melhorias únicas (28/12)

Cada equipamento de derreter tem três melhorias, cada uma comprada uma vez: potência (o dobro), bateria (dura o dobro e enche no mesmo tempo) e raio (50% maior). Alcance, eficiência e recarga saíram. EX-1 em diante, água e carro não mudam. Esta tabela substitui os preços do "Começo rápido".

| Equipamento | Preço | Potência | Bateria | Raio |
|---|---:|---:|---:|---:|
| Secador doméstico | grátis | 30 | 10 | 10 |
| Secador profissional | 450 | 100 | 20 | 20 |
| Soprador térmico | 1.500 | 250 | 50 | 60 |
| Pistola térmica | 4.000 | 700 | 150 | 250 |
| Lança-chamas Aurora | 11.000 | 5.000 | 1.500 | 2.500 |

Os equipamentos subiram de preço porque as melhorias ficaram fortes e baratas: com os preços antigos o lança-chamas chegava em 27 a 33 minutos.

Minutos até cada compra, casual sozinho, três partidas do robô:

| Compra | Melhorando | Só juntando dinheiro |
|---|---:|---:|
| Secador profissional | 9 a 10 | 9 a 11 |
| Soprador térmico | 20 a 21 | 22 a 25 |
| Pistola térmica | 32 a 36 | 38 a 44 |
| Lança-chamas Aurora | 47 a 51 | 57 a 65 |

Saves antigos são convertidos ao abrir (`ToolUpgrades.Migrate`): qualquer nível de potência ou raio vira a melhoria única, bateria, eficiência ou recarga viram a bateria, e o que foi pago além dos preços novos volta em dinheiro.
