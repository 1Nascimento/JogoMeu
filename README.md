# Melt Antarctica · beta de desenvolvimento 0.3

O mapa tem 192 × 192 m de área de degelo, quase cinco vezes a área anterior, com limites formados por paredões de neve visíveis. As travas de coordenadas foram removidas do controlador. O degelo acontece em trechos animados: a espessura baixa até o chão, aparece solo exposto e a área fica permanentemente limpa, sem consumir energia nem gerar novos pagamentos. A mira mostra a porcentagem restante ou “ÁREA LIMPA”.

Saves antigos são convertidos preservando dinheiro, equipamentos e progresso percentual por região. Para explorar toda a versão ampliada inicialmente congelada, escolha uma nova expedição; Continuar mantém a conclusão anterior. Use a mesma build atualizada em todos os participantes do cooperativo.

Projeto Unity **6000.7.0f1**, Windows x64, URP 17.7.0 e Input System 6.7.0 já presentes no template. A versão do editor foi preservada. Pasta real: `MeltAntartica`.

## Executar

Abra `Builds/Windows/MeltAntarctica.exe`. A build Windows de desenvolvimento foi gerada e testada localmente. No editor, abra `Assets/_MeltAntarctica/Scenes/Beta.unity` e pressione Play. Se a cena ainda não existir, use **Melt Antarctica > Generate Beta World**. A cena é um ponto de entrada; o cenário é construído proceduralmente ao iniciar a partida.

Solo inicia uma expedição nova; Continuar carrega o arquivo do host. Uma expedição nova só substitui a anterior no próximo salvamento. Backup do arquivo anterior é mantido. O menu não pausa a simulação.

WASD: movimento; mouse: câmera; Shift: corrida; Espaço: salto; botão esquerdo: calor; R: recarga acelerada; 1–5: equipamentos adquiridos; E perto da base: terminais; Tab: coleção; Esc: menu. Derreta as geleiras azuis para receber dinheiro. Compre ferramentas e melhorias na base. Objetos recuperados geram carga vendável. Limpe 65% do volume da costa para abrir a Estação 02.

## Cooperativo experimental

Crie uma sala LAN e entre pelo IP numérico do host, TCP **28787**. Para duas instâncias no mesmo PC, use `127.0.0.1`. Limite total: quatro jogadores. O mundo pertence ao host; a sessão termina se ele sair. Não há relay, descoberta de salas ou integração Steam. Internet depende de conectividade direta; nenhuma configuração de firewall é alterada pelo projeto.

O progresso compartilhado e os dados do host são persistentes. Perfis persistentes dos convidados e reconexão com identidade estável ainda são pendências; convidados recebem um perfil temporário por conexão.

## Ferramentas

Menu **Melt Antarctica**: gerar cena/catálogo, validar, executar testes e gerar Windows beta. A geração preserva cenas e catálogos já existentes. Materiais, modelos e áudio do cenário são originais, gerados em runtime. A interface usa IMGUI como solução inicial e precisa de polimento antes de uma beta comercial.

Build em editor fechado:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe' -batchmode -nographics -projectPath 'C:\Users\vitor\Documents\GamesProjects\MeltAntartica' -executeMethod MeltAntarctica.Editor.BetaBuilder.Build -logFile 'Logs\build.log' -quit
```

Não execute dois editores no mesmo projeto. Uma cópia ignorada pelo Git, `.validation-project`, pode ser usada para validar enquanto o editor original permanece aberto.

Salvamento e configurações ficam em `Application.persistentDataPath` (`Operation Thaw/Melt Antarctica`). Veja [TEST_REPORT.md](TEST_REPORT.md), [KNOWN_ISSUES.md](KNOWN_ISSUES.md) e [PROGRESS.md](PROGRESS.md) para o estado efetivamente validado. Este projeto ainda não equivale à beta comercial completa especificada no briefing.
