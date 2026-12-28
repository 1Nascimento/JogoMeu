# Recursos e licenças

Nenhum modelo, textura, áudio ou código extraído de jogos de referência foi usado. Nenhum asset externo foi comprado. As únicas gravações externas são as seis do Freesound, todas CC0 1.0, listadas em "Sons de derreter".

## Sons de derreter

Arquivos em `Assets/_MeltAntarctica/Resources/MeltSound`. `Ice_Fizz_Loop`, `Zone_Clear_Plim`, `Tool_4_Ignite` (a partida do lança-chamas), `Exo_1_Loop` e `Exo_2_Loop` (os dois exoesqueletos) são síntese própria, criados do zero para o projeto. Os demais usam trechos editados destas gravações do Freesound, todas CC0 1.0 (domínio público, uso comercial permitido, crédito opcional), com a licença conferida na página de cada uma em 2026-12-28. Foi usada a prévia em MP3 de cada gravação; os arquivos originais exigem conta no Freesound.

| Arquivos | Gravação | Autor | Página |
|---|---|---|---|
| `Ice_Drop_*` | Icicles Melting.wav | mjscox | https://freesound.org/s/210019/ |
| `Ice_Drop_*` | IciclesMeltingInRockHollowFeb2014.wav | kvgarlic | https://freesound.org/s/217410/ |
| `Ice_Tick_*` | Ice Cubes Melting in Water | naturenotesuk | https://freesound.org/s/559333/ |
| `Ice_Crack_*` | Breaking icicles 2 | AugustSandberg | https://freesound.org/s/677716/ |
| `Ice_Crack_*` | Breaking icicles 4 | AugustSandberg | https://freesound.org/s/677718/ |
| `Snow_Fall_*` | Snow - Collapse and fall | Vrymaa | https://freesound.org/s/775014/ |
| `Tool_0_Loop` | Hairdryer Low Setting.wav | mincedbeats | https://freesound.org/s/593961/ |
| `Tool_1_Loop` | Hairdryer | organicmanpl | https://freesound.org/s/405525/ |
| `Tool_2_Loop` | Fan heater 01 | leonelmail | https://freesound.org/s/579798/ |
| `Tool_3_Loop` | Handheld Electric Blower | Robo9418 | https://freesound.org/s/861707/ |
| `Tool_4_Loop` | Flamethrower_Weapon_Long_Bursts.wav | AslakHostaker | https://freesound.org/s/395039/ |
| `Tool_4_Loop` | Flamethrower (loop) | raphavpires | https://freesound.org/s/867029/ |

## Automação glacial 0.6

Refinamento da expansão de água: `WaterModels.cs` cria reservatório, purificador, tremonha, câmara térmica, terminal de venda, divisor, conexões flangeadas e canister de neve com geometria original. `AutomationPlumbing`/`PlumbingWorld` geram tubos e curvas próprias com os materiais/texturas já existentes do projeto. Nenhum asset, fonte, gravação ou pacote externo adicionado. As imagens em `Docs/AutomationRefinement/reference-*.png` são referências fornecidas pelo usuário; as demais são capturas reais do jogo durante a validação.

`AutomationModels.cs` gera seis modelos 3D originais: usinas, quebradores, esteira reta/curva e derretedor. Malhas, silhuetas, peças, UVs e animações são do projeto. `Editor/AutomationAssets.cs` gera os onze conjuntos PNG base/normal/mask, seis ícones de equipamento e máscara HotAir em `Resources/Automation`. Os materiais URP e a configuração Catalog são incluídos e usados na geração runtime. `AutomationSounds` sintetiza sete clipes espaciais originais, sem amostras/gravações externas. As capturas PNG e WAV em `Docs/Automation` vêm da execução diagnóstica do jogo. Nenhum asset, fonte, pacote, ferramenta paga ou licença externa nova foi adicionado. Texto 3D utiliza a fonte Liberation Sans já licenciada abaixo.

