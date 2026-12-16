# Melt Antarctica — design 0.3

## Identidade

Simulador cooperativo casual em primeira pessoa para 1–4 pessoas. Em 2087 a Operação Degelo enfrenta gelo anômalo com orçamento insuficiente. Humor industrial e mistério de ficção científica, sem pretensão de representar a ciência climática. Inspirações de ritmo são jogos cooperativos de trabalho e limpeza; nenhum material deles foi usado.

## Ciclo

Aquecer → reduzir gelo → revelar descoberta → receber pagamento → vender recuperação → comprar ferramenta → abrir estação seguinte. Sem fome, sede, combate ou punição por fracasso. A energia regenera e R acelera a recarga. Base permanece acessível durante a expedição.

Cinco ferramentas iniciais: secador doméstico (grátis, 1×), profissional ($150, 3×), soprador ($500, 8×), pistola ($1500, 20×), lança-chamas fictício Aurora ($5000, 50×). Todas possuem modelos procedurais com silhueta, cor, indicadores e reservatórios distintos. Melhorias: potência, alcance, raio, eficiência, capacidade e recarga, até cinco níveis por categoria/ferramenta. Custo inicial 65 × índice de equipamento, crescimento de 1,8 por nível.

## Mundo da implementação inicial

Costa Aurora e estação ocupam uma área de degelo de 192 × 192 m, com mantos contínuos, vales, encostas e montanhas. Paredões de neve visíveis delimitam o mapa; não há travas artificiais nos eixos de movimento. O jogador abre cortes locais no gelo, observa a espessura ser removida e deixa terreno mineral exposto. Cada trecho concluído fica vazio de gelo e não recebe mais calor nem paga novamente. A mira mostra progresso local e conclusão. O terreno tem 4.096 trechos organizados em 64 setores de malha, com relevo contínuo inicial e faces laterais nas escavações. Resistência inicial 1 na costa e 4 na estação. A crista de neve da segunda região abaixa ao desbloquear em 65% de conclusão da costa, com bônus de $300. Concluir costa paga $1000; estação, $2500. Metas são compartilhadas; renda por trabalho é individual.

Cada amostra completamente descongelada paga até $90, em parcelas durante o trabalho. Existem oito descobertas fixas e esparsas, sem uma recompensa escondida em cada trecho. Estruturas soterradas maiores são pontos de exploração. Recuperação concede de $35 a $210 em carga. Arquivo de coleção registra tipos por bits. O catálogo de objetos necessita expansão com descrições, arte e história específicas.

## Direção audiovisual

Azul glacial, neve branca, basalto escuro, indústria laranja e acentos turquesa. Gelo facetado, atmosfera fria e sol baixo. Aurora estilizada; vento, motor, passos e confirmação sintetizados. Interface com foco em saldo, energia, região e colegas. Português brasileiro e inglês por seleção local. Textos ambientais ainda precisam de tradução integral.

## Conteúdo futuro

Vale congelado: canais de gelo com resistência 15 e sondas. Montanhas glaciais: resistência 30, cavernas e antenas. Cemitério de expedições: veículos e histórias. Cavernas subterrâneas: cristais e iluminação biológica. Polo Sul: máquinas cooperativas. Núcleo glacial: fonte do fenômeno e conclusão narrativa. Canhão, plasma, perfuradora, veículo e laser solar são catálogo futuro, ainda sem implementação.

## Validação de diversão

É necessário playtest humano para validar tempo até primeira compra, satisfação do calor, leitura das formações, risco de repetição e conforto da câmera. Meta de primeira compra: poucos minutos. Meta 60 FPS/1080p precisa medição em hardware de referência. Polimento de partículas, gotas, trilha, terreno e física cômica permanece pendente.
