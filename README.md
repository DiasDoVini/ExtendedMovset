**English** | [Português (Brasil)](README.pt-BR.md)

# Extended Movset

A tModLoader (Terraria) mod that gives each weapon a whole moveset: the three mouse buttons
(left, middle and right) combined with Shift, Ctrl or Alt give twelve different attacks.
The visual effects come from the [AstralFx](../AstralFx/README.md) library.

Included weapons: **Astral Blade** (katana), **Astral Soul** (bow) and **Astral Lance** (spear).

## Stack

- C# / .NET 8 (`net8.0`), as a [tModLoader](https://github.com/tModLoader/tModLoader) mod
- Mod dependency: `AstralFx` (declared in `build.txt` via `modReferences`)
- Localization in `en-US` and `pt-BR` (`Localization/*.hjson`)
- Side: `Both` (client and server)

## Folder structure

```
ExtendedMovset/
  ExtendedMovset.cs      mod class
  ExtendedMovset.csproj  project (references tModLoader and AstralFx)
  build.txt              mod manifest (author, version, dependencies)
  description.txt        description shown in tModLoader
  Common/
    Movesets/            moveset framework (Move, MoveSlots, MovesetItem, MovesetPlayer, MoveCast)
    Effects/             shared painting and effects (AstralPalette, CosmicWeapon, PortalArt, SlashArt)
    DebugRecipes.cs      test recipes (see "Debug recipes")
  Content/
    Items/               the three weapons and their sprites
    Projectiles/         projectiles and attacks of each weapon
  Localization/          English and Brazilian Portuguese texts
  Tools/                 recolor-cosmic.ps1 (sprite repainting)
```

## How the moveset works

`Common/Movesets` is the framework, and it knows nothing about the weapons:

- **`MoveSlots`** — an attack's index is `stance * 3 + button`, so a moveset is
  simply an array of twelve slots. Empty ones stay `null` and do nothing.
- **`Move`** — the attack's name (a localization key), the cooldown in ticks, whether it
  repeats while the button is held, and what it does.
- **`MovesetItem`** — the `ModItem` that carries this array. `VanillaSlot` is the only
  slot still handled by the game, for weapons that want a normal attack underneath
  the moveset (a bow spending arrows, for example); everything else is blocked in
  `CanUseItem`, so the weapon never attacks on its own.
- **`MovesetPlayer`** — reads the mouse and the modifier key every tick, decides the slot and
  calls the attack. The stance is captured at the click, so releasing Shift in the middle of
  an attack doesn't turn it into another one. It also holds the state that attacks borrow
  from the player: `Levitate`, `Lean`, `Drive` (dash), `Occupy` (while an attack
  plays, no other starts) and the combo step.
- **`MoveCast`** — aims at the cursor and creates the projectile with the weapon's damage.

Ctrl is the same key as the game's Smart Cursor and Alt the one for Smart Select, so holding them
also toggles those options. It's the same path the Lunatic Movset already uses.

An attack that needs to hold the player in place is a `HeldMove` (see
`Content/Projectiles/HeldMove.cs`): it occupies the moveset every tick, positions the arm and
dies on its own when its duration ends.

## Astral Blade

The game's katana tempered in the cosmic sky. Recipe: Katana + 18 Luminite Bars + 12
Nebula Fragments + 12 Stardust Fragments, at the Ancient Manipulator.

| Input | Attack |
| --- | --- |
| Left button | **Astral Combo** — downward slash, upward slash along the same line and a thrust; each hit launches a slash toward the cursor |
| Middle button | **Graviton Pull** — the blade is driven downward and the wave drags everything inward |
| Right button | **Judgment Cut** — opens a fold in space where the cursor points, pulls in whatever is nearby and slashes everything inside before imploding |
| Shift + left | **Rapid Slash** — a single fast dash to the cursor, invulnerable while it lasts, leaving a row of slashes hanging in the air |
| Shift + middle | **Graviton Push** — the blade is thrown upward and the same wave hurls everything away |
| Alt + middle | **Judgment Cut End** — the world darkens, everything in range freezes while a storm of slashes crosses it, and the final blow returns time in an explosion |

## Astral Soul

