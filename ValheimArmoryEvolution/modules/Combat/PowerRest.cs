using Jotunn.Entities;
using Jotunn.Managers;
using System;
using UnityEngine;

namespace ValheimArmoryEvolution.modules.Combat {

    // The wait until a relic or a focus can be used again, shown among its holder's status effects. Each head has its own.
    internal static class PowerRest {
        // What Blood Magic and Elemental Magic save at full skill, as they do of the game's own magic.
        internal const float SkillSaves = 0.33f;

        // No relic's head has the name of a focus's.
        private static string NameOf(Enum head) => $"VAE_Rest{head}";

        internal static void Create(Type heads) {
            foreach (Enum head in Enum.GetValues(heads)) {
                StatusEffect rest = ScriptableObject.CreateInstance<StatusEffect>();
                rest.name = NameOf(head);
                ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(rest, fixReference: false));
            }
        }

        internal static bool IsOn(Player player, Enum head) => player.GetSEMan().HaveStatusEffect(NameOf(head).GetStableHashCode());

        internal static void Begin(Player player, Enum head, float seconds, ItemDrop.ItemData item) {
            StatusEffect rest = player.GetSEMan().AddStatusEffect(NameOf(head).GetStableHashCode());
            if (rest != null) { (rest.m_ttl, rest.m_name, rest.m_icon) = (seconds, item.m_shared.m_name, item.GetIcon()); }
        }
    }
}
