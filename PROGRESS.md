# Progresso — 16/12/2026

## Implementado nos fontes

- Preservação do template Unity, Git local, ignore de caches e backup inicial.
- Catálogo ScriptableObject com cinco ferramentas e seis categorias de melhoria.
- Simulação autoritativa de calor, energia, dinheiro, vendas, coleção e bônus únicos.
- Mapa ampliado de 36.864 m²: 4.096 partes, 64 setores, montanhas, vales, animação local de degelo e solo final sem gelo nem repetição de recompensas.
- Limites físicos formados por neve visível; controlador sem travas de coordenadas.
- Costa procedural, base, terminais, veículos, montanhas e estação desbloqueável.
- Controlador FPS com Input System, HUD e menus iniciais PT/EN.
- TCP direto para host + três convidados, snapshots e validações básicas.
- Salvamento JSON versão 3, migração de schemas 1/2, backup e settings separados.
- Áudio sintetizado, vapor limitado e materiais originais.
- Automação de cena, catálogo, validação, testes e build.

## Critérios ainda não completos

Arte e UI com acabamento comercial; localização integral; perfis persistentes de convidados; reconexão por identidade; Steam/relay; voz; animações; física cômica; oclusão do calor e colisões autoritativas completas; cenários extensos; gráficos individuais completos; testes humanos 1–4, internet real e performance 1080p. Não classificar este estado como atendimento integral à beta comercial do briefing.

## Validação executada

Versão 0.3: 30 verificações de domínio/transporte, 10 testes Edit Mode e 3 Play Mode aprovados; build Windows sem erros, incluindo shaders; quatro executáveis independentes sincronizaram 4.096 trechos. Foram testados o estado final limpo sem repetição de calor/pagamento, animação intermediária, colisão no chão exposto, paredes físicas de neve e migração de saves. Detalhes e limites em TEST_REPORT.md.
