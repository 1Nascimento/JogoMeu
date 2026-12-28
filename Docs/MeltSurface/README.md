# Contornos de derretimento e contato com as ferramentas

A correção reconstrói as alterações das células com um filtro radial compacto. O campo original do terreno permanece como referência: áreas sem alterações mantêm os mesmos valores. A massa continua na grade de 1 metro e usa o mesmo codec, resistência, orçamento de calor e regras de relatório.

- VolumeWorld.SampleDensity usa o mesmo campo que a geração da superfície. Os remanescentes pequenos preservam a superfície anterior quando necessário, para não esconder gelo ainda presente.
- A malha mantém a grade comum entre chunks. Somente superfícies alteradas recebem subdivisão de triângulos, com pontos intermediários projetados no campo contínuo. Nas bordas sem alteração, os pontos novos permanecem no segmento original.
- A suavização dos vértices é projetada novamente na superfície para reduzir a diferença entre o objeto visível e o objeto que a mira atinge.
- O calor é integrado em oito amostras por célula, com o total normalizado, em vez de carimbar apenas os centros de blocos. A célula do contato pode receber calor mesmo quando sua exposição ocorre por uma quina, em vez de uma das seis faces da grade.
- Preços, potências, consumo, modelos, materiais, HUD e base não são alterados.

Arquivos de produção: Assets/_MeltAntarctica/Scripts/Ice/MeltSurfaceField.cs, VolumeWorld.cs e VolumeSurfaceNets.cs. Testes de regressão: Assets/_MeltAntarctica/Tests/EditMode/MeltSurfaceFieldTests.cs.

Os scripts de acompanhamento e a cópia exata do mesher anterior ficam no projeto isolado MeltAntartica-melt-shape. Não foram instalados na base em edição paralela. Executar validação: MeltAntarctica.Editor.MeltShapeValidation.Run. Executar acompanhamento em Play Mode: MeltAntarctica.Editor.MeltShapeLiveLauncher.Run. A janela flutuante acompanha a execução renderizada, sem gravar vídeo.

A comparação antes/depois usa a mesma massa, materiais, câmera e luz; a única diferença é a reconstrução da superfície. O teste de Play Mode usa a ferramenta real, com bateria finita e a simulação normal. Resultados e limitações ficam em resultados.md.
