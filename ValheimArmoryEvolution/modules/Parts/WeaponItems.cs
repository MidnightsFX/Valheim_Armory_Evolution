using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Visuals;

namespace ValheimArmoryEvolution.modules.Parts {

    // The game's own weapons of one type, which lend ours what they do not work out themselves.
    internal class GameWeapons {
        // What the prefabs are cloned from.
        internal string Base;
        // One a tier: sounds, hit effects and trail. For a shield, its bash, block sounds and adrenaline.
        internal Dictionary<Metal, string> Tiers;
        // Those with an Ashlands gem: what that gem does and how it looks. And the same weapon without one.
        internal Dictionary<Gem, string> WithGems;
        internal string WithoutGem;
        // Where ours fight as Valheim Armory's sledges do: in the stance and with the attack of this weapon, and with the tier's
        // own attack as the secondary.
        internal string Combo;
    }

    // One item per weapon type and tier, the tier being the metal of its leading part. Which weapon of that tier it is comes
    // from the build in the item's custom data.
    internal static class WeaponItems {
        private static readonly Dictionary<WeaponType, GameWeapons> game = new Dictionary<WeaponType, GameWeapons> {
            { WeaponType.Sword, new GameWeapons {
                Base = "SwordIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SwordBronze" }, { Metal.Iron, "SwordIron" }, { Metal.Silver, "SwordSilver" },
                    { Metal.BlackMetal, "SwordBlackmetal" }, { Metal.Mistlands, "SwordMistwalker" },
                    { Metal.Flametal, "SwordNiedhogg" }, { Metal.Embersteel, "SwordNiedhogg" }, { Metal.Gold, "SwordGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            } },
            // The game has no one-handed axe of silver or flametal.
            { WeaponType.Axe, new GameWeapons {
                Base = "AxeIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "AxeBronze" }, { Metal.Iron, "AxeIron" }, { Metal.Silver, "AxeIron" },
                    { Metal.BlackMetal, "AxeBlackMetal" }, { Metal.Mistlands, "AxeJotunBane" },
                    { Metal.Flametal, "AxeBlackMetal" }, { Metal.Embersteel, "AxeBlackMetal" }, { Metal.Gold, "AxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            } },
            // Nor a mace of the Mistlands.
            { WeaponType.Mace, new GameWeapons {
                Base = "MaceIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "MaceBronze" }, { Metal.Iron, "MaceIron" }, { Metal.Silver, "MaceSilver" },
                    { Metal.BlackMetal, "MaceNeedle" }, { Metal.Mistlands, "MaceNeedle" },
                    { Metal.Flametal, "MaceEldner" }, { Metal.Embersteel, "MaceEldner" }, { Metal.Gold, "MaceGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "MaceEldnerBlood" }, { Gem.Iolite, "MaceEldnerLightning" }, { Gem.Jade, "MaceEldnerNature" },
                },
                WithoutGem = "MaceEldner",
            } },
            // Nor a one-handed knife of iron, the Mistlands or flametal, nor any with a gem.
            { WeaponType.Knife, new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "KnifeCopper" }, { Metal.Iron, "KnifeChitin" }, { Metal.Silver, "KnifeSilver" },
                    { Metal.BlackMetal, "KnifeBlackMetal" }, { Metal.Mistlands, "KnifeBlackMetal" },
                    { Metal.Flametal, "KnifeBlackMetal" }, { Metal.Embersteel, "KnifeBlackMetal" }, { Metal.Gold, "KnifeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            } },
            // All of the game's are a pair in one item, worn as part of the body, so ours are made like a knife.
            { WeaponType.Fist, new GameWeapons {
                Base = "KnifeCopper",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "FistBjornClaw" }, { Metal.Iron, "FistBjornClaw" }, { Metal.Silver, "FistFenrirClaw" },
                    { Metal.BlackMetal, "FistBjornUndeadClaw" }, { Metal.Mistlands, "FistBjornUndeadClaw" },
                    { Metal.Flametal, "FistBjornUndeadClaw" }, { Metal.Embersteel, "FistBjornUndeadClaw" }, { Metal.Gold, "FistGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SwordNiedhoggBlood" }, { Gem.Iolite, "SwordNiedhoggLightning" }, { Gem.Jade, "SwordNiedhoggNature" },
                },
                WithoutGem = "SwordNiedhogg",
            } },
            // Nor a spear of black metal.
            { WeaponType.Spear, new GameWeapons {
                Base = "SpearWolfFang",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SpearBronze" }, { Metal.Iron, "SpearElderbark" }, { Metal.Silver, "SpearWolfFang" },
                    { Metal.BlackMetal, "SpearElderbark" }, { Metal.Mistlands, "SpearCarapace" },
                    { Metal.Flametal, "SpearSplitner" }, { Metal.Embersteel, "SpearSplitner" }, { Metal.Gold, "SpearGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SpearSplitner_Blood" }, { Gem.Iolite, "SpearSplitner_Lightning" }, { Gem.Jade, "SpearSplitner_Nature" },
                },
                WithoutGem = "SpearSplitner",
            } },
            // Nor an atgeir of silver or flametal, or with an Ashlands gem.
            { WeaponType.Atgeir, new GameWeapons {
                Base = "AtgeirIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "AtgeirBronze" }, { Metal.Iron, "AtgeirIron" }, { Metal.Silver, "AtgeirIron" },
                    { Metal.BlackMetal, "AtgeirBlackmetal" }, { Metal.Mistlands, "AtgeirHimminAfl" },
                    { Metal.Flametal, "AtgeirBlackmetal" }, { Metal.Embersteel, "AtgeirBlackmetal" }, { Metal.Gold, "AtgeirGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "SpearSplitner_Blood" }, { Gem.Iolite, "SpearSplitner_Lightning" }, { Gem.Jade, "SpearSplitner_Nature" },
                },
                WithoutGem = "SpearSplitner",
            } },
            // Nor a greatsword before black metal, or of the Mistlands.
            { WeaponType.Greatsword, new GameWeapons {
                Base = "THSwordKrom",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "THSwordKrom" }, { Metal.Iron, "THSwordKrom" }, { Metal.Silver, "THSwordKrom" },
                    { Metal.BlackMetal, "THSwordKrom" }, { Metal.Mistlands, "THSwordKrom" },
                    { Metal.Flametal, "THSwordSlayer" }, { Metal.Embersteel, "THSwordSlayer" }, { Metal.Gold, "THSwordGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "THSwordSlayerBlood" }, { Gem.Iolite, "THSwordSlayerLightning" }, { Gem.Jade, "THSwordSlayerNature" },
                },
                WithoutGem = "THSwordSlayer",
            } },
            // Nor a battleaxe of bronze or flametal.
            { WeaponType.Battleaxe, new GameWeapons {
                Base = "Battleaxe",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "Battleaxe" }, { Metal.Iron, "Battleaxe" }, { Metal.Silver, "BattleaxeCrystal" },
                    { Metal.BlackMetal, "BattleaxeBlackmetal" }, { Metal.Mistlands, "BattleaxeSkullSplittur" },
                    { Metal.Flametal, "BattleaxeSkullSplittur" }, { Metal.Embersteel, "BattleaxeSkullSplittur" }, { Metal.Gold, "BattleaxeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "AxeBerzerkrBlood" }, { Gem.Iolite, "AxeBerzerkrLightning" }, { Gem.Jade, "AxeBerzerkrNature" },
                },
                WithoutGem = "AxeBerzerkr",
            } },
            // Nor a sledge of bronze, silver, black metal or flametal.
            { WeaponType.Sledge, new GameWeapons {
                Base = "SledgeIron",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "SledgeIron" }, { Metal.Iron, "SledgeIron" }, { Metal.Silver, "SledgeIron" },
                    { Metal.BlackMetal, "SledgeDemolisher" }, { Metal.Mistlands, "SledgeDemolisher" },
                    { Metal.Flametal, "SledgeDemolisher" }, { Metal.Embersteel, "SledgeDemolisher" }, { Metal.Gold, "SledgeGold" },
                },
                WithGems = new Dictionary<Gem, string> {
                    { Gem.Bloodstone, "MaceEldnerBlood" }, { Gem.Iolite, "MaceEldnerLightning" }, { Gem.Jade, "MaceEldnerNature" },
                },
                WithoutGem = "MaceEldner",
                Combo = "Battleaxe",
            } },
            // Nor a buckler of silver, black metal or flametal: those block like its round shield of that metal.
            { WeaponType.Buckler, new GameWeapons {
                Base = "ShieldIronBuckler",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBronzeBuckler" }, { Metal.Iron, "ShieldIronBuckler" }, { Metal.Silver, "ShieldSilver" },
                    { Metal.BlackMetal, "ShieldBlackmetal" }, { Metal.Mistlands, "ShieldCarapaceBuckler" },
                    { Metal.Flametal, "ShieldFlametal" }, { Metal.Embersteel, "ShieldFlametal" }, { Metal.Gold, "ShieldGoldBuckler" },
                },
            } },
            // Nor a round shield of bronze.
            { WeaponType.RoundShield, new GameWeapons {
                Base = "ShieldBanded",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBronzeBuckler" }, { Metal.Iron, "ShieldBanded" }, { Metal.Silver, "ShieldSilver" },
                    { Metal.BlackMetal, "ShieldBlackmetal" }, { Metal.Mistlands, "ShieldCarapace" },
                    { Metal.Flametal, "ShieldFlametal" }, { Metal.Embersteel, "ShieldFlametal" }, { Metal.Gold, "ShieldGold" },
                },
            } },
            // Nor a kite shield but the Serpentscale, so the others are its tower shields.
            { WeaponType.KiteShield, new GameWeapons {
                Base = "ShieldSerpentscale",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBoneTower" }, { Metal.Iron, "ShieldIronTower" }, { Metal.Silver, "ShieldSerpentscale" },
                    { Metal.BlackMetal, "ShieldBlackmetalTower" }, { Metal.Mistlands, "ShieldBlackmetalTower" },
                    { Metal.Flametal, "ShieldFlametalTower" }, { Metal.Embersteel, "ShieldFlametalTower" }, { Metal.Gold, "ShieldGoldTower" },
                },
            } },
            // Nor a tower shield of silver or the Mistlands, and its bronze one is of bone.
            { WeaponType.TowerShield, new GameWeapons {
                Base = "ShieldIronTower",
                Tiers = new Dictionary<Metal, string> {
                    { Metal.Bronze, "ShieldBoneTower" }, { Metal.Iron, "ShieldIronTower" }, { Metal.Silver, "ShieldIronTower" },
                    { Metal.BlackMetal, "ShieldBlackmetalTower" }, { Metal.Mistlands, "ShieldBlackmetalTower" },
                    { Metal.Flametal, "ShieldFlametalTower" }, { Metal.Embersteel, "ShieldFlametalTower" }, { Metal.Gold, "ShieldGoldTower" },
                },
            } },
            { WeaponType.Shortbow, Bows() },
            { WeaponType.Longbow, Bows() },
            { WeaponType.Greatbow, Bows() },
            { WeaponType.LightCrossbow, Crossbows() },
            { WeaponType.Crossbow, Crossbows() },
            { WeaponType.HeavyCrossbow, Crossbows() },
        };

        // Every size of bow shoots as the game's bow of its tier, with the gems of its Ashlands bow. The game has no bow of black
        // metal; that tier takes Valheim Armory's.
        private static GameWeapons Bows() => new GameWeapons {
            Base = "BowHuntsman",
            Tiers = new Dictionary<Metal, string> {
                { Metal.Bronze, "BowFineWood" }, { Metal.Iron, "BowHuntsman" }, { Metal.Silver, "BowDraugrFang" },
                { Metal.BlackMetal, "VABlackmetal_bow" }, { Metal.Mistlands, "BowSpineSnap" },
                { Metal.Flametal, "BowAshlands" }, { Metal.Embersteel, "BowAshlands" }, { Metal.Gold, "BowGold" },
            },
            WithGems = new Dictionary<Gem, string> {
                { Gem.Bloodstone, "BowAshlandsBlood" }, { Gem.Iolite, "BowAshlandsStorm" }, { Gem.Jade, "BowAshlandsRoot" },
            },
            WithoutGem = "BowAshlands",
        };

        // The game's crossbows start in the Mistlands; Valheim Armory's fill the tiers before.
        private static GameWeapons Crossbows() => new GameWeapons {
            Base = "CrossbowArbalest",
            Tiers = new Dictionary<Metal, string> {
                { Metal.Bronze, "VACrossbowBronze" }, { Metal.Iron, "VACrossbowIron" }, { Metal.Silver, "VACrossbowSilver" },
                { Metal.BlackMetal, "VACrossbowBlackmetal" }, { Metal.Mistlands, "CrossbowArbalest" },
                { Metal.Flametal, "CrossbowRipper" }, { Metal.Embersteel, "CrossbowRipper" }, { Metal.Gold, "CrossbowGold" },
            },
            WithGems = new Dictionary<Gem, string> {
                { Gem.Bloodstone, "CrossbowRipperBlood" }, { Gem.Iolite, "CrossbowRipperLightning" }, { Gem.Jade, "CrossbowRipperNature" },
            },
            WithoutGem = "CrossbowRipper",
        };

        private static readonly Dictionary<(WeaponType, Metal), GameObject> prefabs = new Dictionary<(WeaponType, Metal), GameObject>();
        private static readonly Dictionary<string, WeaponBuild> plain = new Dictionary<string, WeaponBuild>();

        internal static bool Ready => prefabs.Count > 0;

        internal static GameObject Prefab(WeaponType type, Metal tier) => prefabs[(type, tier)];
        internal static GameObject Prefab(WeaponBuild build) => prefabs[(build.Type, build.Lead.Metal)];

        internal static GameWeapons Vanilla(WeaponType type) => game[type];

        internal static ItemDrop.ItemData.SharedData SharedOf(string prefab) {
            return PrefabManager.Instance.GetPrefab(prefab).GetComponent<ItemDrop>().m_itemData.m_shared;
        }

        internal static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        private static void Create() {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            if (PartModels.Load() == false) { return; }

            foreach (WeaponType type in PartCatalog.Types) {
                foreach (Metal metal in PartCatalog.Metals) {
                    WeaponBuild build = WeaponBuild.Default(type, metal);
                    GameObject prefab = PrefabManager.Instance.CreateClonedPrefab($"VAE_{type}{metal}", game[type].Base);
                    Transform attach = prefab.transform.Find("attach");
                    // The game's crossbows hold their bolt's model inside the loaded one, so it may already be gone with it.
                    foreach (MeshRenderer vanilla in attach.GetComponentsInChildren<MeshRenderer>(true).ToArray()) {
                        if (vanilla != null) { Object.DestroyImmediate(vanilla.gameObject); }
                    }
                    // The game's painted shields set their paint on every renderer below them, which would wipe out ours.
                    foreach (ItemStyle style in prefab.GetComponentsInChildren<ItemStyle>(true)) { Object.DestroyImmediate(style); }
                    // The game's crossbows swap between the loaded and empty models just removed; CrossbowLoad shows ours.
                    foreach (WeaponLoadState load in prefab.GetComponentsInChildren<WeaponLoadState>(true)) { Object.DestroyImmediate(load); }
                    WeaponAssembler.AddTo(attach, build);
                    if (type == WeaponType.Spear) {
                        // The game's point out of the lower side of the fist and are turned round for the ground. Ours point forward.
                        attach.localRotation = Quaternion.identity;
                        ThrownSpear.Create(metal, SharedOf(game[type].Tiers[metal]).m_secondaryAttack.m_attackProjectile, attach);
                    }
                    // So that it lies on the ground as the game's own does.
                    attach.localRotation *= EquippedBuilds.Resting(type);
                    prefabs[(type, metal)] = prefab;
                    plain[prefab.name] = build;
                }
            }
            // After every prefab exists: compiling a weapon needs the prefab of its tier.
            foreach (WeaponBuild build in plain.Values) {
                GameObject prefab = Prefab(build);
                ItemDrop drop = prefab.GetComponent<ItemDrop>();
                drop.m_itemData.m_dropPrefab = prefab;
                drop.m_itemData.m_shared = WeaponCompiler.Get(build).Shared;
                ItemManager.Instance.AddItem(new CustomItem(prefab, fixReference: false));
            }
        }

        internal static bool IsOurs(GameObject prefab) => prefab != null && plain.ContainsKey(prefab.name);

        internal static bool TryGetBuild(ItemDrop.ItemData item, out WeaponBuild build) {
            build = default;
            if (item == null) { return false; }
            if (item.m_customData != null && item.m_customData.TryGetValue(WeaponBuild.DataKey, out string text) && WeaponBuild.TryParse(text, out build)) {
                return true;
            }
            return item.m_dropPrefab != null && plain.TryGetValue(item.m_dropPrefab.name, out build);
        }

        // Gives an item the stats, name and icon of its build. Loading an item makes it from its prefab, so this runs
        // again after every load.
        internal static void Refresh(ItemDrop.ItemData item) {
            if (Ready && TryGetBuild(item, out WeaponBuild build)) {
                item.m_shared = WeaponCompiler.Get(build).Shared;
            }
        }

        internal static void SetBuild(ItemDrop.ItemData item, WeaponBuild build) {
            item.m_customData[WeaponBuild.DataKey] = build.ToText();
            item.m_dropPrefab = Prefab(build);
            item.m_shared = WeaponCompiler.Get(build).Shared;
        }

        internal static ItemDrop.ItemData Make(WeaponBuild build, int quality, long crafterID, string crafterName) {
            ItemDrop.ItemData item = Prefab(build).GetComponent<ItemDrop>().m_itemData.Clone();
            SetBuild(item, build);
            item.m_quality = quality;
            item.m_worldLevel = Game.m_worldLevel;
            item.m_crafterID = crafterID;
            item.m_crafterName = crafterName;
            item.m_durability = item.GetMaxDurability();
            return item;
        }
    }
}
