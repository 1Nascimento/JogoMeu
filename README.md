# Melt Antarctica · desenvolvimento 0.4

A entrada recebeu marquise estrutural, identidade vetorial DEGELO, caixilhos recortados e painéis de chapa texturizada. [Fachada atual](Docs/EntranceFront.png).

Os setores agora têm telões TextMeshPro e telas com dados próprios da partida. Porta e interações receberam áudio; passos usam ganho base 0,30 e multiplicador interno 0,40. Ajuste o interior em Assets/_MeltAntarctica/Resources/CommandArt/StationAudio.asset → Interior Footsteps Multiplier. [Áudio de diagnóstico](Docs/StationAudio.wav), sem avaliação auditiva pelo assistente.

A central agora usa bancadas completas com tampo fino, gabinetes e monitores sobre pedestal, teclado e cabos. Texturas e materiais estão em Resources/CommandArt e são carregados na partida. [Ver bancada no jogo](Docs/CommandBench.png).

O acabamento industrial anterior introduziu ferramentas com carcaças segmentadas, fixadores, empunhaduras e mangueiras; a central tem revestimento modular, armários e consoles detalhados. [Comparação anterior](Docs/BeforeIndustrial/) e [validação](TEST_REPORT.md).

A revisão visual anterior acrescentou neve granulada com marcas suaves de vento, solo exposto mais escuro, carcaças curvas nos equipamentos, pintura texturizada, piso metálico e telas com gráficos próprios na central.

O degelo agora segue uma área circular com alcance e raio próprios de cada equipamento. A superfície baixa gradualmente até revelar o solo, e o terreno concluído permanece limpo. O mapa de 192 × 192 m mantém montanhas e limites físicos de neve.

As antigas casinhas de serviço deram lugar a uma central com interior acessível, portas automáticas e sete setores: equipamentos, melhorias, venda de recuperação, relatórios ao chefe, coleção, progresso e energia. Cada serviço exige estar junto ao balcão correspondente, dentro da central.

Derreter gelo registra **m² limpos pendentes**, sem dinheiro imediato. No balcão 04, envie o relatório para receber **$25 por m² concluído**, mais bônus de missão pendentes. O envio é apenas uma interação do jogo. O mesmo trabalho não pode ser cobrado duas vezes. Objetos recuperados continuam sendo vendidos separadamente no setor 03.

Os cinco equipamentos têm modelos, sons e animações de uso distintos. Secadores emitem ar quente; o profissional é maior e azul; o lança-chamas emite fogo, fumaça e luz. Há sons diferentes ao andar no gelo, solo exposto e piso metálico.

## Executar

Abra `Builds/Windows/MeltAntarctica.exe`. No editor Unity **6000.7.0f1**, abra `Assets/_MeltAntarctica/Scenes/Beta.unity` e pressione Play. A cena gera o cenário proceduralmente. URP 17.7 e Input System 6.7 do template foram preservados.

Comece na central, saia pela porta automática, descongele o terreno e volte ao balcão 04 para receber. Use o balcão 01 para comprar equipamentos e o 02 para melhorias.

WASD: movimento; mouse: câmera; Shift: corrida; Espaço: salto; botão esquerdo: calor; R: recarga acelerada; 1–5: equipamentos adquiridos; E: interagir com o balcão próximo; Tab: coleção; Esc: menu. O menu não pausa a simulação.

Solo inicia uma expedição nova; Continuar carrega o save do host. Saves 1–3 são migrados preservando dinheiro, equipamentos e progresso. Cortes antigos do schema 3 mantêm sua distribuição anterior; uma nova expedição começa com a nova superfície totalmente congelada. Uma nova partida só substitui o save no próximo salvamento; há backup.

## Cooperativo experimental

Host e até três convidados, TCP 28787, pelo IP numérico do host. No mesmo PC use `127.0.0.1`. Todos precisam desta build de protocolo 4. Não há relay, Steam ou descoberta automática. Nenhuma regra de firewall é alterada.

O mundo e o perfil do host são persistentes. **Convidados ainda usam perfis temporários**, sem recuperação de identidade após desconectar; seu saldo e área individual pendente não são recuperados. A sessão termina quando o host sai.

## Validação e ferramentas

36 verificações de domínio/transporte, 17 testes Edit Mode e 5 Play Mode aprovados. Build Windows sem erros e quatro executáveis sincronizados. Veja [TEST_REPORT.md](TEST_REPORT.md), [KNOWN_ISSUES.md](KNOWN_ISSUES.md) e [ARCHITECTURE.md](ARCHITECTURE.md). Ainda há arte procedural e interface IMGUI de desenvolvimento; não houve benchmark nem playtest humano prolongado.

Menu Melt Antarctica: gerar cena/catálogo, validar, testar e gerar build. Não execute dois editores no mesmo projeto; `.validation-project` é a cópia ignorada usada para validação isolada. Saves e settings ficam em `Application.persistentDataPath`, Operation Thaw/Melt Antarctica.

![Interior da central](Docs/CentralInterior.png)

![Equipamento em uso](Docs/Flamethrower.png)
