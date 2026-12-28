# Progressão e balanceamento v3

A revisão mede orçamento térmico total, limpeza real, raio, alcance e tempo de trabalho por carga. Equipamentos manuais pedem atenção contínua; automação tem um adicional de preço pelo trabalho sem pilotagem. Quebradores extraem gelo para a indústria; ferramentas térmicas remuneram relatórios. Esses produtos não são somados como se fossem a mesma atividade.

| Equipamento | Preço | Calor total/s | Alcance | Raio | Uso contínuo base |
|---|---:|---:|---:|---:|---:|
| Secador doméstico | 0 | 0,8 | 4,5 m | 0,35 m | 33,3 s |
| Secador profissional | 400 | 2,4 | 6 m | 0,6 m | 22,2 s |
| Soprador térmico | 1.800 | 8 | 8,5 m | 1,1 m | 15,4 s |
| Pistola térmica | 6.000 | 24 | 12 m | 2 m | 11,1 s |
| Lança-chamas Aurora | 16.000 | 60 | 16 m | 3 m | 8,3 s |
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

Medido no simulador, 20 min por linha, com a busca de caminho em partes como no jogo quando indicado:

| Linha | Custo | $/min | Paga em |
|---|---:|---:|---:|
| Inicial (caminho em partes) | 7.000 | 864 | 8 min |
| 2 quebradores e purificador | 14.500 | 2.322 | 6 min |
| 2 quebradores, purificador e todas as melhorias (caminho em partes) | 39.500 | 3.162 | 12 min |

Partida inteira com o robô casual, uma execução por caso, com o derretimento anterior ao commit d559325:

| Semente | Sem água | Linha antiga | Linha nova | Compra e fica pronta |
|---|---:|---:|---:|---|
| 1 | 5,97 h | 5,88 a 6,16 h | 5,76 h | 106 e 107 min |
| 2 | 5,93 h | 6,71 a 6,74 h | 5,54 h | 110 e 110 min |

O robô monta a linha de uma vez, assim que tem o dinheiro; uma pessoa leva mais tempo. Ele também não compra as melhorias da linha.

## Persistência e co-op

AutomationRules.Validate aplica a migração 3 aos catálogos e às regras de saves antigos. Baterias, estoques e cargas existentes nunca são reduzidos; não há mudança em saldo, máquinas compradas ou água armazenada. IDs e preços de reembolso de equipamentos descontinuados são preservados. As regras continuam autoritativas no host e viajam no snapshot existente.

## Reproduzir testes

Na cópia isolada MeltAntartica-balance, menu Melt Antarctica / Balance / Run live comparison: Play Mode real, alvo idêntico restaurado, cinco segundos por item, bateria finita, neve e gelo. Inclui lança-chamas com todas as melhorias. Menu de automação: ciclos reais de navegação/recarga/trabalho/entrega com tempo de simulação acelerado, mais ensaios térmicos controlados. Os dois modos renderizam o jogo e produzem JSON e imagens, sem alterar saves do jogador.

Os resultados finais e eventuais limitações são registrados em resultados.md após a execução. Os testes são comparações controladas de produção; não substituem uma campanha completa de várias horas.

Melhorias: bases de custo 50/120/300/600/900 por ferramenta, mantendo os cinco níveis e os efeitos anteriores. O lança-chamas com todas as melhorias custa aproximadamente 38.370 ao todo, antes do EX-1 de 45.000. Consumo dos veículos reduzido para incluir recarga no desempenho sustentado: carro manual 80 kW e automático 90 kW, disco 180 kW. Não é necessário esperar uma carga completa para desatracar.
