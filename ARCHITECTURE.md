# Arquitetura 0.4

`Expedition` concentra regras e autoridade sem GameObjects. `BetaGame` adapta entrada, FPS, câmera, menus, áudio e apresentação. `BetaWorld` gera o cenário; `MissionCentral` cria a única instalação de serviços. `CentralLayout` define interior, sete balcões e distância de interação. Compras, melhorias, vendas, relatórios e recarga exigem o balcão correto na autoridade. Equipar ferramenta adquirida continua possível fora da central.

## Superfície

`IceLandscape` define 192 × 192 m, com 512² amostras de fração de espessura, espaçadas em 0,375 m. Calor atinge somente amostras dentro do raio circular do equipamento, com queda radial suave; alcance limita o traçado. As 4.096 células antigas de 3 m são resumos de progresso/descobertas, sem controlar quadrados de escavação.

Interpolação bicúbica limitada mantém valores entre vizinhos. `FrozenLandscape` usa 256 malhas contínuas, sem faces quadradas independentes. Malhas próximas usam espaçamento de 0,1875 m; distantes, 0,375 m, com histerese. Frações visuais convergem exponencialmente e chegam exatamente a zero. Somente setores sujos são reconstruídos; colisões são atualizadas a cada 0,12 s, ou ao trocar detalhe. Normais derivam da altura. O shader mostra neve, gelo, solo e brilho térmico.

O perímetro tem paredões visíveis com MeshCollider, sem travas de coordenadas no controlador. Crista regional de neve abaixa ao desbloquear. Montanhas de fundo e limites são permanentes. Heightfield não permite túneis nem saliências.

## Economia

Cada amostra que chega pela primeira vez a zero acrescenta 0,140625 m² ao operador que finalizou. Trata-se de área horizontal projetada concluída, não volume removido ou área inclinada. Área parcial não paga. `cleanedArea` e `reportedArea` são doubles. O relatório paga floor(cleanedArea × 25) − floor(reportedArea × 25), mais `pendingBonus`; atualiza o total reportado e zera os bônus. Não há pagamento repetido. Missões acrescentam bônus pendentes; recuperação de objetos gera carga vendável separada.

## Equipamento e áudio

`EquipmentRig` gera cinco modelos, anima equipar/usar/recarregar, rotores, mãos de apoio e vibração. Partículas de ar quente, chama e fumaça e luz acompanham o uso. Avatares remotos usam os mesmos rigs. `ExpeditionAudio` sintetiza cinco loops distintos e três variantes por superfície de passos: gelo, solo e metal. Recursos são descartados ao trocar/destruir ferramentas.

## Rede

`LanSession`: TCP .NET, protocolo 4, JSON UTF-8 prefixado. Host valida entrada e finanças; cliente não envia dinheiro ou m². Snapshots a 5 Hz incluem resumos e superfície fina codificada. Compressão é feita uma vez por broadcast e compartilhada entre peers. `SurfaceCodec`: ushort arredondado para cima, Deflate e base64; zero permanece zero e positivo não vira zero na quantização. Descompressão exige exatamente 524.288 bytes. Snapshot é validado antes de alterar estado. Frame máximo 2 MiB, buffer disponível 4 MiB; até quatro jogadores. Envio síncrono e snapshots completos precisam profiling. Sem autenticação, Steam, voz ou relay.

## Persistência e automação

JSON schema 4 com superfície comprimida, contadores financeiros, backup e substituição atômica. Migrações 1–3 preservam economia e progresso; schema 3 expande cada célula antiga para 8 × 8 amostras. Trabalho histórico não gera crédito retroativo. Nome expedition-v1.json permanece para localizar saves. Continuação preserva perfil do host; convidados ainda são temporários.

`BetaBuilder` preserva cena/catálogo existentes, valida regras e constrói Windows. Build com erros de shader é rejeitada. `BetaAutomation` aceita apenas pedido fixo de build em Temp/melt-build.request, sem comandos arbitrários. Testes no clone ignorado evitam disputar o projeto com o editor aberto.

## Acabamento visual

`VisualStyle` fornece malha chanfrada compartilhada, carcaças por revolução com 40 segmentos e texturas de 128² com mipmaps para pintura industrial, metal, borracha e telas. Texturas são arte procedural original, sem downloads ou assets externos. Carcaças exclusivas descartam suas malhas ao serem destruídas. As colisões funcionais são preservadas. Neve usa ruído em múltiplas escalas, ondulação por vento e perturbação de normal; basalto exposto tem paleta terrosa escura e grãos minerais. Não há sprites planos substituindo as ferramentas 3D.

## Revisão industrial de equipamentos e central

`IndustrialArt` mantém materiais e malhas de componentes compartilhados. As caixas têm chanfro calculado em metros, evitando os cantos deformados por escala não uniforme. As mangueiras têm malha tubular. Cada material usa mapas originais de 256² para cor, normal e metalicidade/suavidade. `IndustrialVariant.mat` referencia as variantes URP com normal e máscara para impedir remoção no build.

`IndustrialEquipment` define os cinco modelos sem alterar escala do rig, posição da câmera ou socket de emissão. `EquipmentRig` mantém toda a animação e o áudio; componentes estáticos são combinados por material, excluindo Fan e Valve. `CentralFinish` aplica skins visuais às peças originais e acrescenta painéis e adereços sem colliders, preservando colisões e pontos de interação. Portas seguem seus transforms existentes. Telas decorativas têm identificação ambiental. Neve, relevo, shaders externos, atmosfera e configurações globais não são alterados.

