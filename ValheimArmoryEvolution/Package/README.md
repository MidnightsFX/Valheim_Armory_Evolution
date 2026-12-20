# Valheim Armory Evolution

Forge your own weapons.

![Swords, axes, maces and knives][one-handed]

## Over 51 billion weapons

Craft your ideal weapon from a multitude of materials and components.
Each weapon has 4 componets that can be crafted in a number of different styles,
and a huge number of materials. Find your playstyle, evolve your favorite weapons.

| Family | Types | Combinations |
|---|---|---:|
| One-handed | Swords, axes, maces, knives, fist weapons, spears | 4,611,276,800 |
| Two-handed | Atgeirs, greatswords, battleaxes, sledges | 25,273,737,216 |
| Shields | Bucklers, round, kite and tower shields | 432,652,288 |
| Bows | Shortbows, longbows, greatbows | 14,732,390,400 |
| Crossbows | Light crossbows, crossbows, heavy crossbows | 5,971,230,720 |
| **All** | **20 types from 491 part shapes** | **51,021,287,424** |

![Greatswords, battleaxes, sledges, atgeirs and spears][two-handed]

![Bucklers, round, kite and tower shields][shields]

![Shortbows, longbows, greatbows and crossbows][ranged]

## The Weapon Forge

Choose a weapon type, then click a part's picture to select its shape and material from a list.

![The Weapon Forge][forge]

The forge unlocks materials as you build add-ons for it.

| Level | Opens | The add-on usually built for it |
|---|---|---|
| 2 | Swamp | Bog Quench Trough |
| 3 | Mountains | Obsidian Whetstone |
| 4 | Plains | Lox Bellows |
| 5 | Mistlands | Rune Etcher |
| 6 | Ashlands | Ember Crucible |
| 7 | Deep North | Frost Mould Table |

All custom weapons are repairable at the weapon forge.

## Dual wielding

This works with vanilla, forged and other mod weapons. 
Spears, pickaxes, torches and the butcher knife are not able to be dual wielded.

- **Adding a second weapon:** hold the Off Hand Key (Left Alt, or the alternate button on a gamepad) and use a
  weapon to put it in your off hand, beside the one you already hold.
- **Swapping hands:** hold the key and use the weapon in your main hand.
- **Fist weapons** are one item per hand. A second one goes to the free hand without the key.
- If your main weapon is put away or lost, the off hand weapon becomes your main weapon.
- **Key hint:** with a keyboard, the game's key hints show the key whenever it would do something: beside the
  combat hints when a second weapon is on your hotbar, and in the inventory when one is in your bags.

Different weapon types will dynamically change your moveset. Heavier weapons result in slower styles.
Faster weapons result in quicker styles, and the type of weapon changes the moves in the combo.

- The heavier of the two decides the moveset: Quick, Light, Balanced or Heavy. Two fist weapons use the moveset of their shape.
- Each swing of a combo is landed by the main hand, the off hand or both, and each hand hits with its own
  weapon's damage and effects.
- You block with whichever of the two weapons blocks better.

The pair movesets are `Pairs` and `FistPairs` in `Movesets.yaml`, where each forged weapon shape has a `Weight`
and `Weights` sets it for every other weapon.
`Enable Dual Wielding` turns it off for a whole server. It is also off while another dual wielding mod is
installed, which then handles it.

## Configuration

All materials and modules are configurable and can be adjusted. Check out details in:
- Gems.yaml
- Materials.yaml
- Movesets.yaml
- Parts.yaml

## Compatibility

Compatible with: Path of Valheim! Epicloot! and many more!

If you run into issues please report them in discord or github issues.

## Future plans

- Forge parts ahead of time, then build weapons from the parts you carry.
- Many new and unique weapon parts and materials.
- A progression system that gradually unlocks modes and parts.
- Craftable custom arrows and bolts.
- Hybrid and mage weapons, made at a new table.
- Deep North orb expansion and support for all existing weapons.
- Deeper integration with Valheim Armory, including forging many of the existing styles.
- API for adding new weapon types, parts, materials etc

## Requirements

Needs [Valheim Armory](https://github.com/MidnightsFX/Valheim_Armory).

## Credits

Dual wielding is based on DualWielder from RustyMods'.

[one-handed]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/one_handed.png?raw=true
[two-handed]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/two_handed.png?raw=true
[shields]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/shields.png?raw=true
[ranged]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/ranged.png?raw=true
[forge]: https://github.com/MidnightsFX/Valheim_Armory_Evolution/blob/master/ReadmeImages/forge.png?raw=true
