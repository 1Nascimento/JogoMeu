# Limitações conhecidas

- Estado de desenvolvimento, sem aceite comercial integral.
- Multiplayer direto experimental, sem autenticação/criptografia/relay/Steam. Host encerra sessão ao sair, sem migração.
- Convidados usam perfis temporários. Desconectar perde renda/inventário individual do convidado; progresso de gelo fica com o host. Não há recuperação de identidade.
- Validação de deslocamento não substitui física autoritativa; calor pode atravessar obstáculos. Revisar antes de abrir partidas a desconhecidos.
- Interface IMGUI inicial; não inclui remapeamento de teclas nem navegação completa por controle. Texto ambiental não é integralmente traduzido.
- Configurações gráficas por preset; falta controle individual completo de resolução, partículas, sombras e distância.
- Modelos, aurora e cenário são arte procedural inicial. Não representam qualidade visual final. Apenas subconjunto visual das descobertas planejadas.
- Música e voz ainda não implementadas. Sons sintetizados precisam mixagem e variação. Gotas, gelo localmente deformável e física cômica estão pendentes.
- Salvamento só persiste perfil do host na continuação. Não há migração além do schema 1. Não existe múltiplo slot nem Steam Cloud.
- Snapshots completos a 5 Hz e envio TCP síncrono requerem profiling. Sem benchmark real em hardware intermediário.
- Necessários playtests humanos de conforto, diversão, economia, reconexão, descoberta simultânea e quatro jogadores em PCs distintos.
