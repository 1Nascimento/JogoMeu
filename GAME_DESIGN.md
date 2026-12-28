# Melt Antarctica — design 0.5

FPS cooperativo casual para 1–4 operadores. Sair da central → remover neve → expor gelo → abrir caminhos/cavidades → registrar volume derretido → relatar ao chefe → receber e melhorar ferramentas. Objetos recuperados são pagos junto com o relatório. Sem combate, fome ou sede.

As montanhas jogáveis têm núcleo compacto e cobertura de neve variável. Neve usa resistência 1, gelo 4. Rocha é permanente. O calor tem alcance, raio, direção e oclusão; não derruba toda uma coluna. Túneis e saliências são possíveis. Conexão de gelo com base/rocha, inclusive lateral e entre chunks, mantém estruturas. Neve não suporta gelo; massas totalmente soltas caem e continuam derretíveis. Não há fratura por peso.

Cinco ferramentas e seis melhorias por equipamento mantêm preços e progressão anteriores. Lança-chamas é o mais potente. Modo Dinheiro infinito é ferramenta de desenvolvimento do host, padrão no Editor e desligado nas builds sem ativação explícita. Não altera saldo real, preços, metas ou requisitos dos balcões.

Relatório paga $25 por m³ efetivamente derretido, além de bônus. Desprender ou mover material não paga. Cada volume é contado uma vez, mesmo após divisão ou queda. Progresso mede volume removido do total inicial, incluindo material remanescente em fragmentos. Limpar 65% da costa libera a segunda região. Saldo e créditos de área antigos são preservados ao migrar saves, sem crédito volumétrico retroativo.

Central: dois computadores, relatórios perto da porta e equipamentos (ferramentas, exoesqueletos e máquinas) no fundo, com exoesqueletos e ferramentas em exposição. Interações físicas, telões, computadores e identidade DEGELO preservados. HUD passa a m³. Neve, céu e atmosfera mantêm a direção visual aprovada; superfícies internas de gelo têm material próprio opaco.

Implementação usa grade de 1 m e superfície interpolada; fragmentos têm física composta aproximada e limites editáveis. Cenários adicionais, autoequipamentos, Steam, voz, convidados persistentes, arte final e validação prolongada de ritmo/performance permanecem futuras.