The Phantasm with the same paint. Recipe: Phantasm + 18 Luminite Bars + 12 Nebula Fragments +
12 Vortex Fragments, at the Ancient Manipulator.

| Input | Attack |
| --- | --- |
| Left button | normal shot, spending arrows — which come out as shards of the sky |
| Middle button | **Arrow Rain** — the player jumps, shoots an arrow upward into a cosmic portal, and it comes back through a second portal opened over the nearest enemy, like rain |
| Right button | **Astral Beam** — the player jumps, stays still in the air leaning forward and releases a straight cosmic beam with a projectile at the tip; holding the button charges the shot |
| Shift + right | **Singularity** — the same stance, but what leaves the bow is a seed: where it hits, it becomes a black hole that pulls in enemies and items for three seconds and then explodes |

## Astral Lance

Gungnir in the same paint. Recipe: Gungnir + 18 Luminite Bars + 12 Solar Fragments +
12 Stardust Fragments, at the Ancient Manipulator.

| Input | Attack |
| --- | --- |
| Left button | **Thrust** — the spear is pulled back to the hip and projected at the cursor |
| Right button | **Forced Throw** — jumps, stays in the air with the spear pulled over the shoulder, and throws it at the cursor; it pierces everything leaving a cosmic beam and explodes on each enemy it passes and on the block where it lodges |

The throw and the bow's two shots all come from the same base (`AstralCast`), which handles
the jump, the suspension in the air, the lean and the charge; each one only decides what leaves
the hand at the end.

## The distortion scale

AstralFx's `DistortionSystem` measures the strength of each type in a different unit, and getting
this wrong is what makes an effect come out exaggerated. From the shader (`Shaders/AstralFx/Distortion.fx`):

| Type | Strength unit | Range that works |
| --- | --- | --- |
| `Shockwave`, `Ripple`, `Heat`, `Beam` | world pixels | 3 to 40, depending on the radius |
| `Pinch`, `Bulge` | fraction of the displacement | 0.3 to 1.5 |
| `Swirl` | **radians** | 0.8 to 2.0 |

`progress` also changes meaning: in `Shockwave` it is where the front is, in `Pinch` it is the
core that stays untouched (useful to avoid crushing the attack's own sprite), and in the others it
is unused. `Beam` has a ripple built into the shader, so nothing that needs to look like a
straight line should use it — the Astral Beam uses no distortion at all for this reason.

## Art

The sprites in `Content/Items` are the game's own, repainted by
`Tools/recolor-cosmic.ps1`, which places each pixel on a night-sky ramp by its
brightness and sprinkles a few golden stars on the lit parts:

```powershell
Tools\recolor-cosmic.ps1 -Source ..\LunaticMovset-tools\VanillaImages\Item_2273.png -Output Content\Items\AstralBlade.png -Gamma 0.85
```

In game, the weapon in hand and all the slashes are drawn with AstralFx's `CosmicFill`, which
replaces the sprite's brightness with the animated sky — the static sprite is only the inventory icon.

## Prerequisites

- tModLoader installed (the `.csproj` imports `tMLMod.targets` from the default Steam path
  `C:\Program Files (x86)\Steam\steamapps\common\tModLoader`, when it exists)
- .NET 8 SDK
- The [AstralFx](../AstralFx/README.md) project as a sibling folder, already built in Debug

## Building

The `.csproj` looks for `AstralFx.dll` in the sibling folder (`../AstralFx/bin/Debug/net8.0/`), which
exists in both `Dev` and `ModSources`, since the two are the same thing through a
junction. The path that AstralFx's README suggests (`$(tMLPath)\..\ModSources`) doesn't apply
here, because on this machine `ModSources` is in `Documents\My Games\Terraria`, and
`tMLPath` is just the name of `tModLoader.dll`.

```powershell
dotnet build
```

## Debug recipes

While the attacks are being tuned, `Common/DebugRecipes.cs` gives each weapon an extra
recipe that costs one dirt block and requires no crafting station. It comes enabled
(`Enabled = true`); turn the field off before playing for real, or delete the file along
with the `DebugRecipes.Add` calls in `Content/Items`.

## License

The repository does not include a license file.
