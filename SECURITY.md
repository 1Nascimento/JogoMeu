# Segurança da sessão experimental

Host decide saldo, compras, níveis, equipamento, energia, gelo, recompensas e abertura das regiões. ID do remetente vem do socket. Compras duplicadas, equipamento não adquirido, índices inválidos, NaN, teleporte e distância dos terminais são rejeitados. Descobertas e bônus têm transição única. Clientes não enviam dinheiro, preço, dano ou ID de recompensa.

Na versão 0.3, a autoridade verifica se o trecho atingido ainda possui gelo antes de consumir energia ou distribuir pagamento. Remaining = 0 é persistente e não é regenerado pela simulação. Limites visíveis são geometria física de neve; as antigas travas de coordenadas do controlador foram removidas. O protocolo 3 transmite frações de degelo compactas e reconstrói a geometria estática localmente. Todos os peers devem usar a mesma versão.

TCP: versão de protocolo, limite de frame 128 KiB, buffer disponível 256 KiB, até 32 mensagens processadas por poll, 45 solicitações/segundo, máximo quatro operadores, timeout de inatividade de 10 segundos. Conexão usa IP numérico e timeout de dois segundos. Não se altera firewall nem configurações do sistema. Arquivos carregados passam por validação estrutural e de limites; backup é tentado em caso de corrupção.

## Limitações reais

Host malicioso controla o mundo e pode alterar a própria memória/salvamento. Não há autenticação, criptografia, proteção contra adversário na rede, anti-cheat ou identidade persistente dos convidados. Use inicialmente em rede confiável. Slot é temporário; reconexão não recupera perfil do convidado. Movimento é limitado por deslocamento e região; ainda não há simulação completa de colisão autoritativa. Calor é traçado contra a superfície contínua de gelo na autoridade, mas ainda não verifica oclusão por edifícios. Assim, não se promete segurança comercial ou ausência de exploits.

JSON e snapshots completos exigem hardening adicional contra alocação abusiva e rede adversa. Envio síncrono pode causar stutter sob conexão lenta. Migração recomendada: interface de transporte, UDP/Steam Networking, input autoritativo com colisões, deltas, identidade autenticada, perfis persistentes e servidor dedicado opcional. Nenhuma chave/credencial foi adicionada.
