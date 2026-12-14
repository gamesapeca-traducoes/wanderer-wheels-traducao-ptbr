# Wanderer Wheels - Tradução PT-BR

![Wanderer Wheels - Tradução PT-BR](banner.png)

![Language](https://img.shields.io/badge/Language-C%23%20(.NET)-239120)
![Engine](https://img.shields.io/badge/Engine-Unity%206000%20IL2CPP-000000)
![Framework](https://img.shields.io/badge/Framework-BepInEx%206%20%2F%20Harmony-FF6F00)
![License](https://img.shields.io/badge/License-MIT-blue)

Tradução completa de Wanderer Wheels para português brasileiro, feita por fã,
gratuita e não oficial.

---

## Sobre o Projeto

- **Tradução completa**: diálogos, interface, catálogo de itens e epílogo —
  o jogo inteiro, do começo ao fim, incluindo as telas finais
- **Duas camadas**: os textos que vivem nos arquivos de dados são traduzidos
  nos próprios arquivos; os textos que só existem no código são traduzidos
  em tempo de execução por um plugin
- **Fontes com acentuação**: as fontes Anton e Quicksand do jogo ganharam os
  caracteres do português seguindo o desenho original, sem nenhum caractere
  faltando
- **Instalação segura**: instalador que confere a build por hash, faz backup
  completo antes de tocar em qualquer arquivo e desfaz tudo se algo falhar;
  restaurador que devolve o jogo ao estado genuíno, byte a byte, sem resíduo
- **Validada em gameplay**: jogo zerado com a tradução instalada, incluindo
  a cidade final e o epílogo

---

## Instalação

1. Baixe `WandererWheels_Traducao_PTBR_v1.0.0.zip` na
   [release mais recente](../../releases/latest)
   e extraia a pasta onde quiser.
2. Feche o jogo, se ele estiver aberto.
3. Execute **`Instalar_Traducao.bat`**. Ele localiza o jogo pela Steam,
   confere a build, faz o backup completo dos arquivos originais e instala.
4. Abra o jogo normalmente pela Steam. Pronto: tudo em português.

Compatível com a atualização 1.12v do jogo (build 27346870). Se a build não
bater, o instalador para sem tocar em nada. Dentro da pasta extraída, o
arquivo `LEIA-ME.txt` traz as mesmas instruções.

### Linux e Steam Deck (Proton)

**Não testado.** A tradução foi desenvolvida e validada no Windows. O
instalador é um script do Windows, então em Linux/Steam Deck ele não roda
direto; quem quiser testar por conta própria pode copiar manualmente o
conteúdo da pasta `payload` do ZIP para a pasta do jogo, mas esse caminho
não foi testado nem é suportado por enquanto.

### Desinstalação

Execute **`Restaurar_Original.bat`** com o jogo fechado. Ele confere o backup
por hash, restaura os 42 arquivos originais, remove a camada da tradução por
completo e só apaga o backup depois de confirmar que o jogo voltou ao estado
genuíno. Seus saves não são tocados nem na instalação nem na desinstalação.

---

## Engenharia Reversa e Arquitetura

O Wanderer Wheels é um jogo Unity 6000 IL2CPP sem arquivos de localização
expostos: os textos vivem espalhados pelos arquivos de cena e de recursos, e
parte deles só existe como literais no código compilado. A tradução foi feita
por engenharia reversa completa, em duas camadas. As principais soluções
estão no plugin, em [src/WandererPTBR/Plugin.cs](src/WandererPTBR/Plugin.cs):

- **Camada de dados**: inventário e tradução dos textos dentro dos 42
  arquivos de dados do jogo, com auditoria byte a byte do resultado — cada
  arquivo traduzido é reconstruído a partir do original mais o plano de
  trocas, e qualquer diferença fora do plano reprova a auditoria
- **Plugin em tempo de execução**: um plugin BepInEx 6 (6.0.0-be.793, com
  Doorstop 4.6.0) e Harmony traduz os textos que nascem no código — resumo
  final, tela de reparo, diálogos dinâmicos — com 597 traduções exatas e 64
  padrões para textos com valores variáveis
- **Proteção de tokens funcionais**: nem tudo que parece texto pode ser
  traduzido — algumas strings são chaves internas do jogo. Cada ocorrência
  suspeita foi conferida uma a uma; as funcionais ficaram no original e só a
  exibição é traduzida
- **Instalador atômico**: classifica o estado da instalação por hash
  (genuíno, já traduzido ou incompatível), nunca faz backup por cima de
  arquivos já traduzidos e reverte tudo se qualquer etapa falhar

---

## Compilação

O plugin é um projeto C# (.NET) chamado `WandererPTBR.csproj`, incluído neste
repositório. Requer o .NET SDK 6 e o jogo com o BepInEx 6 instalado, pois as
referências do projeto apontam para as DLLs da pasta `BepInEx` do jogo. Para
compilar:

```bash
git clone https://github.com/gamesapeca-traducoes/wanderer-wheels-traducao-ptbr.git
cd wanderer-wheels-traducao-ptbr
dotnet build src/WandererPTBR/WandererPTBR.csproj -c Release
```

A DLL gerada (`WandererPTBR.dll`) vai na pasta `BepInEx\plugins\WandererPTBR\`
do jogo, junto do BepInEx 6. A camada de dados e o instalador são produzidos
pelo ferramental do projeto e distribuídos prontos no ZIP da release.

---

## Créditos

- **Tradução e engenharia reversa:** `gamesapeca`
- **Jogo original:** Wanderer Wheels, da Sabotage Games (!Zabo)

---

## Licença

MIT — tradução independente feita para a comunidade. Veja o arquivo
[LICENSE](LICENSE).
