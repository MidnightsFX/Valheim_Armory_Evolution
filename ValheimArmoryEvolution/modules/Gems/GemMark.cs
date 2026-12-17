using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using UnityEngine;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Gems {

    // The status effect an ancient gemstone puts on whatever its weapon hits. The game adds it on the machine that runs
    // the target and renews it with every further hit: first SetLevel, then SetAttacker. It also shows the registered
    // original in tooltips, so anything kept per target starts in Setup, which only copies reach.
    internal abstract class GemMark : StatusEffect {
        // The last one to hit the target with this gem. Gone once they are too far away.
        protected Character Marker { get; private set; }

        // What a weapon with this gem adds where it lands, and when it is drawn.
        internal EffectList HitEffect { get; set; }
        internal EffectList DrawEffect { get; set; }

        protected MarkLook Look { get; private set; }

        protected abstract float Duration { get; }

        public override void Setup(Character character) {
            m_ttl = Duration;
            base.Setup(character);
            Look = m_startEffectInstances[0].GetComponent<MarkLook>();
            Look.Wear(character);
        }

        public override void SetAttacker(Character attacker) => Marker = attacker;

        protected static string Percent(float share) => $"{share * 100f:0.#}%";
    }

    internal static class GemMarks {
        private static readonly Dictionary<Gem, GemMark> marks = new Dictionary<Gem, GemMark>();

        // Null for a gem that marks nothing.
        internal static GemMark Of(Gem gem) => marks.TryGetValue(gem, out GemMark mark) ? mark : null;

        internal static void Register() {
            Add<DarkMist>(Gem.AncientBlack);
            Add<Siphon>(Gem.AncientGreen);
            Add<Sunder>(Gem.AncientOrange);
            Add<GravityMark>(Gem.AncientPurple);
            PrefabManager.OnVanillaPrefabsAvailable += AddLooks;
        }

        private static void Add<T>(Gem gem) where T : GemMark {
            T mark = ScriptableObject.CreateInstance<T>();
            mark.name = "VAE_" + typeof(T).Name;
            mark.m_name = "$vae_" + typeof(T).Name.ToLowerInvariant();
            marks[gem] = mark;
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(mark, fixReference: false));
        }

        private static void AddLooks() {
            PrefabManager.OnVanillaPrefabsAvailable -= AddLooks;
            foreach (KeyValuePair<Gem, GemMark> entry in marks) {
                entry.Value.m_icon = WeaponItems.SharedOf(WeaponSettings.Stats(entry.Key).Item).m_icons[0];
            }
            MarkLooks.Add();
        }
    }
}
