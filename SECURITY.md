# Segurança da sessão experimental

Host decide saldo, compras, níveis, equipamento, energia, gelo, recompensas e abertura das regiões. ID do remetente vem do socket. Compras duplicadas, equipamento não adquirido, índices inválidos, NaN, teleporte e distância dos terminais são rejeitados. Descobertas e bônus têm transição única. Clientes não enviam dinheiro, preço, dano ou ID de recompensa.

Na versão 0.5, a autoridade conta somente o volume efetivamente derretido e paga relatórios no balcão correto, dentro da central. Desprender e mover material não gera crédito. Contadores financeiros e volume são validados; o cliente não fornece volume nem saldo. Snapshots são validados antes de alterar o estado.

TCP protocolo 6: frame máximo 8 MiB, buffer disponível 16 MiB, até 32 mensagens por poll, 45 solicitações/segundo e quatro operadores. Campo esparso tem limites de tamanho e entradas na descompressão. IP numérico e conexão de dois segundos; sem alterações de firewall. Arquivos passam por validação e backup é tentado em caso de corrupção. Todos devem usar a mesma versão.

Automação: o cliente envia intenção, nunca quantidade de combustível, energia produzida ou recompensa. Host valida compra no terminal, custo real, propriedade (host pode gerir todas), alcance, apoio e sobreposição de colocação, encaixe e direção de esteiras, associação e área. Coleta manual tem limite de frequência e capacidade. Energia e gelo são calculados pelo host. Snapshots validam regras, limites de 64 máquinas/256 lotes, IDs, referências, coordenadas e recursos finitos antes de mutação. Marca de carga inicial é persistida; recolhimento/carregamento não concedem energia. O teste TCP host + três peers verifica replicação e rejeita compra sem fundos e recolhimento de equipamento alheio. Isso não elimina os limites de segurança abaixo.

## Limitações reais

Host malicioso controla o mundo e pode alterar a própria memória/salvamento. Não há autenticação, criptografia, proteção contra adversário na rede, anti-cheat ou identidade persistente dos convidados. Use inicialmente em rede confiável. Slot é temporário; reconexão não recupera perfil do convidado. Movimento é limitado por deslocamento e região; ainda não há simulação completa de colisão autoritativa. Calor é traçado contra o volume na autoridade e verifica os obstáculos físicos da cena do host. Assim, não se promete segurança comercial ou ausência de exploits.

JSON e snapshots completos exigem hardening adicional contra alocação abusiva e rede adversa. Envio síncrono pode causar stutter sob conexão lenta. Migração recomendada: interface de transporte, UDP/Steam Networking, input autoritativo com colisões, deltas, identidade autenticada, perfis persistentes e servidor dedicado opcional. Nenhuma chave/credencial foi adicionada.


## Protocolo e save 5

O host decide material removido, conectividade, desprendimento, pose física, crédito em m³ e dinheiro infinito. Clientes continuam enviando intenção, nunca calor/preços/saldo/volumes. Campo esparso usa IDs e floats limitados com Deflate; decoder rejeita IDs duplicados, massas inválidas, dados extras, poses inválidas e matéria simultânea em estático/fragmentos. Mensagens têm limite de 8 MiB e buffer de 16 MiB. Contadores, frequência e número de jogadores permanecem limitados. O primeiro input recebe até 30 s de tolerância de carregamento; após ele, 10 s. Snapshot é validado antes de mutação. O modo infinito não é serializado no save e não pode ser ativado por comando do cliente. Host malicioso continua controlando o mundo; isso não substitui autenticação/criptografia.
