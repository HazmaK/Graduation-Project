using RetroFPS.Relics;

namespace RetroFPS.Tutorial
{
    /// <summary>Profile bits and language-independent localization keys for discovery hints.</summary>
    public static class TutorialHintCatalog
    {
        /// <summary>Number of persisted hints.</summary>
        public const int Count = 13;
        /// <summary>Bits recognized by this version.</summary>
        public const int AllValidMask = (1 << Count) - 1;

        /// <summary>Checks whether the ID has a profile bit.</summary>
        public static bool IsValid(TutorialHintId id) => (uint)id < Count;

        /// <summary>Returns the profile bit or zero for an unknown hint.</summary>
        public static int GetBit(TutorialHintId id) => IsValid(id) ? 1 << (int)id : 0;

        /// <summary>Maps an equipped Active Relic to its dedicated discovery hint.</summary>
        public static bool TryGetForRelic(ActiveRelicId relicId, out TutorialHintId hintId)
        {
            switch (relicId)
            {
                case ActiveRelicId.BellOfPenance: hintId = TutorialHintId.RelicBellOfPenance; return true;
                case ActiveRelicId.BloodChalice: hintId = TutorialHintId.RelicBloodChalice; return true;
                case ActiveRelicId.CinderFlask: hintId = TutorialHintId.RelicCinderFlask; return true;
                case ActiveRelicId.PurgatoryMirror: hintId = TutorialHintId.RelicPurgatoryMirror; return true;
                case ActiveRelicId.BoneMagnet: hintId = TutorialHintId.RelicBoneMagnet; return true;
                default: hintId = default; return false;
            }
        }

        /// <summary>Returns the title key or an empty string for an unknown hint.</summary>
        public static string GetTitleKey(TutorialHintId id) => id switch
        {
            TutorialHintId.KefaretAltar => "hud.hint.kefaret_altar.title",
            TutorialHintId.CurseBlessingCards => "hud.hint.curse_cards.title",
            TutorialHintId.OathFork => "hud.hint.oath_fork.title",
            TutorialHintId.ActiveRelic => "hud.hint.active_relic.title",
            TutorialHintId.BoneKeyAndReliquary => "hud.hint.bone_key.title",
            TutorialHintId.PurificationShrine => "hud.hint.purification_shrine.title",
            TutorialHintId.ArafSecondChance => "hud.hint.araf_second_chance.title",
            TutorialHintId.RelicBellOfPenance => "hud.hint.relic.bell_of_penance.title",
            TutorialHintId.RelicBloodChalice => "hud.hint.relic.blood_chalice.title",
            TutorialHintId.RelicCinderFlask => "hud.hint.relic.cinder_flask.title",
            TutorialHintId.RelicPurgatoryMirror => "hud.hint.relic.purgatory_mirror.title",
            TutorialHintId.RelicBoneMagnet => "hud.hint.relic.bone_magnet.title",
            TutorialHintId.CardCodex => "hud.hint.card_codex.title",
            _ => string.Empty
        };

        /// <summary>Returns the body key or an empty string for an unknown hint.</summary>
        public static string GetBodyKey(TutorialHintId id) => id switch
        {
            TutorialHintId.KefaretAltar => "hud.hint.kefaret_altar.body",
            TutorialHintId.CurseBlessingCards => "hud.hint.curse_cards.body",
            TutorialHintId.OathFork => "hud.hint.oath_fork.body",
            TutorialHintId.ActiveRelic => "hud.hint.active_relic.body",
            TutorialHintId.BoneKeyAndReliquary => "hud.hint.bone_key.body",
            TutorialHintId.PurificationShrine => "hud.hint.purification_shrine.body",
            TutorialHintId.ArafSecondChance => "hud.hint.araf_second_chance.body",
            TutorialHintId.RelicBellOfPenance => "hud.hint.relic.bell_of_penance.body",
            TutorialHintId.RelicBloodChalice => "hud.hint.relic.blood_chalice.body",
            TutorialHintId.RelicCinderFlask => "hud.hint.relic.cinder_flask.body",
            TutorialHintId.RelicPurgatoryMirror => "hud.hint.relic.purgatory_mirror.body",
            TutorialHintId.RelicBoneMagnet => "hud.hint.relic.bone_magnet.body",
            TutorialHintId.CardCodex => "hud.hint.card_codex.body",
            _ => string.Empty
        };
    }
}
