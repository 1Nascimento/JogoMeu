# Rocha sob a última linha da grade

Regra e teste importados do commit 53dbecf16ceb12a8a0394ec117d050f7fbd6e32a, branch fix/neve-flutuando. Apenas a correção de contorno e o teste foram trazidos; mudanças de laboratório/demonstração daquele commit não fazem parte desta integração.

No laço raw de VolumeSurfaceNets.Compute, a linha abaixo de y=0 repete o valor da célula inferior em vez de ler ar. A amostragem contínua de VolumeWorld aplica a mesma regra, mantendo o campo da mira coerente com a malha.

Teste executado pelo Unity Test Runner em EditMode:

MeltSmoothnessTests.ThinSnowOnTheLowestRockStaysOnTheGround

Resultado: Passed, 1 teste, 0 falhas.
THIN_FLOAT site=88,24 floating=0 worstGap=0,00

Resultado completo: bedrock-test-results.xml. Execução na cópia isolada MeltAntartica-melt-shape, Unity 6000.7.0f1. Sem push.
