# Abrir e editar em outro computador

1. Instale o Unity Hub e o Editor **Unity 6000.7.0f1**, a versão registrada em `ProjectSettings/ProjectVersion.txt`.
2. Clone `https://github.com/1Nascimento/JogoMeu.git` ou baixe o código pelo GitHub e extraia tudo para uma pasta local.
3. No Unity Hub, adicione a pasta que contém **Assets**, **Packages** e **ProjectSettings**. Abra com o Editor indicado acima.
4. Na primeira abertura, mantenha acesso à internet para restaurar os pacotes de `Packages/manifest.json` e `packages-lock.json`. Aguarde a importação dos assets e a compilação.
5. Abra **Assets/_MeltAntarctica/Scenes/Beta.unity** e pressione **Play**.

Código C#, cenas, texturas, materiais, fontes, arquivos `.meta`, configurações e testes estão versionados. Não é necessário baixar assets manualmente. Para editar C#, configure seu editor de código no Unity; ele recria os arquivos de solução/projeto.

`Library`, `Temp`, `Obj`, logs e configurações locais de usuário são recriados pelo Unity. A cópia de validação e os resultados brutos não são necessários. Evidências finais e instruções estão em `Docs`.

## Pacote completo com executável

O ZIP completo fica em **Releases** deste repositório e inclui também `Builds/Windows`. Para jogar sem o Editor, extraia tudo e execute `Builds/Windows/MeltAntarctica.exe`. Preserve os arquivos e pastas de apoio ao lado do executável. O download do código pela opção **Code → Download ZIP** não inclui a build, pois ela não é versionada no Git.

O instalador do Unity não acompanha o projeto. Editor e pacotes precisam ser instalados/restaurados no novo computador; o pacote não é uma instalação offline do Unity.

## Operação e configuração

Veja [automação glacial](Automation/README.md) para compra, posicionamento, associação e áreas dos robôs. Preços, rendimento, consumo e velocidades ficam no Inspector de `Assets/_MeltAntarctica/Resources/Automation/Catalog.asset`.

## Progresso pessoal, se quiser transferir

O save fica fora do projeto. Com o jogo fechado, copie `expedition-v1.json` e seu backup, se existirem, da pasta `%USERPROFILE%/AppData/LocalLow/Operation Thaw/Melt Antarctica` para o mesmo local no outro Windows. O repositório e o ZIP do projeto não incluem arquivos pessoais externos.
