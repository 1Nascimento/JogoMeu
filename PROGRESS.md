# Progresso — versão 0.5

Implementado e conectado à cena principal: neve/gelo volumétricos em chunks, resistências 1×/4×, calor localizado com oclusão, cavidades, malha e colisão local, sustentação lateral entre chunks, queda de fragmentos e continuação do derretimento sem duplicar massa/crédito. Rocha permanente, limites de complexidade e fila conservam material.

Modo Dinheiro infinito do host vem ativo no Editor, pode ser desligado no Inspector e não entra no save. Builds começam desligadas; Development Build permite -infiniteMoney. Compras preservam preços e requisitos. Relatórios/progresso usam m³ removidos; créditos e saldos antigos migram sem pagamento retroativo.

Validação: 38 verificações de regras/rede, 21 Edit Mode, 9 Play Mode, build sem erros e quatro processos Windows sincronizados. Captura mostrou teto preservado, queda sem crédito e redução do fragmento no chão. Evidências em TEST_REPORT.md e Docs/Validation.

Pendências: playtest humano prolongado, benchmark de hardware, transporte adverso, perfis convidados, Steam/relay e voz. Resolução de 1 m e colisões dinâmicas compostas são limites atuais; limite de fragmentos pode adiar trabalhos grandes. Não equivale a aceite comercial integral.
