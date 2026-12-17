# Neve e gelo — acabamento aplicado em runtime

Esta página registra a etapa de materiais. A reconstrução geométrica foi refinada depois, conforme [correção das bordas derretidas](../RoundedMelt/README.md); as imagens desta página são da etapa anterior.

A cena `Assets/_MeltAntarctica/Scenes/Beta.unity` entra por `BetaGame → BetaWorld → FrozenLandscape → VolumetricLandscape`. O gerador carrega `Resources/FrozenSurface/FrozenLayers.mat`, cria uma instância por mundo para o aquecimento e a compartilha entre chunks e fragmentos. Cavidades e faces recém-expostas usam o mesmo caminho. Não há superfícies de neve e gelo sobrepostas.

## Materiais e identificação

Neve: branca, opaca, fosca, com grãos finos e poros, relevo de baixa intensidade e ondulação de vento discreta. Gelo: azul glacial opaco, fissuras descontínuas, riscos finos, ar aprisionado e bandas suaves de compressão. A resposta de luz usa BRDF dielétrica da URP, metalicidade fixa em zero, sem clear coat, transparência ou emissão permanente. A neve tem suavidade 0,08; o gelo parte de 0,68 com variação de rugosidade por textura, sem acabamento de espelho.

O canal verde da malha contém a proporção real de neve na massa restante, amostrada tridimensionalmente no ponto gerado. Não depende de altura, inclinação ou região. A interpolação usa todos os oito vizinhos, corrigindo faixas artificiais que surgiam com apenas os extremos da aresta. Um limiar baixo preserva a leitura de coberturas finas; somente a borda de material é suavizada. A geometria, normais geométricas, índices e colisões não foram alterados por essa identificação.

Os mapas usam projeção triplanar em coordenadas originais do volume, armazenadas na malha. Assim, não esticam em paredes/tetos e permanecem presos aos fragmentos que giram ou caem. A altura dos mapas produz normais de detalhe no shader; não são mapas de cor reutilizados como relevo.

## Ajustar no Inspector

Selecione `Assets/_MeltAntarctica/Resources/FrozenSurface/FrozenLayers.mat`. As alterações no asset entram ao iniciar uma nova sessão/Play Mode; o material em uso é uma instância do asset, encontrada no renderer de um chunk.

| Grupo | Ajustes |
| --- | --- |
| Neve branca fosca | Cor, mapa de grãos/poros, repetição por metro, relevo suave, suavidade |
| Gelo glacial opaco | Cor do núcleo, cor das fissuras/ar, mapa de detalhes, repetição, relevo, suavidade base, variação de rugosidade e visibilidade das fissuras |
| Borda neve/gelo | Fração mínima visual de neve e largura da transição; são ajustes de leitura, não alteram massa, resistência ou calor |

Valores térmicos continuam em `Resources/Cryosphere.asset`: neve 1×, gelo 4×. Não houve alterações em regras, economia, rede, ferramentas, HUD, montanhas, céu, clima, iluminação global, pós-processamento ou configurações gráficas. O cenário fixo de fundo mantém seu material anterior.

## Arquivos criados ou alterados

| Arquivo | Função |
| --- | --- |
| `Resources/FrozenSurface/FrozenLayers.mat` | Material efetivamente carregado pelo mundo |
| `Resources/FrozenSurface/SnowGrains.png` | 512², grãos/poros/relevo da neve |
| `Resources/FrozenSurface/IceFissures.png` | 512², fissuras/ar/rugosidade/altura do gelo |
| `Shaders/VolumetricIce.shader` | Duas respostas opacas de cor, textura, normal e reflexão |
| `Scripts/Ice/VolumeMesher.cs` | Identificação do material real e coordenadas estáveis |
| `Scripts/Ice/VolumetricLandscape.cs` | Conexão do asset aos chunks e fragmentos |
| `Editor/FrozenSurfaceAssets.cs` | Geração determinística dos mapas originais e criação inicial do material; não sobrescreve ajustes existentes |
| `Editor/BetaBuilder.cs` | Inclusão dos assets no fluxo de geração/build |
| `Scripts/Core/BetaGame.cs` | Captura diagnóstica opcional `-captureFrozenSurfaces`, sem alterar partida normal ou salvar fixtures |
| `Tests/EditMode/DomainTests.cs` | Material corresponde à massa; geometria igual; UV acompanha fragmento |
| `Tests/PlayMode/WorldTests.cs` | Assets realmente ligados aos renderers de chunks e corpo desprendido, um único material por renderer e resistências preservadas |

Os caminhos da tabela são relativos a `Assets/_MeltAntarctica/`. Metadados Unity acompanham os novos assets. Texturas são originais do projeto, sem download nem novas dependências.

## Validação executada

Build Windows sem erros; 38 verificações de regras/rede, 22/22 Edit Mode e 10/10 Play Mode aprovados. Executável renderizado pela cena principal, com inspeção das capturas abaixo. O diagnóstico derreteu 56,45592 m³ de neve e manteve o núcleo em 82,62121 m³ antes/depois na área medida, com resistências 1/4. O teste de material confirma o mesmo asset nos chunks e no fragmento físico.

- [Terreno antes de remover a neve](terrain-before.png) e [depois, no mesmo enquadramento](terrain-close.png).
- [Distância normal de jogo](terrain-distance.png): câmera a 1,7 m sobre a superfície inicial, aproximadamente 7 m do centro da área.
- [Camadas iluminadas](layers-sun.png) e [no lado em sombra](layers-shadow.png), sem trocar iluminação ou ambiente.
- [Interior da cavidade](cavity.png), [fragmento após cair](fragment.png) e [montanhas sem modificar geometria](mountains.png).

Os testes de camadas/cavidade/fragmento usam massas controladas para expor cortes comparáveis; suas formas retangulares não substituem as montanhas da partida. As capturas são renders reais do executável, mas excluem o HUD e não são um playtest humano. A inspeção inicial levou à correção de faixas de material e à redução de padrões de mosaico nas fissuras.

Limitações preservadas: grade lógica de 1 m pode deixar bordas angulosas ao remover material; não se remodelou o terreno nesta tarefa. Sombra e distância reduzem a leitura dos riscos finos, enquanto a separação branca/azul permanece. Sem benchmark de FPS ou avaliação em outros monitores. Avisos preexistentes do shader do cenário fixo (`FrozenLandscape`, `pow`) não foram corrigidos para preservar esse cenário.
