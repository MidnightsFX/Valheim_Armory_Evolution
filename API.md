# Adding parts from another mod

Your mod can add to what weapons are forged from: new materials, new shapes of a part, other models and other looks, on their own or together. The calls are in `ValheimArmoryEvolution.Api`. The weapon types and numbers they take are in `ValheimArmoryEvolution.modules.Weapons`, and the moves in `ValheimArmoryEvolution.modules.Combat`.

| To add | Call |
|---|---|
| A material | `ArmoryParts.AddMaterial`, then `AddStats` for each part it goes into |
| A shape of a part | `ArmoryParts.AddShape` |
| Another model for a shape there is, throughout or in one material | `ArmoryParts.AddModel` |
| Another texture, color or Unity material | `ArmoryParts.AddLook` |

The forge, recipes, icons, names, glows and saving need nothing more.

A call returns false when it adds nothing, and the log says which mod and why.

## Getting started

Reference `ValheimArmoryEvolution.dll` without copying it along (`<Private>false</Private>`), name the mod as a soft dependency so that yours loads after it, and add your parts from `Awake`:

```csharp
[BepInPlugin("me.mymod", "MyMod", "1.0.0")]
[BepInDependency("MidnightsFX.ValheimArmoryEvolution", BepInDependency.DependencyFlags.SoftDependency)]
public class MyMod : BaseUnityPlugin {
    private void Awake() {
        if (Chainloader.PluginInfos.ContainsKey("MidnightsFX.ValheimArmoryEvolution")) { ForgeParts.Add(); }
    }
}
```

Keep everything that names this mod's types in a class of its own, here `ForgeParts`, so that your mod also loads without this one.

Once the main menu has the game's items the weapons are made, and nothing more can be added. `ArmoryParts.IsOpen` says whether there is still time.

## A material

```csharp
ArmoryParts.AddMaterial(new NewMaterial {
    Name = "MyMod_Antler", Text = "Antler", Kind = MaterialKind.Bone, Like = "Bronze", Item = "HardAntler", ForgeLevel = 1,
});
ArmoryParts.AddLook(new PartLook { Albedo = antlerTexture }, material: "MyMod_Antler");

LeadStats blade = ArmoryParts.StatsOf<LeadStats>("Bronze", WeaponType.Sword, "Blade");
blade.Damage.Lightning = 4;
blade.Cost = new Dictionary<string, PartCost> { { "HardAntler", new PartCost { Amount = 3, PerLevel = 3 } } };
ArmoryParts.AddStats("MyMod_Antler", WeaponType.Sword, "Blade", blade, "Short", "Arming");
```

- **Like** lends the material what it does not have: its look, its forge level, the game's weapon of its tier, and what the rest of a plain weapon is made of.
- A material goes into a part once `AddStats` gives it numbers for that part, and then into every shape that takes its kind. Shapes named at the end come in it whatever they take, as the metal blades above do.
- A material that leads a weapon (a blade, a head, limbs) gets a plain weapon of its own.
- Numbers without a `Cost` make the part free.

## A shape

```csharp
ArmoryParts.AddShape(new NewShape {
    Weapon = WeaponType.Sword, Part = "Guard", Name = "MyMod_Tined", Text = "Tined", Model = tinedPrefab,
    Slots = new[] {
        new ShapeSlot { Kinds = MaterialKind.Metal },
        new ShapeSlot { Name = "Tines", Text = "Tines", Materials = new[] { "MyMod_Antler" } },
    },
    Style = new PartStyle { Parry = 1.1f },
});
```

- **Slots**: up to three materials the player chooses, by kind, by name or both. The first gives the part its numbers. Left out, they are those of the part's plain shape.
- **Style**: what the shape changes, as in `Parts.yaml`. **Moves**: how a weapon with this leading part is swung, as in `Movesets.yaml`. `StyleOf` and `MovesOf` give you a copy of another shape's to start from.
- **Looks**: your own for each slot, whatever material is chosen. `PartLook.Of(prefab)` takes those on your prefab. Left out, the part looks like the chosen material.
- **Glow**: the shell a gem's glow is drawn on. Left out, one is made from the model.
- **Fits**: the shape yours is outlined like. A bow's tips and wraps are modelled for the curve of each limb, and the rims of bucklers and tower shields for each outline. Name the one yours follows, or those parts will not sit on it.

## Another model or look

```csharp
// An antler pommel has a model of its own.
ArmoryParts.AddModel(burrPrefab, WeaponType.Sword, "Pommel", "Disc", material: "MyMod_Antler");
// Tips made to fit your own limbs.
ArmoryParts.AddModel(tipPrefab, WeaponType.Shortbow, "Tip", "Pinecone", leadShape: "MyMod_Rack");
// Iron flanged heads are red.
ArmoryParts.AddLook(new PartLook { Tint = Color.red }, "Iron", WeaponType.Mace, "Head", "Flanged");
```

Everything left out of a `PartLook` stays as it was, so a `Tint` alone recolors a part. The exception is an `Albedo`, which drops the maps of the texture it replaces.

Where several looks fit, the closest one is used: for a shape, then the one its model came with, then for a part, a weapon and anything. At each of these, one for the chosen material comes first.

The mod's own textures are laid out for its own models. A model of yours needs a look, or a layout that suits them.

## Models

A model is a prefab with one mesh and an empty child for each mark, the points where a weapon is put together. The mod's own are in `VAEUnity/Assets/VAE/Bundle/Parts`: lay yours over one of the same part to get its size, direction and marks right.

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
| Axe, Battleaxe | Head | `edge_high`, `edge_low`, `gem` |
| | Collar | `head` |
| | Haft | `bottom`, `top` |
| | Cap | |
| Mace | Head | `edge_high`, `edge_low` |
| | Collar, Haft, Cap | as an axe's |
| Sledge | Head | `edge_high`, `edge_low` |
| | Collar | `head`, `gem` |
| | Haft, Cap | as an axe's |
| Spear, Atgeir | Head | `tip` |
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

`_drawn` is where a mark is when the weapon is fully drawn.

The first part listed leads the weapon. Its numbers are `LeadStats`, or `FaceStats`, `LimbStats` and `ProdStats` for shields, bows and crossbows. Asking `AddStats` for a part with the wrong class tells you the right one.

## What to tell your players

- The server and everyone on it need your mod. Jotunn's `NetworkCompatibility` can see to that.
- What you add is saved in items by name, so never rename it.
- Without your mod, a weapon with your parts shows and fights as a plain one until the mod is back. A weapon *led* by your material is an item of your mod's, and the game removes it as it does any missing mod's items.
- `Materials.yaml`, `Parts.yaml` and `Movesets.yaml` can change what you add as they change the rest. New files list it. A file that is already there is left alone, and your numbers count until someone adds an entry.
