# Valheim Armory Evolution

![Weapons changing part by part, new attacks and spells, then a greatbow being shot][clip]

## Don't find your weapon. Forge it.

**28 weapon types. 747 part shapes. 57,164 weapon shapes, 87 trillion ways to craft them together.** Make something fun.

- **Everything from knives to sledges** Swords, axes, throwing axes, maces, knives, fist weapons, lunging spears, throwing spears, atgeirs, greatswords, battleaxes, sledges and pickaxes, four kinds of shield, three sizes of bow and crossbow, staffs, summoning staffs and wands, and blood relics and elemental foci for your off hand.
- **Piece by piece** A longer blade reaches further, a heavy head hits harder, a light grip saves your stamina. The shape decides how you swing, with more than 50 new moves.
- **Two kinds of spear** The forge's big ones leap or spin at the enemy. The bench's light ones are thrown.
- **Pickaxes that mine their own way** Dig wide, strike twice with every swing, crack several rocks at once, or clear a vein without a hole in the ground.
- **Custom Effects** Many ways to enhance your weapon, whatever your playstyle.
- **Dynamic dualwielding** Any two one-handed weapons, vanilla, forged or from other mods, combos change depending on the weapons. Or forge two swords, axes, maces, knives or fist weapons as one dual weapon.
- **Bowstrings draw** Sprint with a shortbow, plant your feet and loose a greatbow or wind up a crossbow. A spanner from the Mistlands keeps a crossbow loaded on your back.

## The Weapon Forge

Build it and your weapon lies on its table. Choose a kind of weapon along the front, click a part to change its shape and materials, and point at any of them to see what it would do to the stats. Drag the weapon to look at it from every side. Discover materials as you adventure.

![The Weapon Forge][forge]

Found a better metal? Pick your weapon under **Upgrade** and change it up. Using a station repairs every forged weapon you carry that it has the add-ons to make. Any other weapon made there can still be repaired with the hammer beside the panel.

A weapon's tooltip lists its parts. Hold **Shift** (controller: **left trigger**) to see what each one does and which stats they change. A tooltip taller than the screen scrolls with the **mouse wheel** (controller: **right stick**).

### Converting the game's weapons

Already attached to your Frostner? Carry one of the game's weapons to the station that makes its kind, and it is listed after your forged ones under **Upgrade**. Pick it to see what it becomes, what changes and what that costs, then press **Convert**. You need the add-on of the weapon's own biome.

- Its quality, wear, maker and Epic Loot enchantments stay, and so do the patterns of most shields. From then on it is a forged weapon like any other, and you can swap its parts.
- You pay what the forged weapon costs, less what the game's recipe took.
- It can't be turned back.
- Spears become throwing spears, at the Bowyer's Bench. Flint, stone, wood and antler weapons, tools, magic staffs and Dyrnwyn can't be converted.

Bows, crossbows, throwing axes and throwing spears are made the same way at the **Bowyer's Bench**. 
Each station starts with what the Black Forest offers. It has an add-on for every later biome, which opens that biome's materials and part shapes.

Staffs, wands, foci and blood relics are made at the **Seidr Altar**.

With [Dvergr Automation](https://github.com/MidnightsFX/Valheim_DvergerAutomation) 0.13.3 or later installed, every Autosorter whose range covers a station supplies it from the chests it links. The switch below the hammer turns that off and on.

A wand's second attack is its spell charged. A focus adds its element to every hit of the weapon beside it. The power of a focus or a relic is used with **B** (controller: **block** and the button that puts weapons away).

## Dual wielding

There are two ways to fight with a weapon in each hand:

- **Hold two single weapons.** Any two one-handed weapons, which don't have to match.
- **Forge a dual weapon.** Swords, axes, maces, knives and fists have a **Dual** tab at the Weapon Forge. It makes two of the same weapon as one item, which costs, weighs and fights the same as two single ones.

For two single weapons:

| Do this | With this |
|---|---|
| Take a second weapon in your off hand | Hold **Left Alt** (controller: press in the **left stick**) and use the weapon |
| Swap hands | Hold it and use the weapon in your main hand |
| Fill both fists | Just use a second fist weapon |

The heavier weapon sets the pace, from quick to heavy. Spears, throwing axes, torches and the butcher knife don't pair up.
The key and the button can be changed in the settings.

## Good to know

- Needs [Valheim Armory](https://github.com/MidnightsFX/Valheim_Armory)
- Install it on the server and on every client. The server's settings apply to everyone.
- Every material, part, gem and moveset can be tuned in `Materials.yaml`, `Parts.yaml`, `Gems.yaml` and `Movesets.yaml`, and what the game's weapons turn into in `Conversions.yaml`. Converting can be turned off in the settings. An update brings these files and the mod's other settings up to date by itself and keeps your changes.
- This is an early release. Balance will shift, so tell us what feels too strong or too weak on [Discord](https://discord.gg/Dmr9PQTy9m).

## For mod authors

Another mod can add its own materials, part shapes, models, textures and attack combos to the forge, and let players convert its weapons. See [the API guide](https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ValheimArmoryEvolution/API/README.md).

## Coming up

More parts and materials, bolts and arrows, and hybrid weapons.

## Thanks

Dual wielding is based on DualWielder by RustyMods.

[clip]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/trailer.webp?raw=true
[forge]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/forge.png?raw=true
