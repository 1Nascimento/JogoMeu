# Segurança da sessão experimental

Host decide saldo, compras, níveis, equipamento, energia, gelo, recompensas e abertura das regiões. ID do remetente vem do socket. Compras duplicadas, equipamento não adquirido, índices inválidos, NaN, teleporte e distância dos terminais são rejeitados. Descobertas e bônus têm transição única. Clientes não enviam dinheiro, preço, dano ou ID de recompensa.

Na versão 0.4, a autoridade conta cada amostra fina concluída uma única vez e paga apenas relatórios no balcão correto, dentro da central. Contadores financeiros e área são validados. O cliente não fornece m² nem saldo. Zero não regenera nem é confundido com gelo parcial na quantização. Snapshots são validados antes de alterar o estado.

TCP protocolo 4: frame máximo 2 MiB, buffer disponível 4 MiB, até 32 mensagens por poll, 45 solicitações/segundo, quatro operadores, timeout de inatividade de 10 s. Campo fino tem descompressão limitada ao tamanho exato de 524.288 bytes. IP numérico e conexão de dois segundos; sem alterações de firewall. Arquivos passam por validação e backup é tentado em caso de corrupção. Todos devem usar a mesma versão.

## Limitações reais

Host malicioso controla o mundo e pode alterar a própria memória/salvamento. Não há autenticação, criptografia, proteção contra adversário na rede, anti-cheat ou identidade persistente dos convidados. Use inicialmente em rede confiável. Slot é temporário; reconexão não recupera perfil do convidado. Movimento é limitado por deslocamento e região; ainda não há simulação completa de colisão autoritativa. Calor é traçado contra a superfície contínua de gelo na autoridade, mas ainda não verifica oclusão por edifícios. Assim, não se promete segurança comercial ou ausência de exploits.

JSON e snapshots completos exigem hardening adicional contra alocação abusiva e rede adversa. Envio síncrono pode causar stutter sob conexão lenta. Migração recomendada: interface de transporte, UDP/Steam Networking, input autoritativo com colisões, deltas, identidade autenticada, perfis persistentes e servidor dedicado opcional. Nenhuma chave/credencial foi adicionada.
