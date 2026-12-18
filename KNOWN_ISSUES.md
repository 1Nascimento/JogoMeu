# Limitações conhecidas — 0.6

- Expansão de água: tubos e bocais são geometria real e bloqueiam passagem; fluxo depende do mesmo traçado desobstruído. A simulação usa litros/vazão, sem pressão hidráulica ou líquido físico dentro das curvas. Adaptadores são gerados entre nós próximos; intercale módulos para distâncias acima de 7 m. A associação elétrica permanece no painel, sem circuito por cabos físicos. Clientes da expansão precisam do protocolo 7.
- Robôs usam somente navegação no solo. A seleção automática procura faces próximas acessíveis; alvos altos exigem abrir acesso ou marcar outra área. Estados de voo de saves antigos descem sob gravidade, sem descartar recursos. Isso não equivale a escalada de montanhas nem navegação global.

- Navegação automática local: grade 0,8 m, degrau 0,4 m, normal de apoio ≥0,78 e até 2.400 nós por busca. Desvios grandes, alvos altos, passagens estreitas ou outros robôs podem bloquear operação. Mensagens explicam a pausa; prepare acesso ou recolha/reposicione preservando recursos. Não há escalada nem teleporte de navegação.
- Limite de 64 máquinas e 256 lotes por expedição; colisões dos equipamentos são aproximações compostas. Sem benchmark do limite máximo. Saldo energético positivo foi testado em operação controlada; preços e ritmo de progressão não são balanceamento comercial final.
- Novos painéis IMGUI: comandos, compra, inventário, associação e prévia foram verificados; captura de tela da janela oculta retornou preta em D3D12 e D3D11. A composição visual dos painéis não foi validada interativamente. Capturas 3D do mundo são reais e foram inspecionadas.
- Áudio da automação tem sete clipes distintos, limites de fontes, pausa e gravação não silenciosa sem clipping. Não houve avaliação subjetiva de timbre/mixagem pelo assistente.

- Visual e interface ainda são de desenvolvimento. Grade lógica de 1 m reconstruída em passos de 0,5 m com suavização local: detalhes menores e o contorno entre materiais ainda podem revelar discretização.
- Colisões estáticas seguem malha de cavidade. Fragmentos usam até oito caixas compostas; concavidades dinâmicas são aproximadas.
- Limites padrão 48 fragmentos / 1.024 células por peça. Excedentes aguardam em fila até haver capacidade, sem descartar nem remunerar massa. Fragmentos grandes são particionados espacialmente; não há fratura por peso ou fusão ao repousar.
- Montanhas de fundo, paredes de limite e crista de acesso regional são cenário fixo. Apenas a área jogável é volumétrica/removível.
- Multiplayer TCP direto experimental, sem autenticação, criptografia, relay, Steam ou host migration. Clientes precisam da mesma versão/protocolo 6. Perfis convidados seguem temporários; propriedade por slot não equivale a identidade persistente.
- Movimento ainda não é física integralmente autoritativa. Calor, massa, fragmentos, compras e pagamentos são autoritativos, com oclusão estática na cena do host.
- Campo esparso completo enviado a 5 Hz, com compressão cacheada. Precisa benchmark em partidas extensas, rede lenta e hardware de referência.
- HUD IMGUI, localização ambiental parcial, sem remapeamento completo, voz, música, Steam Cloud ou autos das regiões futuras.
- Save único com backup; esquemas 1–4 migram para 5. Alterar espessura de neve exige nova expedição para novo perfil inicial; resistências térmicas podem ser ajustadas no asset do host durante Play Mode.
- Não houve playtest humano prolongado nem benchmark de FPS. As capturas são cenários automatizados, não validação de conforto/diversão/economia comercial.
