[English](README.md) | **Português (Brasil)**

# Extended Movset

Mod para tModLoader (Terraria) que dá a cada arma um moveset inteiro: os três botões do mouse
(esquerdo, meio e direito) combinados com Shift, Ctrl ou Alt dão doze ataques diferentes.
Os efeitos visuais vêm da biblioteca [AstralFx](../AstralFx/README.md).

Armas incluídas: **Astral Blade** (katana), **Astral Soul** (arco) e **Astral Lance** (lança).

## Stack

- C# / .NET 8 (`net8.0`), como mod de [tModLoader](https://github.com/tModLoader/tModLoader)
- Dependência de mod: `AstralFx` (declarada em `build.txt` via `modReferences`)
- Localização em `en-US` e `pt-BR` (`Localization/*.hjson`)
- Lado: `Both` (cliente e servidor)

## Estrutura de pastas

```
ExtendedMovset/
  ExtendedMovset.cs      classe do mod
  ExtendedMovset.csproj  projeto (referencia o tModLoader e o AstralFx)
  build.txt              manifesto do mod (autor, versão, dependências)
  description.txt        descrição exibida no tModLoader
  Common/
    Movesets/            framework do moveset (Move, MoveSlots, MovesetItem, MovesetPlayer, MoveCast)
    Effects/             pintura e efeitos compartilhados (AstralPalette, CosmicWeapon, PortalArt, SlashArt)
    DebugRecipes.cs      receitas de teste (veja "Receitas de depuração")
  Content/
    Items/               as três armas e seus sprites
    Projectiles/         projéteis e ataques de cada arma
  Localization/          textos em inglês e português do Brasil
  Tools/                 recolor-cosmic.ps1 (repintura dos sprites)
```

## Como o moveset funciona

`Common/Movesets` é o framework, e não sabe nada sobre as armas:

- **`MoveSlots`** — o índice de um ataque é `estância * 3 + botão`, então um moveset é
  simplesmente um vetor de doze posições. As vazias ficam `null` e não fazem nada.
- **`Move`** — o nome do ataque (uma chave de localização), o cooldown em ticks, se ele se
  repete enquanto o botão fica pressionado, e o que ele faz.
- **`MovesetItem`** — o `ModItem` que carrega esse vetor. `VanillaSlot` é a única posição
  que continua sendo tratada pelo jogo, para armas que querem um ataque normal por baixo
  do moveset (um arco gastando flechas, por exemplo); todo o resto é bloqueado no
  `CanUseItem`, então a arma nunca ataca sozinha.
- **`MovesetPlayer`** — lê o mouse e a tecla modificadora a cada tick, decide a posição e
  chama o ataque. A estância é capturada no clique, então soltar o Shift no meio de um
  ataque não o transforma em outro. Também é dele o estado que os ataques pedem
  emprestado do jogador: `Levitate`, `Lean`, `Drive` (dash), `Occupy` (enquanto um ataque
  toca, nenhum outro começa) e o passo do combo.
- **`MoveCast`** — mira no cursor e cria o projétil com o dano da arma.

Ctrl é a mesma tecla do Smart Cursor do jogo e Alt a do Smart Select, então segurá-las
também mexe nessas opções. É o mesmo caminho que o Lunatic Movset já usa.

Um ataque que precisa segurar o jogador no lugar é um `HeldMove` (veja
`Content/Projectiles/HeldMove.cs`): ele ocupa o moveset a cada tick, posiciona o braço e
morre sozinho quando sua duração acaba.

## Astral Blade

A katana do jogo temperada no céu cósmico. Receita: Katana + 18 Barras Lunares + 12
Fragmentos de Nebulosa + 12 de Poeira Estelar, no Manipulador Ancião.

| Comando | Ataque |
| --- | --- |
| Botão esquerdo | **Combo Astral** — corte descendente, corte ascendente pela mesma linha e uma estocada; cada golpe lança um corte na direção do cursor |
| Botão do meio | **Graviton Pull** — a lâmina é cravada para baixo e a onda arrasta tudo para dentro |
| Botão direito | **Judgment Cut** — abre uma dobra do espaço onde o cursor aponta, puxa o que estiver perto e retalha tudo lá dentro antes de implodir |
| Shift + esquerdo | **Rapid Slash** — um único avanço rápido até o cursor, imune enquanto dura, deixando uma fileira de cortes pendurada no ar |
| Shift + meio | **Graviton Push** — a lâmina é atirada para cima e a mesma onda arremessa tudo para longe |
| Alt + meio | **Judgment Cut End** — o mundo escurece, tudo no alcance congela enquanto uma tempestade de cortes o cruza, e o golpe final devolve o tempo numa explosão |

## Astral Soul

