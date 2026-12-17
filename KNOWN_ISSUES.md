# Limitações conhecidas — 0.5

- Visual e interface ainda são de desenvolvimento. Grade lógica de 1 m reconstruída em passos de 0,5 m com suavização local: detalhes menores e o contorno entre materiais ainda podem revelar discretização.
- Colisões estáticas seguem malha de cavidade. Fragmentos usam até oito caixas compostas; concavidades dinâmicas são aproximadas.
- Limites padrão 48 fragmentos / 1.024 células por peça. Excedentes aguardam em fila até haver capacidade, sem descartar nem remunerar massa. Fragmentos grandes são particionados espacialmente; não há fratura por peso ou fusão ao repousar.
- Montanhas de fundo, paredes de limite e crista de acesso regional são cenário fixo. Apenas a área jogável é volumétrica/removível.
- Multiplayer TCP direto experimental, sem autenticação, criptografia, relay, Steam ou host migration. Clientes precisam da mesma versão/protocolo 5. Perfis convidados seguem temporários.
- Movimento ainda não é física integralmente autoritativa. Calor, massa, fragmentos, compras e pagamentos são autoritativos, com oclusão estática na cena do host.
- Campo esparso completo enviado a 5 Hz, com compressão cacheada. Precisa benchmark em partidas extensas, rede lenta e hardware de referência.
- HUD IMGUI, localização ambiental parcial, sem remapeamento completo, voz, música, Steam Cloud ou autos das regiões futuras.
- Save único com backup; esquemas 1–4 migram para 5. Alterar espessura de neve exige nova expedição para novo perfil inicial; resistências térmicas podem ser ajustadas no asset do host durante Play Mode.
- Não houve playtest humano prolongado nem benchmark de FPS. As capturas são cenários automatizados, não validação de conforto/diversão/economia comercial.
