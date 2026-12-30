# Adding parts from another mod

Your mod can add to what weapons are forged from: new materials, new shapes of a part, other models, other looks and attack combos, on their own or together. It can also read the materials, shapes, numbers and moves there are.

| To | Call |
|---|---|
| Add a material | `API.AddMaterial`, then `API.AddStats` for each part it goes into |
| Add a shape of a part, with a combo of its own if you like | `API.AddShape` |
| Give a shape there is another model, throughout or in one material | `API.AddModel` |
| Give parts another texture, color or Unity material | `API.AddLook` |
| Let a station turn a weapon of yours into a forged one | `API.AddConversion` |
| Read what there is | `API.GetMaterials`, `GetShapes`, `GetStats`, `GetStyle`, `GetMoves` |

The forge, recipes, icons, names, glows and saving need nothing more. Valheim Armory adds its antler set this way, in [EvolutionParts.cs](https://github.com/MidnightsFX/Valheim_Armory/blob/master/ValheimArmory/common/EvolutionParts.cs).

## Getting started

1. Copy [API.cs](API.cs) into your mod as it is. You need no reference to this mod's dll.
2. Name this mod as a soft dependency, so that yours starts after it.
3. Add your parts from `Awake`, once `API.IsAvailable` says that this mod is there.

```csharp
using ValheimArmoryEvolution;

[BepInPlugin(PluginGUID, "MyMod", "1.0.0")]
[BepInDependency(API.PluginGUID, BepInDependency.DependencyFlags.SoftDependency)]
public class MyMod : BaseUnityPlugin {
    public const string PluginGUID = "me.mymod";

    private void Awake() {
        if (API.IsAvailable) { ForgeParts.Add(); }
    }
}
```

- The first argument of every call that adds something is your plugin's GUID. The log names your mod by it.
- Weapons, kinds of materials and what a shape can change are enums, whose comments in `API.cs` say what each one does. Parts, materials and shapes go by their names in `Materials.yaml` and `Parts.yaml`, in upper or lower case.
- A call returns false when it adds nothing, and the log says why. A `Get` call returns null for a name there is none of, and the log lists the ones there are.
- Once the main menu has the game's items the weapons are made, and nothing more can be added. `API.IsOpen` says whether there is still time.

The examples below have `using static ValheimArmoryEvolution.API;` as well, which saves writing `API.NewMaterial`.

## Versions

`API.ApiVersion` is the version of the file you copied, and `API.InstalledApiVersion` that of the mod the player has, or 0 without it. You need to compare them only for something a later version added:

- A call the player's mod does not have yet does nothing, and returns false or null.
- A field or an enum's name it does not have yet is left out, with a warning in the log. A call for a weapon it does not have does nothing.

## Names players read

`Text` is what players read. It can be the words themselves, or a token of your own, which the game looks up in the player's language as it does an item's name:

```csharp
CustomLocalization texts = LocalizationManager.Instance.GetLocalization();
texts.AddTranslation("English", new Dictionary<string, string> { { "mymod_antler", "Antler" }, { "mymod_tined", "Tined" } });
texts.AddTranslation("German", new Dictionary<string, string> { { "mymod_antler", "Geweih" }, { "mymod_tined", "Gezackt" } });
```

- This is Jotunn's way, and translations your mod already loads from files work as well. A token of one of your items, or of the game, is as good as a new one.
- Give every token an English text. Jotunn shows it in the languages you leave out, and a token without any is shown in brackets.
- The text of a blade, a head, limbs or a prod is the weapon's name, after that of the material it is made of: "Antler Tine Sword".
- A `Text` you leave out is the `Name`. A slot with one of the mod's own names is called as the mod calls it.

## A material

```csharp
API.AddMaterial(PluginGUID, new NewMaterial {
    Name = "MyMod_Antler", Text = "$mymod_antler", Kind = MaterialKind.Bone, Like = "Bronze", Item = "HardAntler", ForgeLevel = 1,
});
API.AddLook(PluginGUID, new Look { Albedo = antlerTexture }, material: "MyMod_Antler");

API.AddStats(PluginGUID, "MyMod_Antler", WeaponType.Sword, "Blade", new PartStats {
    Values = { { "Damage.Lightning", 4f } },
    Cost = new Dictionary<string, Cost> { { "HardAntler", new Cost { Amount = 3, PerLevel = 3 } } },
}, "Short", "Arming");
```

- **Like** lends the material what it does not have: its look, its forge level, the game's weapon of its tier, and what the rest of a plain weapon is made of.
- A material goes into a part once `AddStats` gives it numbers for that part, and then into every shape that takes its kind. Shapes named at the end come in it whatever they take, as the metal blades above do.
- **Values** are named as in `Materials.yaml`, with a dot for one inside another. A name the part has no number for is left out, with a warning in the log. Those you leave out are as the material yours is like has them, so the blade above is a bronze one with lightning.
- **Cost** is as well when you leave it out. An empty one makes the part free.
- A material that leads a weapon (a blade, a head, limbs) gets a plain weapon of its own.

## A shape

```csharp
API.AddShape(PluginGUID, new NewShape {
    Weapon = WeaponType.Sword, Part = "Guard", Name = "MyMod_Tined", Text = "$mymod_tined", Model = tinedPrefab,
    Slots = new[] {
        new Slot { Kinds = MaterialKind.Metal },
        new Slot { Name = "Tines", Materials = new[] { "MyMod_Antler" } },
    },
    Style = new Dictionary<StyleStat, float> { { StyleStat.Parry, 1.1f } },
});
```

- **Slots**: up to four materials the player chooses, by kind (`MaterialKind.Metal | MaterialKind.Bone` takes both), by name or both. The first gives the part its numbers. Left out, they are those of the part's plain shape.
- **Style**: what the shape changes. `StyleStat` lists everything it can, and which of them multiply and which add.
- **Looks**: your own for each slot, whatever material is chosen. `Look.Of(prefab)` takes those on your prefab. Left out, the part looks like the chosen material.
- **Glow**: the shell a gem's glow is drawn on. Left out, one is made from the model.
- **ForgeLevel**: the station add-on that opens the shape: 1 for none, 2 the Swamp's, 3 the Mountain's, 4 the Plains', 5 the Mistlands', 6 the Ashlands', 7 the Deep North's. Left out, the station makes it without add-ons. Players see a locked shape as a ?. A material has the same field, and one that is found but locked shows only its picture and name, dimmed. Neither tells which add-on it waits for.
- **Fits**: the shape yours is outlined like. A bow's tips and wraps are modelled for the curve of each limb, and the rims of bucklers and tower shields for each outline. Name the one yours follows, or those parts will not sit on it.

## An attack combo

A blade or head of your own can bring its own moves:

```csharp
API.AddShape(PluginGUID, new NewShape {
    Weapon = WeaponType.Sword, Part = "Blade", Name = "MyMod_Tine", Text = "Tine Sword", Model = tinePrefab,
    Moves = new Moves {
        Weight = PairWeight.Light,
        Combo = new List<Swing> {
            new Swing { Animation = "knife_stab0", Speed = 1.1f, Damage = 0.8f },
            new Swing { Animation = "swing_longsword1", Speed = 1.2f },
            new Swing { Animation = "swing_axe2", Damage = 2f, Radius = 2f },
        },
        Secondary = new Swing { Animation = "sword_secondary", Knockback = 2f },
    },
});
```

- A combo has as many swings as you like, each with one of the game's own animations, of any weapon. `Movesets.yaml` shows the names, and what each field of a swing does.
- Each swing blends into the next. Only `swing_longsword1` right after `knife_stab1`, `swing_axe1` or `unarmed_attack1`, and `swing_axe2` right after `sword_secondary`, still jerk, as those leave the body turned.
- An animation the game does not have does nothing when its turn comes. The log warns of it as the player enters a world.
- What you leave out of `Moves` is as the weapon's plain shape has it.
- **PairMoves** are for a fist weapon on each hand. There each swing says in `Hands` which one lands it. For any other pair of one-handed weapons, `Weight` picks the moves.
- Bows, crossbows, shields, staffs, wands, foci and blood relics have no moves. A new core for a staff or a wand casts the spell of the shape it is outlined like. A new idol for a summoning staff calls the creature of the one it is outlined like, takes the same items, and needs the same add-on unless you set a `ForgeLevel`. A new head for a blood relic or a focus likewise has the power of the one it is outlined like.

## Another model or look

```csharp
// An antler pommel has a model of its own.
API.AddModel(PluginGUID, burrPrefab, WeaponType.Sword, "Pommel", "Disc", material: "MyMod_Antler");
// Tips made to fit your own limbs.
API.AddModel(PluginGUID, tipPrefab, WeaponType.Shortbow, "Tip", "Pinecone", leadShape: "MyMod_Rack");
// Iron flanged heads are red.
API.AddLook(PluginGUID, new Look { Tint = Color.red }, "Iron", WeaponType.Mace, "Head", "Flanged");
```

Everything left out of a `Look` stays as it was, so a `Tint` alone recolors a part. The exception is an `Albedo`, which drops the maps of the texture it replaces.

Where several looks fit, the closest one is used: for a shape, then the one its model came with, then for a part, a weapon and anything. At each of these, one for the chosen material comes first.

The mod's own textures are laid out for its own models. A model of yours needs a look, or a layout that suits them.

## Turning your own weapons into forged ones

```csharp
API.AddConversion(PluginGUID, new NewConversion {
    Weapon = "MyMod_SwordAntler", Build = "Sword.None.None/Arming:Bronze/Bar:Bronze/Leather:DeerHide+Bronze/Disc:MyMod_Antler",
});
// The same with a gem.
API.AddConversion(PluginGUID, new NewConversion { Weapon = "MyMod_SwordAntlerFrost", Like = "MyMod_SwordAntler", Gem = "DragonTear" });
```

- **Weapon** is the prefab of your weapon. Players then find it at the station while they carry it, as they do the game's own weapons.
- **Build** is the forged weapon as this mod saves it: the type, gem and paint, then each part's shape and its materials. `Conversions.yaml` has one for every weapon of the game to start from. Add your own materials and shapes first.
- It costs what forging and upgrading that weapon does, less what your recipe took. **Counts** makes one item of your recipe count as another: `{ "Iron", "BlackMetal" }`.
- This needs `API.InstalledApiVersion` 2 or later.

## Reading what there is

```csharp
// A blade that is swung as the arming sword is, but a little faster.
Moves moves = API.GetMoves(WeaponType.Sword, "Arming");
foreach (Swing swing in moves.Combo) { swing.Speed *= 1.1f; }

// Heavier than the shape it is made after.
Dictionary<StyleStat, float> style = API.GetStyle(WeaponType.Sword, "Blade", "Long");
style[StyleStat.Weight] *= 1.2f;

// Half again as sharp as iron, at iron's cost.
PartStats stats = API.GetStats("Iron", WeaponType.Sword, "Blade");
stats.Values["Damage.Slash"] *= 1.5f;
```

- What you get is a copy. Change it and add it as part of something of your own.
- It is what this mod comes with and what mods have added so far. A server's own settings files are not in it.
- `GetStats` gives every number a part has, so printing them is a quick way to learn their names. `GetStyle` gives every `StyleStat`.

## Models

A model is a prefab with one mesh and an empty child for each mark, the points where a weapon is put together. The mod's own are in `VAEUnity/Assets/VAE/Parts`, by weapon type and component: lay yours over one of the same part to get its size, direction and marks right.

- Every mark in the table has to be there. Others you find on the mod's own models can be left out.
- The mesh has one material for each slot, in their order. Any more wear the weapon's plain grip.
- A model with no metal in it, such as a blade all of bone whose metal slot only sets its numbers and cost, has an empty child `no_metal`. Unity leaves out a material nothing uses, so its materials are for its other slots.
- The mesh may not be moved, turned or scaled within the prefab. In Blender, tick **Apply Transform** when exporting.
- A blade, a head, limbs or a prod without a `Glow` of its own needs **Read/Write** on in Unity, and so does anything that bends.
- What bends as a bow or a crossbow is drawn has blend shapes, at even steps from straight to fully drawn. Without them it stays as it is.
- A weapon swung by hand lies along Z with its tip up, its edges to X and its flats to Y, and a fist weapon points along X. A shield has the back of its face at Y = 0, its front to Y and its top to Z. A bow stands along Z with its string towards -Y. A crossbow points along Z, with its prod along X.

| Weapon | Parts | Marks |
|---|---|---|
| Sword, Greatsword | Blade | `tip` |
| | Guard | `blade`, `gem` |
| | Grip | `bottom`, `top` |
| | Pommel | |
| Knife | Blade, Guard, Handle, Pommel | as a sword's |
| Axe, Battleaxe, Pickaxe, ThrowingAxe | Head | `edge_high`, `edge_low`, `gem` |
| | Collar | `head` |
| | Haft | `bottom`, `top` |
| | Cap | |
| Mace | Head | `edge_high`, `edge_low` |
| | Collar, Haft, Cap | as an axe's |
| Sledge | Head | `edge_high`, `edge_low` |
| | Collar | `head`, `gem` |
| | Haft, Cap | as an axe's |
| Spear, ThrowingSpear, Atgeir | Head | `tip` |
| | Collar | `head`, `gem` |
| | Shaft | `bottom`, `top` |
| | Butt | |
| Fist | Head | `base`, `tip` |
| | Plate | `head`, `gem` |
| | Grip | `bottom`, `top` |
| | Cuff | |
| Buckler, RoundShield, KiteShield, TowerShield | Face | `boss`, `emblem` |
| | Boss, Rim, Emblem | |
| Shortbow, Longbow, Greatbow | Limb, Wrap | |
| | Grip | `gem` |
| | Tip | `nock_bottom`, `nock_top`, and each with `_drawn` |
| LightCrossbow, Crossbow, HeavyCrossbow | Prod | `nock_0`, `nock_1`, each with `_drawn`, and `string_rest` |
| | Stock | `bolt_tip`, `gem`, `nut` |
| | Stirrup, Spanner | |
| Staff | Core | `middle` |
| | Binding | `core`, `gem` |
| | Stock | `bottom`, `top` |
| SummonStaff | Idol | `middle` |
| | Binding, Stock | as a staff's |
| Relic | Head | `heart` |
| | Setting | `relic` |
| | Grip | |
| Wand | Core | `middle` |
| | Collar | `core`, `gem` |
| | Handle | `bottom`, `top` |
| Focus | Head | `heart` |
| | Setting | `focus` |
| | Grip | |

`_drawn` is where a mark is when the weapon is fully drawn.

The first part listed leads the weapon.

## What to tell your players

- The server and everyone on it need your mod. Jotunn's `NetworkCompatibility` can see to that.
- What you add is saved in items by name, so never rename it.
- Without your mod, a weapon with your parts shows and fights as a plain one until the mod is back. A weapon *led* by your material is an item of your mod's, and the game removes it as it does any missing mod's items.
- `Materials.yaml`, `Parts.yaml`, `Movesets.yaml` and `Conversions.yaml` can change what you add as they change the rest. New files list it, and it is added to files that are already there, where an admin's own changes stay.