O Phantasm com a mesma pintura. Receita: Phantasm + 18 Barras Lunares + 12 Fragmentos de
Nebulosa + 12 de Vórtex, no Manipulador Ancião.

| Comando | Ataque |
| --- | --- |
| Botão esquerdo | tiro normal, gastando flechas — que saem como lascas do céu |
| Botão do meio | **Arrow Rain** — o jogador salta, atira uma flecha para cima num portal cósmico, e ela volta por um segundo portal aberto sobre o inimigo mais próximo, como chuva |
| Botão direito | **Feixe Astral** — o jogador salta, fica parado no ar inclinado à frente e solta um feixe cósmico reto com um projétil na ponta; segurar o botão carrega o tiro |
| Shift + direito | **Singularidade** — a mesma postura, mas o que sai do arco é uma semente: onde ela bater, vira um buraco negro que puxa inimigos e itens por três segundos e depois explode |

## Astral Lance

O Gungnir na mesma pintura. Receita: Gungnir + 18 Barras Lunares + 12 Fragmentos Solares +
12 de Poeira Estelar, no Manipulador Ancião.

| Comando | Ataque |
| --- | --- |
| Botão esquerdo | **Estocada** — a lança é recolhida ao quadril e projetada no cursor |
| Botão direito | **Arremesso Forçado** — salta, fica no ar com a lança puxada por cima do ombro, e a arremessa no cursor; ela atravessa tudo deixando um feixe cósmico e explode em cada inimigo que passa e no bloco onde crava |

O arremesso e os dois tiros do arco saem todos da mesma base (`AstralCast`), que é quem
cuida do salto, da suspensão no ar, da inclinação e da carga; cada um só decide o que sai
da mão no fim.

## A escala da distorção

O `DistortionSystem` do AstralFx mede a força de cada tipo numa unidade diferente, e errar
isso é o que faz um efeito sair exagerado. Pelo shader (`Shaders/AstralFx/Distortion.fx`):

| Tipo | Unidade da força | Faixa que funciona |
| --- | --- | --- |
| `Shockwave`, `Ripple`, `Heat`, `Beam` | pixels do mundo | 3 a 40, conforme o raio |
| `Pinch`, `Bulge` | fração do deslocamento | 0,3 a 1,5 |
| `Swirl` | **radianos** | 0,8 a 2,0 |

O `progress` também muda de sentido: no `Shockwave` é onde a frente está, no `Pinch` é o
miolo que fica intocado (útil para não amassar o próprio sprite do golpe), e nos outros não
é usado. O `Beam` tem uma ondulação embutida no shader, então nada que precise parecer uma
linha reta deve usá-lo — o Feixe Astral não usa distorção nenhuma por isso.

## Arte

Os sprites em `Content/Items` são os do jogo repintados por
`Tools/recolor-cosmic.ps1`, que coloca cada pixel numa rampa do céu noturno pelo seu
brilho e salpica algumas estrelas douradas nas partes iluminadas:

```powershell
Tools\recolor-cosmic.ps1 -Source ..\LunaticMovset-tools\VanillaImages\Item_2273.png -Output Content\Items\AstralBlade.png -Gamma 0.85
```

Em jogo, a arma na mão e todos os cortes são desenhados com o `CosmicFill` do AstralFx, que
troca o brilho do sprite pelo céu animado — o sprite estático é só o ícone do inventário.

## Pré-requisitos

- tModLoader instalado (o `.csproj` importa o `tMLMod.targets` do caminho Steam padrão
  `C:\Program Files (x86)\Steam\steamapps\common\tModLoader`, quando ele existe)
- SDK do .NET 8
- O projeto [AstralFx](../AstralFx/README.md) como pasta irmã, já compilado em Debug

## Compilando

O `.csproj` procura o `AstralFx.dll` na pasta irmã (`../AstralFx/bin/Debug/net8.0/`), que
existe tanto em `Dev` quanto em `ModSources`, já que as duas são a mesma coisa por
junction. O caminho que o README do AstralFx sugere (`$(tMLPath)\..\ModSources`) não vale
aqui, porque nesta máquina o `ModSources` fica em `Documents\My Games\Terraria`, e
`tMLPath` é só o nome do `tModLoader.dll`.

```powershell
dotnet build
```

## Receitas de depuração

Enquanto os ataques estão sendo ajustados, `Common/DebugRecipes.cs` dá a cada arma uma
receita extra que custa um bloco de terra e não exige estação de criação. Ela vem ligada
(`Enabled = true`); desligue o campo antes de jogar de verdade, ou apague o arquivo junto
com as chamadas `DebugRecipes.Add` em `Content/Items`.

## Licença

O repositório não inclui arquivo de licença.
