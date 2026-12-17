# Arquitetura 0.5

## Origem executada

Beta.unity inicia BetaGame. StartGame cria Expedition, carrega/migra save se solicitado e gera BetaWorld. FrozenLandscape detecta o VolumeWorld e delega a VolumetricLandscape. O caminho antigo de altura permanece apenas para compatibilidade e migração; não é usado pela expedição 0.5. A central/equipamentos continuam em MissionCentral, CentralFinish, EntranceDesign e CommandBench.

## Campo e materiais

VolumeWorld cobre 192 × 192 × 72 m em células de 1 m. A função de montanhas anterior permanece; altura, base e espessura de neve por coluna são pré-calculadas. Mais neve se acumula em áreas planas, menos em encostas. Cada célula contém dois volumes independentes (FrozenMass.ice/snow). Edições são esparsas sobre o campo inicial, sem alocar um Rigidbody por célula.

O campo inicial usa uma função implícita contínua derivada do relevo. Dano modifica somente as amostras locais. VolumeMesher delega a VolumeSurfaceNets: reconstrução cúbica monotônica em passos de 0,5 m, vértices compartilhados, duas passagens de suavização limitadas a 22 cm e normais acumuladas das faces. O halo inclui dependências dos chunks vizinhos, com propriedade única de cada face. A identificação dos materiais continua usando os volumes reais. Chunks de 8 m e seus vizinhos num raio de dependência de 4 m são marcados; até seis são reconstruídos por frame. MeshColliders estáticos recebem a mesma malha. A grade lógica/save permanece de 1 m. Um piso de rocha permanente e base rochosa do perímetro impedem buracos sob o cenário fixo. A crista de acesso regional continua um limite físico fixo desbloqueado pela missão.

FrozenLayers.mat e VolumetricIce.shader distinguem neve branca/fosca de gelo azul opaco por camada real, com mapas de grãos/poros e fissuras/ar/rugosidade. Coordenadas originais acompanham fragmentos. Não há alterações a céu, clima, pós-processamento ou luz externa global. Feedback de vapor difere por material.

## Calor e sustentação

ThermalRules em Cryosphere.asset centraliza resistências (neve 1, gelo 4), calor por m³ (6), espessura e limites. Heat/MeltCell são a única via volumétrica de remoção. Neve é consumida antes do gelo da célula; calor é integrado por tempo em subpassos de até 25 ms. Ferramentas preservam catálogo, potência, alcance, raio, eficiência e bateria. Lança-chamas permanece o mais forte. Não havia máquinas automáticas implementadas; consumidores futuros devem usar a mesma API.

Trace interpola a superfície; visibilidade das células é conservadora na grade, com obstrução por primeira camada. A cena fornece Physics para bloquear prédios/rocha/objetos sólidos. Nada remove uma coluna ou chunk inteiro por atingir sua base.

Ao zerar material, uma fila de conectividade verifica gelo por faces, inclusive entre chunks. Base ancorada no solo e rocha fixa da borda sustenta o componente. Neve não participa da ponte estrutural do gelo. Buscas grandes continuam entre lotes, com orçamento de nós. Componentes soltos são extraídos sem alterar contadores de derretimento. Neve sobre eles acompanha a peça; neve lateral órfã é reavaliada e cai agrupada. Componentes grandes são particionados espacialmente respeitando quantidade e complexidade. Quando não há vaga, trabalho fica pendente; nenhuma massa é descartada. A fila é reconstituída após carregar edições de um save.

Fragmentos mantêm células e volumes restantes em seu espaço original, com pose física separada. Host usa um Rigidbody por fragmento e até oito BoxColliders compostos; clientes usam corpos cinemáticos interpolados. Malha e collider mudam ao derreter. Corpos repousam por sleep automático. Não há fratura por peso nem recomposição ao tocar a montanha. Concavidades dos colliders dinâmicos são aproximadas.

## Economia de desenvolvimento e relatórios

BetaGame.dinheiroInfinito é true por padrão no Editor e pode ser alternado no Inspector. Em player só um Development Build com -infiniteMoney ativa o modo. Expedition.InfiniteMoney é transitório e controlado pela autoridade. Apenas teste de saldo e desconto de compras/melhorias são ignorados; preços e pré-requisitos continuam. Save não contém esse flag.

MeltCell soma somente redução real de massa. Worker.meltedVolume/reportedVolume geram crédito de $25/m³ no relatório; dinheiro não é instantâneo. Desprendimentos, movimentos e replicação não geram pagamento. Fragmentos preservam a origem da célula para progresso/descobertas, e finisher é registrado para a carga. Contadores antigos de área continuam apenas para créditos legados, reportados uma única vez.

## Rede, persistência e ferramentas

Protocolo 5 TCP mantém arquitetura autoritativa 1–4. Snapshot inclui campo esparso comprimido, regras, flag de teste, fragmentos e poses. Dados estáticos/fragments são comprimidos novamente só ao mudar revisão, uma vez por broadcast. VolumeCodec usa IDs e floats exatos com Deflate/base64; decoder limita quantidade, IDs, massa e dados extras. Aplicação valida antes de alterar o mundo, rejeita poses inválidas e propriedade duplicada entre estático/fragmentos. Frame máximo 8 MiB; buffer 16 MiB; recepção/processamento/frequência limitados. Snapshot completo esparso a 5 Hz ainda precisa profiling no fim de uma partida extensa.

Save schema 5 persiste edições, regras de geração, contadores, fragmentos, material e poses. Schemas 1–4 migram preservando saldo e crédito pendente; não há volume retroativo pago. Escrita atômica e backup permanecem. Perfis convidados continuam temporários. BetaBuilder gera Cryosphere.asset, inclui shader e executa 38 verificações. Testes NUnit cobrem calor, suporte, save, cenas e física. -captureVolumes executa cenários controlados de validação sem salvar a partida do usuário.
