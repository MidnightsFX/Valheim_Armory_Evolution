namespace ValheimArmoryEvolution.modules.Weapons {

    // A shield keeps everything else of the game's shield of its shape and tier: its bash, sounds and adrenaline.
    internal static class ShieldCompiler {
        internal static void Fill(WeaponDraft draft, ShieldWeapon shield) {
            FaceStats face = shield.Face.StatsOf(draft.Build);
            RimStats rim = shield.Rim.StatsOf(draft.Build);
            draft.Shared.m_weight += face.Weight;
            draft.SetBlock(face.Block, face.BlockPerLevel, face.Deflection, face.DeflectionPerLevel, face.Parry);
            draft.SetDurability(rim.Durability, rim.DurabilityPerLevel);
        }
    }
}
