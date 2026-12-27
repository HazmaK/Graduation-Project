namespace RetroFPS.Tutorial
{
    /// <summary>Profile bits and language-independent localization keys for discovery hints.</summary>
    public static class TutorialHintCatalog
    {
        /// <summary>Number of persisted hints.</summary>
        public const int Count = 7;
        /// <summary>Bits recognized by this version.</summary>
        public const int AllValidMask = (1 << Count) - 1;

        /// <summary>Checks whether the ID has a profile bit.</summary>
        public static bool IsValid(TutorialHintId id) => (uint)id < Count;

        /// <summary>Returns the profile bit or zero for an unknown hint.</summary>
        public static int GetBit(TutorialHintId id) => IsValid(id) ? 1 << (int)id : 0;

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
            _ => string.Empty
        };
    }
}
