# Resultados no jogo

Unity 6000.7.0f1, Play Mode renderizado em janela de acompanhamento, com energia finita. Testes em cópia isolada MeltAntartica-balance, sem carregar nem gravar a expedição do jogador.

- 16 comparações de ferramentas e trajes: alvo restaurado entre equipamentos, neve e gelo, cinco segundos por amostra. Todas passaram, inclusive a comparação com o lança-chamas com todas as melhorias.
- 9 cenários de automação: recarga, retomada e trabalho dos dois quebradores e dois drones; ensaios térmicos dos drones, carro manual e disco; conclusão de uma área pelo carro automático. Todos passaram.
- 2 cenários adicionais de quebradores: mesmo terreno, posição, usina, esteira, percurso e energia cheia inicial. Ambos trabalharam e descarregaram sem amostras de bloqueio. Básico extraiu 6 m³; avançado 16 m³ em aproximadamente 183 s, incluindo deslocamento e descarga. Parte da carga avançada ainda estava no robô ao fim da janela.
- 5 regressões de migração: idempotência, preservação de capacidades, recursos/propriedade/dinheiro e reembolsos antigos, além da ordem dos equipamentos. Todas passaram.

## Comparação direta no gelo

| Equipamento | m³/s medidos |
|---|---:|
| Secador doméstico | 0,070 |
| Secador profissional | 0,210 |
| Soprador térmico | 0,700 |
| Pistola térmica | 2,100 |
| Lança-chamas | 5,344 |
| Lança-chamas com melhorias N5 | 14,560 |
| EX-1 | 33,170 |
| EX-2 | 73,813 |

O EX-2 entregou 2,225 vezes o EX-1, por 2,444 vezes o preço. O custo total do lança-chamas N5 foi recalculado pelo próprio UpgradeCost: 38.370, abaixo dos 45.000 do EX-1; a alteração de preço não muda a produção medida.

Os drones foram comparados entre si no mesmo volume compacto: aproximadamente 2,2/5,6 m³/s. O carro automático concluiu uma tarefa de 45 m³ por comando de área. Esse ensaio inclui planejamento e tempo ocioso após terminar; sua média não deve ser comparada diretamente ao disparo contínuo dos equipamentos manuais.

## Limites

São testes controlados e ciclos reais no mapa de demonstração, não uma campanha completa de várias horas nem uma sessão LAN com dois PCs. A compatibilidade de recursos foi verificada por serialização e regras autoritativas existentes. A primeira configuração artificial do carro automático era inacessível; foi substituída pela geometria de tarefa do teste de regressão existente, sem alterar sua navegação de produção. A Unity apresentou uma exceção de indexação do Editor em uma abertura; os ensaios concluíram, sem erro de compilação.

Dados completos nos JSON desta pasta. Capturas e logs brutos permanecem em TestResults e Logs do projeto isolado. Os scripts de acompanhamento estão apenas na cópia de balanceamento para evitar dependência da interface da base que está sendo editada em paralelo.
