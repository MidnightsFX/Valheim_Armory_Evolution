using UnityEngine;
using ValheimArmoryEvolution.modules.Combat;
using ValheimArmoryEvolution.modules.Weapons;

namespace ValheimArmoryEvolution.modules.Visuals {

    // Held as a relic is, and lit in the color of its element.
    internal sealed class FocusAssembler : RelicAssembler {
        [SerializeField] private Light shine;

        internal Element? Element { get; private set; }

        protected override void Build(WeaponDefinition weapon) {
            base.Build(weapon);
            shine = new GameObject("shine").AddComponent<Light>();
            shine.transform.SetParent(Heart, false);
            (shine.range, shine.intensity, shine.shadows) = (2.5f, 1.2f, LightShadows.None);
        }

        protected override void Join(WeaponBuild build, PartModel[] models, bool carried, bool bare, bool leftHand) {
            Place(models, "focus");
            Element = Foci.ElementOf(((FocusWeapon)build.Definition).HeadOf(build.Lead.Style));
            shine.color = Spells.ColorOf(Element.Value);
        }
    }
}
