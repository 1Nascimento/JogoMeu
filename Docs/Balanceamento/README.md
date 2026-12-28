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

Usinas: 2.500/7.500; avançada fornece até 240 kW e recarrega a 90 kW. Quebradores: 3.500/8.500, esforço 6/16, bateria mínima 0,4/1,2 kWh e carga 3/8 m³. Esteiras: 250, velocidade 1,25 m/s; divisor: 1.000, vazão 0,6 m³/s. Derretedor industrial: 2.500; reservatório: 1.000; purificador: 3.000; terminal: 2.000; tubo: 150. Estação de drones: 8.000; doca veicular: 12.000.

Água bruta: 0,06/L; purificada: 0,14/L, com rendimento de 90%. A conversão de gelo e as vazões físicas permanecem iguais. Uma linha completa conserva o prêmio por logística e processamento, sem o antigo rendimento de 445,50 por m³ contra 8 por m³ de relatório. Venda continua manual.

## Persistência e co-op

AutomationRules.Validate aplica a migração 3 aos catálogos e às regras de saves antigos. Baterias, estoques e cargas existentes nunca são reduzidos; não há mudança em saldo, máquinas compradas ou água armazenada. IDs e preços de reembolso de equipamentos descontinuados são preservados. As regras continuam autoritativas no host e viajam no snapshot existente.

## Reproduzir testes

Na cópia isolada MeltAntartica-balance, menu Melt Antarctica / Balance / Run live comparison: Play Mode real, alvo idêntico restaurado, cinco segundos por item, bateria finita, neve e gelo. Inclui lança-chamas com todas as melhorias. Menu de automação: ciclos reais de navegação/recarga/trabalho/entrega com tempo de simulação acelerado, mais ensaios térmicos controlados. Os dois modos renderizam o jogo e produzem JSON e imagens, sem alterar saves do jogador.

Os resultados finais e eventuais limitações são registrados em resultados.md após a execução. Os testes são comparações controladas de produção; não substituem uma campanha completa de várias horas.

Melhorias: bases de custo 50/120/300/600/900 por ferramenta, mantendo os cinco níveis e os efeitos anteriores. O lança-chamas com todas as melhorias custa aproximadamente 38.370 ao todo, antes do EX-1 de 45.000. Consumo dos veículos reduzido para incluir recarga no desempenho sustentado: carro manual 80 kW e automático 90 kW, disco 180 kW. Não é necessário esperar uma carga completa para desatracar.
