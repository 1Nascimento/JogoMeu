# Bordas derretidas arredondadas

O problema da imagem do jogador vinha da reconstrução por tetraedros independentes na grade de 1 metro, orientação por normais interpoladas e uma mudança brusca de densidade ao perder apoio. Os recortes também precisavam invalidar uma vizinhança maior para manter as junções atualizadas.

`VolumeMesher` agora delega a `VolumeSurfaceNets`. A superfície é reconstruída em passos de 0,5 m, usando interpolação cúbica monotônica e um vértice compartilhado por célula de reconstrução. Duas passagens locais arredondam a borda, com deslocamento limitado a 22 cm. Faces têm orientação consistente, normais compartilhadas e não dependem de escolher o sentido de cada triângulo por uma normal aproximada. Um halo permite que chunks vizinhos calculem os mesmos pontos e normais. A invalidação cobre as dependências de interpolação e suavização.

O collider estático recebe a mesma malha. Cavidades e fragmentos usam o novo gerador, com os mesmos dados de material e coordenadas de textura. O cálculo de densidade não aumenta uma amostra quando o apoio abaixo é removido, e o núcleo parcial continua representado até zerar sua massa. A grade lógica/save permanece de 1 metro: não houve conversão destrutiva de saves, alteração de saldo, resistência, potência ou preço. Neve/gelo, equipamentos, HUD, céu, clima e luz global mantêm a etapa anterior.

## Arquivos

- `Scripts/Ice/VolumeMesher.cs`: ponto de entrada do novo gerador.
- `Scripts/Ice/VolumeSurfaceNets.cs`: reconstrução, topologia, halo e suavização.
- `Scripts/Ice/VolumeWorld.cs`: amostragem coerente para calor/consulta de superfície, correção do salto de densidade e invalidação da vizinhança.
- `Scripts/Core/BetaGame.cs`: captura opcional `-captureRoundedMelt`, com calor real da API em cinco direções, sem salvar fixtures.
- `Tests/EditMode/SurfaceTests.cs`: malha fechada, orientação, consistência entre chunks, interpolação sem overshoot, densidade sem inflação e núcleo parcial visível.

Caminhos relativos a `Assets/_MeltAntarctica/`.

## Imagens e limites

Validação final: build Windows sem erros, 38 verificações de regras/rede, 28/28 Edit Mode e 10/10 Play Mode aprovados. Teste com quatro processos Windows passou, todos encerrados com código 0. Host e clientes 2/3 observaram quatro jogadores; o primeiro cliente encerrou seu teste temporizado depois de observar dois. O teste TCP separado verifica os três clientes. Evidências em `Docs/Validation/rounded-melt-*`.

As imagens de derretimento são do executável pela cena principal, com ferramenta da API de calor. `before.png` e `melt-0.png` até `melt-4.png` mantêm o mesmo enquadramento. `close.png` mostra a borda de perto. `terrain-close.png` repete o enquadramento e a remoção controlada de neve da [etapa anterior](../FrozenSurface/terrain-close.png), permitindo comparar a reconstrução. Cavidade e fragmento são fixtures controladas; não representam substituição das montanhas por blocos de teste.

A superfície continua sendo uma malha, mas com bordas arredondadas e pontos compartilhados. Detalhes muito pequenos ainda são limitados pelos dados de 1 metro; suavizar não cria informação física nova. Fragmentos preservam os colliders compostos aproximados existentes. Não se declara benchmark de FPS nem playtest humano prolongado.
