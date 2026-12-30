# Make the forge your own

There are two ways to change what the forge offers. You can edit the settings files, which takes no programming, or add parts of your own from another mod.

| I want to | Do this |
|---|---|
| Change damage, costs, weights or which add-on opens a part | Edit the settings files |
| Change how a weapon swings | Edit `Movesets.yaml` |
| Change what the game's weapons turn into | Edit `Conversions.yaml` |
| Rename things or translate the mod | Edit the translation files |
| Add a material, a part shape, a model, a look or a combo | Write a small mod that uses the API |
| Add a whole new weapon type, gem or spell | Not possible from outside the mod, so suggest it on [Discord](https://discord.gg/Dmr9PQTy9m) |

## How a weapon is put together

Every weapon is made of three or four parts. A sword has a blade, a guard, a grip and a pommel.

- **The shape** of a part decides how it handles: reach, speed, weight and, for a blade or head, the attacks.
- **The material** decides how strong it is: damage, block, durability and cost.
- **The gem** adds an effect to the finished weapon. Shields, blood relics and foci take none.

The first part leads the weapon. A sword is named after its blade and fights the way its blade does.

## Changing the settings

Start the game once with the mod installed. The files are then in `BepInEx/config/ValheimArmoryEvolution`:

| File | What is in it |
|---|---|
| `Materials.yaml` | What each material gives to each part, and what it costs |
| `Parts.yaml` | What each shape changes, and the add-on that opens it |
| `Gems.yaml` | What each gem does |
| `Movesets.yaml` | The attacks of every weapon, alone and in pairs |
| `Conversions.yaml` | What each of the game's weapons is converted into |
| `Localizations` | The texts, one file a language |

Each `.yaml` file starts with an explanation of everything you can set in it. For example, this line in `Parts.yaml` is a long blade that hits a fifth harder, reaches half a meter further and takes more stamina:

```yaml
Sword:
  Blade:
    Long: { Damage: 1.2, Stamina: 1.3, Range: 0.5 }
```

- Changes to the `.yaml` files apply as soon as you save. Translations need a restart.
- On a server, the server's `.yaml` files count for everyone.
- Updates to the mod bring these files up to date by themselves. What you changed stays, and everything else gets the new values. When an update merges your changes, the file from before is kept beside it, ending in `.old`.
- Each file notes the version of the mod that wrote it. Leave that line as it is: with it, an update can tell your changes from old values, even in a file copied from another computer.
- The settings in `MidnightsFX.ValheimArmoryEvolution.cfg` are brought up to date the same way.
- Delete a file to get the original back at the next start.
- If something does not work, the BepInEx log says which entry it could not use.

## Adding parts from another mod

Your mod can add materials, shapes, models, looks and attack combos. They show up at the forge like the mod's own, with recipes, icons and gem glows made for them.

1. Copy one file, `API.cs`, into your mod.
2. Make a model of the part, or give a model that is already there a new material or color.
3. Register it when your mod starts.

[The API guide](ValheimArmoryEvolution/API/README.md) has the details, examples and what a model needs.

Choose the names of your parts with care. Players' weapons are saved with them, so they can't be changed later.