| Recurso | Origem | Condição |
|---|---|---|
| Geleiras, montanhas, base, veículos, ferramentas | Código procedural original no projeto | Sem licença de asset externo |
| Shaders de gelo e texto com profundidade | HLSL original, APIs URP | Código do projeto; dependência Unity |
| Vento, passos gelo/solo/metal e descoberta | Síntese procedural original | Sem gravações externas |
| Sopro das ferramentas, chiado do gelo e "plim" de zona limpa | Sons originais do projeto, criados do zero | Sem gravações externas |
| Gotas, estalinhos, estalo do pedaço e queda na neve | Seis gravações do Freesound, editadas | CC0 1.0; ver "Sons de derreter" |
| Fontes e primitivas padrão | Recursos embarcados Unity | Termos de uso da Unity |
| URP 17.7.0, Input System 6.7.0 e demais pacotes do template | Instalação Unity / manifest existente | Consultar LICENSE.md e Third Party Notices nos pacotes |
| Scripts e assets de tutorial do template | Template URP original preservado | Termos originais da Unity |

Licença comercial do produto final, autoria da equipe, créditos e termos da versão do editor devem ser revisados pelo titular antes da publicação. Os pacotes existentes foram preservados, sem alegação de licença universal para redistribuição isolada de seus fontes.

Texturas de pintura, borracha, piso metálico e gráficos de terminal são originais, geradas em `VisualStyle`. Carcaças curvas e malhas chanfradas são código original. Nenhum recurso externo adicionado nesta revisão visual.

A revisão industrial usa somente geometria e texturas originais: `IndustrialArt` gera pintura, metal, borracha e vidro com mapas de cor, normal e metalicidade/rugosidade a 256². `IndustrialEquipment` e `CentralFinish` montam as peças. Nenhum modelo, marca ou textura de jogo de referência foi copiado; sem downloads, assets pagos ou licença externa nova.

CommandArt: 13 imagens PNG e dez materiais originais do projeto, gerados pelo script Tools/Generate-CommandArt.ps1. Desenhos de superfície e esquema ambiental próprios, sem ruído aleatório, assets de terceiros ou referência copiada. Textos rasterizados usam fontes instaladas do Windows; arquivos de fontes não foram incluídos. Geometria de bancada criada em C#, sem Blender instalado ou dependências adicionais.

Liberation Sans: fonte incluída nos TMP Essential Resources do pacote uGUI já instalado. Origem local: Library/PackageCache/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage. Licença SIL Open Font License 1.1, com copyrights Google/Red Hat, preservada em Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt e distribuída em Builds/Windows/LiberationSans-OFL.txt. Nenhuma fonte de sistema proprietária foi copiada para a nova sinalização. Recursos/shaders TMP provêm do pacote Unity existente e são usados neste projeto Unity. Sons da porta, cliques, recarga, encaixe e novos passos internos são síntese original em StationSounds e ExpeditionAudio, sem gravações externas. Os sons externos de neve permanecem os anteriores.

Entrada: geometria e logotipo vetorial DEGELO originais em EntranceDesign.cs. Mapas Facade-base/normal/mask.png produzidos pelo script de arte do projeto; sem asset/font externo novo. Som deslizante e transientes de vedação/batente sintetizados originalmente em StationSounds.cs.

Criosfera 0.5: campo volumétrico, marching tetrahedra, configuração térmica e shader VolumetricIce são código original do projeto. O shader preserva a base procedural de neve anterior, sem texturas/modelos externos novos. Não foram instalados novos pacotes.

## Acabamento de neve/gelo

`Resources/FrozenSurface/SnowGrains.png`, `IceFissures.png`, `FrozenLayers.mat` e o gerador `Editor/FrozenSurfaceAssets.cs` são originais do projeto. Mapas determinísticos de poros, fissuras e dados físicos de superfície; sem imagem externa, download ou dependência nova. Uso comercial acompanha os demais assets originais do projeto.