## Bancada completa e assets persistidos

A origem executada é Beta.unity → BetaGame.StartGame/SetupWorld → BetaWorld.Generate → MissionCentral.Generate → CentralFinish.Apply. CommandBench.Build substitui visualmente os balcões originais e cria perfis extrudados, gabinete independente, monitor com suporte, teclado, controles e cabos. Os renderers antigos são desativados; a lógica e os colliders existentes permanecem. Os acessórios variam por setor. O teste de aproximação verifica circulação no ponto de interação.

CommandArt contém 13 PNGs reais: quatro conjuntos de base/normal/máscara e uma interface de 1024×512, além de dez materiais URP. CommandAssets.Build importa normais em modo NormalMap e máscaras lineares, configura materiais e os salva. IndustrialArt.Mat carrega esses materiais via Resources; assim as ferramentas também usam os arquivos, sem depender dos materiais de ruído antigos. A tela tem mesh com UV 0..1 e material Unlit sem emissão aditiva. É um esquema ambiental explicitamente rotulado; não apresenta telemetria fictícia. A interface funcional original [E] mantém os dados reais.

Tools/Generate-CommandArt.ps1 gera arte estruturada com System.Drawing do Windows: metal escovado direcional, canais de borracha, chapas de piso, pintura com variação suave e diagrama ambiental. Sem downloads ou dependências novas. Partes estáticas da bancada são agrupadas por material. O flag diagnóstico -benchPrototype permite inspecionar somente a bancada Reports; execução normal gera os sete conjuntos. BetaGame recebeu apenas uma captura diagnóstica adicional, sem alterações ao HUD ou ao controle.

## Setores digitais e áudio da estação

A geração segue Beta.unity → BetaGame → BetaWorld → MissionCentral → CentralFinish/CommandBench. A geometria dos computadores é preservada. SectorDisplay substitui a face antiga e atualiza a cada 0,2 s dados do operador local no snapshot autoritativo: equipamento, melhorias, carga, área/relatórios, coleção, energia e progresso. Os gráficos usam esses valores; a quantidade de tipos recuperáveis deriva do mundo, sem totais decorativos. Pictogramas e legendas distinguem as funções. As paredes recebem sete telões, com moldura independente e TextMeshPro em Liberation Sans SDF. Títulos têm ajuste de tamanho e suporte Latin-1; o HUD IMGUI permanece intacto. A fixação fica à frente da estrutura interna, sem desativar teste de profundidade.

O pacote uGUI já instalado contém TMP e seus Essential Resources, agora importados. CommandAssets gera StationSans SDF e StationAudio. Não foram instalados pacotes novos. A fonte é Liberation Sans, SIL OFL 1.1, com licença no projeto e copiada junto à build.

StationAudioSettings (Resources/CommandArt/StationAudio.asset) centraliza passos, porta, clique e confirmação. footstepsVolume=0,30; interiorFootstepsMultiplier=0,40. Para ajustar somente o interior, altere o multiplicador. Não havia AudioMixer no projeto. A fonte de passos é separada do feedback. StationSounds.TrySurface faz raycast; FootstepMaterial identifica a colisão real do piso. Fora dela, a espessura no ponto atingido distingue gelo e solo. Passos requerem deslocamento, contato e entrada de movimento; cadência de corrida/caminhada preservada. Síntese, ganho e variação de pitch externos da neve são preservados.

MissionCentral controla um único loop espacial da porta por movimento; inversão muda o pitch sem reiniciar o som. Fim de curso interrompe o loop. Cliques são locais; compras/melhorias/vendas/reabastecimento têm confirmação por mudança observada no snapshot, não por eco de mensagens. Relatórios mantêm seu som existente, agora com ganho de confirmação. Equipar usa um encaixe curto. Nenhum evento extra foi adicionado ao protocolo.

StationAudioProbe é diagnóstico opcional (-captureStationAudio): captura PCM do listener isolado no motor Unity, sem microfone ou alteração de volume do sistema. A execução normal não ativa o componente. Também foram refinados armários, alças/fechos da caixa de transporte e apoios das ferramentas expostas, sem mudar circulação ou colliders.

## Entrada estrutural e identidade própria

EntranceDesign.Apply é chamado ao final de CentralFinish. Desativa somente renderers antigos da entrada (cobertura cápsula, letreiro legado, vidros/molduras e folhas da porta), mantém seus colliders e recria a apresentação com extrusões de oito lados, marquise com plano de cobertura e diagonais, jambas e folhas recortadas que seguem os transforms existentes. O logotipo DEGELO é um desenho vetorial próprio feito de trajetos geométricos, sem depender de fonte rasterizada. Labels secundários usam o SDF existente. Frente e verso das janelas têm molduras recortadas, divisões, ventilação e proteção inferior. Fachada usa FacadePanel.mat e mapas Facade-base/normal/mask.png, gerados por Save-Surface facade no script de arte; sem ruído aleatório.

Door drive deixa de ser um zumbido grave: usa ruído filtrado de deslizamento/rolamentos e servo discreto. Há liberação de vedação ao iniciar e batente amortecido ao parar, em uma fonte espacial separada. Na inversão só o loop adapta o pitch, sem disparar outro início. A porta continua com a mesma lógica/colisão. Ganho atual dos passos: base 0,30; interior 0,40 (produto 0,12, contra 0,33 antes). Volume de porta 0,24. Redução externa altera só ganho; forma de onda da neve permanece preservada.
