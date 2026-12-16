# Relatório de testes

Executado em 16/12/2026 com Unity 6000.7.0f1, Windows x64. Logs brutos ficam em `TestResults/`, ignorada pelo Git; XML e resumos também foram preservados em `Docs/Validation/`.

| Verificação executada | Resultado |
|---|---|
| Compilação C# do editor e player | Sem erros de compilação |
| `BetaTests.Run` | 30 verificações aprovadas |
| Unity Test Framework Edit Mode | 5/5 aprovados, `TestResults/editmode.xml` |
| Unity Test Framework Play Mode | 2/2 aprovados após correção, `TestResults/playmode.xml` |
| Windows x64 Development Build | Gerada com 0 erros; `TestResults/build.txt` |
| Host + 1 cliente em executáveis distintos | Aprovado, ambos observaram 2 jogadores e 84 chunks |
| Host + 2 clientes em executáveis distintos | Aprovado, todos observaram 3 jogadores e 84 chunks |
| Host + 3 clientes em executáveis distintos | Aprovado, todos observaram 4 jogadores e 84 chunks |

A suíte de domínio cobre compra com saldo insuficiente, preço do servidor, compra duplicada, equipamento não adquirido, categorias inválidas, upgrades, NaN, teleporte, compra fora da base, região bloqueada, calor gradual, resistência, descoberta única, venda única, metas únicas, progresso volumétrico, round-trip, backup de arquivo corrompido, save inválido, quatro slots, quinto jogador rejeitado, snapshots TCP, derretimento replicado a outro cliente, compra inválida via rede, desconexão e rejeição de frame excessivo.

Edit Mode acrescenta descoberta concorrente por quatro operadores, teto de melhorias, bateria vazia e recarga, catálogo crescente e direção infinita. Play Mode instancia o cenário e confirma redução geométrica de 50% ao restar 12,5% do volume, collider presente, revelação e desativação do chunk; também valida entrada solo com CharacterController e 84 chunks.

## Falhas encontradas e corrigidas

1. Segunda Unity não podia abrir o projeto em uso. Usados automação no editor existente e checkout de validação local ignorado, sem apagar locks nem encerrar editor do usuário.
2. Primeiro Play Mode falhou: MaterialPropertyBlock era criado no inicializador de componente. Movido para Awake; os dois testes passaram na repetição. XML inicial preservado em `TestResults/playmode-initial-failure.xml`.
3. Primeiro executável após divisão em asmdef carregou referências à assembly anterior. Corrigidos identificadores da cena/catálogo e adicionados atributos MovedFrom. Build reconstruída; execuções com 2, 3 e 4 processos passaram sem os erros de script ausente.
4. Teste de transporte disputou porta 28787 com um teste de executáveis em andamento. A suíte em processo passou a usar uma porta efêmera; a porta de jogo permanece 28787.
5. Captura de framebuffer de janela oculta retornou preto. Não foi considerada evidência visual aprovada. Adicionado pedido explícito de renderização da câmera para inspeção do cenário.

A captura direta foi executada e inspecionada em `Builds/TestResults/coast.png`: cenário, montanhas, céu/aurora, geleiras transparentes e equipamento renderizados. O render offscreen não inclui IMGUI/HUD. A inspeção encontrou placas invertidas, corrigidas antes da build final. Menu/HUD ainda precisam de validação visual na janela interativa.

## Limites da evidência

Os testes de executáveis validam conexão, slots, snapshots e encerramento. Não substituem partida humana de quatro pessoas, teste de movimentação simultânea, derretimento/compras sob latência ou reconexão com inventário persistente. Não foram medidos FPS em 1080p, latência WAN, voz, Steam ou experiência de diversão. Ainda necessários: revisão visual integral do menu/HUD, playtests humanos, rede adversa, desconexão durante transações, soak e profiler.
