# Verificações

Executadas em Unity 6000.7.0f1, na cópia isolada MeltAntartica-melt-shape.

- Aquecimento em 18 combinações de posição fracionária da grade e ângulo, usando a camada natural de neve: todas removeram massa.
- Campo original fora das edições preservado e reconstrução idêntica após serializar/recarregar os dados das células.
- Cinco regressões do filtro: isotropia, uniformidade, limites de valores e equivalência dos coeficientes pré-calculados com a avaliação contínua.
- Comparação da malha anterior com a nova, com a mesma massa, câmera, material e luz.
- Cena principal da cópia em Play Mode, com o secador doméstico real, sem melhorias, por 24 segundos de simulação. Consumo finito: energia de 100 para 64,50; volume remunerável derretido de 2,2113 m³. Ao atingir terreno já limpo, o aquecimento deixa de retirar massa e consumir energia, como antes.

As capturas de Play Mode são renderizações da própria câmera do jogo. O teste é automático e observável em uma janela flutuante; não foi gravado vídeo. Os saves do jogador não são carregados nem gravados.

Limites: a reconstrução ainda parte das células existentes. A alteração suaviza o contorno e a transição, sem transformar o terreno em uma simulação contínua independente da grade. A reconstrução de uma região editada custa mais CPU e continua no sistema assíncrono existente; o mapa sem edições não recebe a subdivisão adicional. Não foi medida uma sessão LAN entre dois PCs. Houve a exceção de indexação de busca da Unity na abertura do Editor, sem erro de compilação da versão final.

Dados brutos e logs: TestResults/MeltShape e Logs no projeto isolado. As capturas antes/depois e a saída das verificações acompanham esta pasta. Os scripts de teste ficam na cópia isolada para não depender das alterações paralelas na interface da base.

Na malha final, 22 raios sobre pontos visíveis atingiram o campo, sem falhas na amostra. A comparação de reconstrução usa a mesma massa após aquecimento e uma célula central removida no fixture; não representa dois instantes consecutivos da partida.
