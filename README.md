# Melt Antarctica · desenvolvimento 0.6

Para abrir e editar em outro computador, consulte [o guia de instalação](Docs/OPEN_ON_ANOTHER_PC.md). O repositório contém o projeto Unity; a build Windows e o pacote completo de transferência ficam nos downloads de Releases.

As usinas abastecem os quebradores, os drones térmicos e as estações de recarga de veículos. A extração mecânica fornece gelo para energia. Drones e carros térmicos geram volume de degelo a relatar. As áreas de trabalho são marcadas no mapa com **M**, e as prioridades de energia ficam no painel **B**. Máquinas, baterias, tarefas e estoques persistem no save e são controlados pelo host. [Instruções, configuração e capturas](Docs/Automation/README.md).

Há um só carro térmico: aproxime-se e pressione **G** para dirigir. O **piloto automático** é uma melhoria dele, vendida no computador de equipamentos. Com ela, marque a área pelo mapa (**M**) e o carro trabalha sozinho, de cima para baixo, sobre rocha, neve ou gelo; se nada estiver à vista, ele muda de posição ou abre caminho. Você pode entrar e assumir o volante quando quiser, e ao sair o piloto volta ao trabalho. O painel **B** liga e desliga o piloto. Com a bateria baixa, ele volta à estação de recarga associada. Quem tinha o carro automático recebe o carro com o piloto instalado. O carro básico foi retirado, e partidas antigas recebem o reembolso ao carregar.

A expansão de água e a demonstração incluem reservatório, purificador, derretedor industrial alimentado por gelo, venda, quebradores, drones, estações e canhões. Na demonstração, F4 alterna entre energia infinita e a energia real das usinas. O [refinamento das máquinas e tubulações](Docs/AutomationRefinement/README.md) diferencia os modelos, liga os bocais por tubos 3D e mantém os robôs no solo.

**Venda de água manual:** aproxime-se do terminal, abra **B**, selecione-o e clique em **Vender lote disponível**. Somente o lote autorizado será vendido; novas entradas ficam armazenadas. Sem autorização de venda, a água permanece armazenada. A demonstração usa a mesma regra.

No reservatório, **Transferir estoque ao terminal conectado** prepara o envio do lote. O botão do terminal **Vender lote disponível** inclui essa água, permitindo uma venda maior que sua capacidade de 2.000 L; a transferência repõe o estoque conforme ele é vendido. [Tráfego da recarga, retomada de trabalho e envio de água](Docs/AutomationTraffic/README.md).

Revisão de desempenho: indicador opcional de FPS/ms nas configurações, atualização de terreno e navegação dividida entre quadros, estoques de água limpa/bruta e total purificado separados, e recarga corrigida para robôs carregados e docas ocupadas. [Funcionamento, medições e limites](Docs/Performance/README.md).

A área jogável usa neve e gelo volumétricos em chunks. O calor abre cavidades e túneis sem baixar uma coluna inteira; volumes de gelo sem conexão com a rocha/base se desprendem, caem e continuam derretíveis. Neve superficial não sustenta o núcleo e acompanha o material solto ou cai como fragmento próprio. Solo e limites fixos permanecem.

O acabamento distingue neve branca/fosca de gelo glacial azul opaco, incluindo cavidades e fragmentos. Ajustes no Inspector, arquivos e capturas reais: [acabamento das camadas](Docs/FrozenSurface/README.md).

As bordas derretidas agora usam reconstrução contínua com vértices compartilhados e suavização local, corrigindo pontas e recortes triangulares. [Capturas e detalhes da correção](Docs/RoundedMelt/README.md).

Neve tem resistência 1×, gelo compacto 4×. Ajuste em `Assets/_MeltAntarctica/Resources/Cryosphere.asset`, campos Snow Resistance / Ice Resistance. A autoridade aplica as resistências e densidade térmica do asset durante a partida. Espessura de neve e limites de fragmentos são definidos ao criar/carregar o mundo.

## Jogar e testar equipamentos

Execute `Builds/Windows/MeltAntarctica.exe`, ou abra `Assets/_MeltAntarctica/Scenes/Beta.unity` no Unity 6000.7.0f1. A cena gera o mundo em runtime.

**Dinheiro infinito** vem ativo no Editor. Selecione o objeto `Melt Antarctica — Beta` e altere a opção no componente BetaGame para ligar/desligar. O host controla o modo. Não muda preços, saldo real, requisitos dos balcões ou limite das melhorias. O HUD mostra ∞ e o saldo real. Dinheiro ganho continua contabilizado.

Nas builds o modo começa desligado. Esta build de desenvolvimento permite ativação explícita:

```powershell
.\Builds\Windows\MeltAntarctica.exe -infiniteMoney
```

Builds sem Development Build ignoram esse argumento. O modo não é gravado no save.

Saia da central, derreta neve/gelo e registre m³ efetivamente removidos. Volte ao computador de relatórios, perto da porta da base, para enviar o relatório e receber $25/m³, mais bônus pendentes. Desprender ou mover gelo não paga. O valor dos objetos recuperados é pago junto com o relatório. Créditos pendentes dos saves antigos são preservados, sem remuneração retroativa de volume.

WASD mover; mouse olhar; Shift correr; Espaço saltar; botão esquerdo aquecer; R recarregar; 1–5 equipamentos adquiridos; E balcão/máquina próxima; B gestão glacial; F coletar gelo manual; Tab coleção; Esc menu. Durante posicionamento: Q gira, roda do mouse curva a esteira, clique confirma e Esc cancela. A base tem dois computadores: equipamentos (ferramentas, exoesqueletos e máquinas) e relatórios.

## Cooperativo e saves

Host + três convidados, TCP 28787, IP numérico (127.0.0.1 no mesmo PC). Todos precisam de uma build com o protocolo 13. A autoridade decide calor, queda, extração, máquinas, energia, compras e relatórios. Não há relay, voz ou Steam. O mundo e o perfil do host persistem, e os convidados continuam temporários. O host encerra a sessão ao sair.

Saves 1–4 são convertidos para 5 com saldo, equipamentos e progresso preservados. Backup anterior é mantido. A continuação salva campo volumétrico, material restante, fragmentos, máquinas, vínculos e material em trânsito. Automação é um campo opcional do schema 5. O nome expedition-v1.json permanece para localizar o save existente. Uma nova expedição só substitui o save quando houver salvamento.

## Validação e limites

38 verificações de regras/transporte, 62 testes Edit Mode e 14 Play Mode aprovados no refinamento da expansão. A demonstração confirmou 12 conexões físicas e seis robôs no solo, inclusive após salvar/carregar; a operação anterior de extração também passou pela regressão. Build Windows sem erros. Veja [TEST_REPORT.md](TEST_REPORT.md).

Resolução lógica de 1 m com superfície interpolada. Colisões estáticas seguem a malha; fragmentos usam até oito caixas compostas e podem aproximar concavidades. Limites padrão: 48 fragmentos e 1.024 células por peça; trabalho excedente fica em fila sem descartar material. Automação permite 64 máquinas e 256 lotes; navegação local pode exigir preparar passagens. Não houve benchmark de FPS ou playtest humano prolongado. A composição visual dos novos painéis IMGUI ainda requer revisão interativa, pois sua captura em janela oculta retornou preta. Arte e interface continuam de desenvolvimento.

![Núcleo com neve e cavidade](Docs/Volumes/tunnel-after.png)
