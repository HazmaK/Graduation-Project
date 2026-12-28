using UnityEngine;

namespace RetroFPS.UI.Menu
{
    /// <summary>Swappable sprite and cursor skin catalog for PURGATOR menus, HUD, and tarot cards.</summary>
    [CreateAssetMenu(fileName = "UiSkinCatalog", menuName = "RetroFPS/UI/Skin Catalog")]
    public sealed class UiSkinCatalog : ScriptableObject
    {
        [Header("Panels")]
        [SerializeField] private Sprite panelOrnateGold;
        [SerializeField] private Sprite panelOrnateIron;
        [SerializeField] private Sprite panelOrnateClasp;
        [SerializeField] private Sprite panelDialog;
        [SerializeField] private Sprite panelCompact;
        [SerializeField] private Sprite panelHudPlate;
        [SerializeField] private Sprite panelSubCard;
        [SerializeField] private Sprite frameCornerAccent;
        [SerializeField] private Sprite detailOrnament;

        [Header("Buttons")]
        [SerializeField] private Sprite buttonPrimaryIdle;
        [SerializeField] private Sprite buttonPrimaryHover;
        [SerializeField] private Sprite buttonPrimaryPressed;
        [SerializeField] private Sprite buttonSecondaryIdle;
        [SerializeField] private Sprite buttonSecondaryHover;
        [SerializeField] private Sprite buttonSecondaryPressed;
        [SerializeField] private Sprite buttonTabIdle;
        [SerializeField] private Sprite buttonTabHover;
        [SerializeField] private Sprite buttonTabActive;

        [Header("Titles & Banners")]
        [SerializeField] private Sprite titleBarDark;
        [SerializeField] private Sprite titleBarCrimson;
        [SerializeField] private Sprite bannerTapestry;
        [SerializeField] private Sprite bannerCrest;

        [Header("Bars & Controls")]
        [SerializeField] private Sprite healthBarFrame;
        [SerializeField] private Sprite bossBarFrame;
        [SerializeField] private Sprite slideTrack;
        [SerializeField] private Sprite slideTrackHeavy;
        [SerializeField] private Sprite barFillRed;
        [SerializeField] private Sprite barFillRedBuffer;
        [SerializeField] private Sprite barFillGold;
        [SerializeField] private Sprite barFillBlue;
        [SerializeField] private Sprite barFillGreen;
        [SerializeField] private Sprite barFillSilver;
        [SerializeField] private Sprite sliderHandle;
        [SerializeField] private Sprite switchOff;
        [SerializeField] private Sprite switchOn;

        [Header("Gems & Slots")]
        [SerializeField] private Sprite gemDiamondEmpty;
        [SerializeField] private Sprite gemDiamondRed;
        [SerializeField] private Sprite gemDiamondGold;
        [SerializeField] private Sprite gemDiamondBlue;
        [SerializeField] private Sprite gemDiamondPurple;
        [SerializeField] private Sprite gemDiamondGreen;
        [SerializeField] private Sprite gemOctagonRed;
        [SerializeField] private Sprite gemSquareGold;
        [SerializeField] private Sprite slotBronze;
        [SerializeField] private Sprite slotIronRiveted;
        [SerializeField] private Sprite slotCopperAccent;

        [Header("Tarot Cards")]
        [SerializeField] private Sprite[] cardBackFrames;
        [SerializeField] private Sprite[] cardBlankRed;
        [SerializeField] private Sprite[] cardBlankBlue;
        [SerializeField] private Sprite[] cardBlankYellow;
        [SerializeField] private Sprite[] cardBlankPurple;
        [SerializeField] private Sprite[] cardIllustrations;

        [Header("Codex Book")]
        [SerializeField] private Sprite[] bookPages;
        [SerializeField] private Sprite bookChapterOn;
        [SerializeField] private Sprite bookChapterOff;
        [SerializeField] private Sprite iconCodexBook;

        [Header("Icons")]
        [SerializeField] private Sprite iconArrowLeft;
        [SerializeField] private Sprite iconArrowRight;
        [SerializeField] private Sprite iconClose;
        [SerializeField] private Sprite iconCheck;
        [SerializeField] private Sprite iconAudioOn;
        [SerializeField] private Sprite iconWeaponCrossbow;
        [SerializeField] private Sprite iconWeaponShotgun;
        [SerializeField] private Sprite iconWeaponBlade;
        [SerializeField] private Sprite iconBoneKey;
        [SerializeField] private Sprite iconSkull;
        [SerializeField] private Sprite iconParryShield;
        [SerializeField] private Sprite iconRelicDefault;
        [SerializeField] private Sprite iconHourglass;
        [SerializeField] private Sprite victoryStar;
        [SerializeField] private Sprite[] skillIconsGold;
        [SerializeField] private Sprite[] skillIconsRed;
        [SerializeField] private Sprite[] skillIconsSilver;

        [Header("Cursor")]
        [SerializeField] private Texture2D cursorIdle;
        [SerializeField] private Texture2D cursorPressed;
        [SerializeField] private Vector2 cursorHotspot = new Vector2(2f, 2f);

        /// <summary>Gets the ornate gold-trimmed panel sprite.</summary>
        public Sprite PanelOrnateGold => panelOrnateGold;
        /// <summary>Gets the ornate iron-trimmed panel sprite.</summary>
        public Sprite PanelOrnateIron => panelOrnateIron;
        /// <summary>Gets the ornate clasped panel sprite.</summary>
        public Sprite PanelOrnateClasp => panelOrnateClasp;
        /// <summary>Gets the modal dialog panel sprite.</summary>
        public Sprite PanelDialog => panelDialog;
        /// <summary>Gets the compact panel sprite.</summary>
        public Sprite PanelCompact => panelCompact;
        /// <summary>Gets the HUD plate background sprite.</summary>
        public Sprite PanelHudPlate => panelHudPlate;
        /// <summary>Gets the sub-card panel sprite.</summary>
        public Sprite PanelSubCard => panelSubCard;
        /// <summary>Gets the decorative corner frame accent sprite.</summary>
        public Sprite FrameCornerAccent => frameCornerAccent;
        /// <summary>Gets the small filigree detail ornament sprite.</summary>
        public Sprite DetailOrnament => detailOrnament;

        /// <summary>Gets the primary button idle sprite.</summary>
        public Sprite ButtonPrimaryIdle => buttonPrimaryIdle;
        /// <summary>Gets the primary button hover sprite.</summary>
        public Sprite ButtonPrimaryHover => buttonPrimaryHover;
        /// <summary>Gets the primary button pressed sprite.</summary>
        public Sprite ButtonPrimaryPressed => buttonPrimaryPressed;
        /// <summary>Gets the secondary button idle sprite.</summary>
        public Sprite ButtonSecondaryIdle => buttonSecondaryIdle;
        /// <summary>Gets the secondary button hover sprite.</summary>
        public Sprite ButtonSecondaryHover => buttonSecondaryHover;
        /// <summary>Gets the secondary button pressed sprite.</summary>
        public Sprite ButtonSecondaryPressed => buttonSecondaryPressed;
        /// <summary>Gets the tab button idle sprite.</summary>
        public Sprite ButtonTabIdle => buttonTabIdle;
        /// <summary>Gets the tab button hover sprite.</summary>
        public Sprite ButtonTabHover => buttonTabHover;
        /// <summary>Gets the tab button active/pressed sprite.</summary>
        public Sprite ButtonTabActive => buttonTabActive;

        /// <summary>Gets the dark header title bar sprite.</summary>
        public Sprite TitleBarDark => titleBarDark;
        /// <summary>Gets the crimson header title bar sprite.</summary>
        public Sprite TitleBarCrimson => titleBarCrimson;
        /// <summary>Gets the hanging tapestry banner sprite.</summary>
        public Sprite BannerTapestry => bannerTapestry;
        /// <summary>Gets the crested banner panel sprite.</summary>
        public Sprite BannerCrest => bannerCrest;

        /// <summary>Gets the player health bar frame overlay sprite.</summary>
        public Sprite HealthBarFrame => healthBarFrame;
        /// <summary>Gets the boss health bar frame overlay sprite.</summary>
        public Sprite BossBarFrame => bossBarFrame;
        /// <summary>Gets the standard slide bar track sprite.</summary>
        public Sprite SlideTrack => slideTrack;
        /// <summary>Gets the heavy slide bar track sprite.</summary>
        public Sprite SlideTrackHeavy => slideTrackHeavy;
        /// <summary>Gets the crimson resource bar fill sprite.</summary>
        public Sprite BarFillRed => barFillRed;
        /// <summary>Gets the trailing damage buffer bar fill sprite.</summary>
        public Sprite BarFillRedBuffer => barFillRedBuffer;
        /// <summary>Gets the gold bar fill sprite.</summary>
        public Sprite BarFillGold => barFillGold;
        /// <summary>Gets the blue bar fill sprite.</summary>
        public Sprite BarFillBlue => barFillBlue;
        /// <summary>Gets the green bar fill sprite.</summary>
        public Sprite BarFillGreen => barFillGreen;
        /// <summary>Gets the silver bar fill sprite.</summary>
        public Sprite BarFillSilver => barFillSilver;
        /// <summary>Gets the slider handle sprite.</summary>
        public Sprite SliderHandle => sliderHandle;
        /// <summary>Gets the toggle switch off sprite.</summary>
        public Sprite SwitchOff => switchOff;
        /// <summary>Gets the toggle switch on sprite.</summary>
        public Sprite SwitchOn => switchOn;

        /// <summary>Gets the empty diamond gem socket sprite.</summary>
        public Sprite GemDiamondEmpty => gemDiamondEmpty;
        /// <summary>Gets the red diamond gem sprite.</summary>
        public Sprite GemDiamondRed => gemDiamondRed;
        /// <summary>Gets the gold diamond gem sprite.</summary>
        public Sprite GemDiamondGold => gemDiamondGold;
        /// <summary>Gets the blue diamond gem sprite.</summary>
        public Sprite GemDiamondBlue => gemDiamondBlue;
        /// <summary>Gets the purple diamond gem sprite.</summary>
        public Sprite GemDiamondPurple => gemDiamondPurple;
        /// <summary>Gets the green diamond gem sprite.</summary>
        public Sprite GemDiamondGreen => gemDiamondGreen;
        /// <summary>Gets the red octagon gem sprite.</summary>
        public Sprite GemOctagonRed => gemOctagonRed;
        /// <summary>Gets the gold square gem sprite.</summary>
        public Sprite GemSquareGold => gemSquareGold;
        /// <summary>Gets the bronze item slot frame sprite.</summary>
        public Sprite SlotBronze => slotBronze;
        /// <summary>Gets the riveted iron item slot frame sprite.</summary>
        public Sprite SlotIronRiveted => slotIronRiveted;
        /// <summary>Gets the copper-accented item slot frame sprite.</summary>
        public Sprite SlotCopperAccent => slotCopperAccent;

        /// <summary>Gets the card back flip animation frames.</summary>
        public Sprite[] CardBackFrames => cardBackFrames;
        /// <summary>Gets the red blank card flip animation frames.</summary>
        public Sprite[] CardBlankRed => cardBlankRed;
        /// <summary>Gets the blue blank card flip animation frames.</summary>
        public Sprite[] CardBlankBlue => cardBlankBlue;
        /// <summary>Gets the yellow blank card flip animation frames.</summary>
        public Sprite[] CardBlankYellow => cardBlankYellow;
        /// <summary>Gets the purple blank card flip animation frames.</summary>
        public Sprite[] CardBlankPurple => cardBlankPurple;
        /// <summary>Gets the tarot card illustration sprites.</summary>
        public Sprite[] CardIllustrations => cardIllustrations;

        /// <summary>Gets the 4-frame open codex book page-flip animation sprites.</summary>
        public Sprite[] BookPages => bookPages;
        /// <summary>Gets the active chapter bookmark tab sprite for the codex book.</summary>
        public Sprite BookChapterOn => bookChapterOn;
        /// <summary>Gets the inactive chapter bookmark tab sprite for the codex book.</summary>
        public Sprite BookChapterOff => bookChapterOff;
        /// <summary>Gets the crimson grimoire icon sprite used to open the card codex.</summary>
        public Sprite IconCodexBook => iconCodexBook;

        /// <summary>Gets the left arrow menu icon sprite.</summary>
        public Sprite IconArrowLeft => iconArrowLeft;
        /// <summary>Gets the right arrow menu icon sprite.</summary>
        public Sprite IconArrowRight => iconArrowRight;
        /// <summary>Gets the close menu icon sprite.</summary>
        public Sprite IconClose => iconClose;
        /// <summary>Gets the checkmark menu icon sprite.</summary>
        public Sprite IconCheck => iconCheck;
        /// <summary>Gets the audio-on menu icon sprite.</summary>
        public Sprite IconAudioOn => iconAudioOn;
        /// <summary>Gets the crossbow weapon icon sprite.</summary>
        public Sprite IconWeaponCrossbow => iconWeaponCrossbow;
        /// <summary>Gets the shotgun weapon icon sprite.</summary>
        public Sprite IconWeaponShotgun => iconWeaponShotgun;
        /// <summary>Gets the blade weapon icon sprite.</summary>
        public Sprite IconWeaponBlade => iconWeaponBlade;
        /// <summary>Gets the bone key icon sprite.</summary>
        public Sprite IconBoneKey => iconBoneKey;
        /// <summary>Gets the skull icon sprite.</summary>
        public Sprite IconSkull => iconSkull;
        /// <summary>Gets the parry shield icon sprite.</summary>
        public Sprite IconParryShield => iconParryShield;
        /// <summary>Gets the default relic icon sprite.</summary>
        public Sprite IconRelicDefault => iconRelicDefault;
        /// <summary>Gets the hourglass icon sprite.</summary>
        public Sprite IconHourglass => iconHourglass;
        /// <summary>Gets the victory star icon sprite.</summary>
        public Sprite VictoryStar => victoryStar;
        /// <summary>Gets the gold-framed skill icon sprites.</summary>
        public Sprite[] SkillIconsGold => skillIconsGold;
        /// <summary>Gets the red-framed skill icon sprites.</summary>
        public Sprite[] SkillIconsRed => skillIconsRed;
        /// <summary>Gets the silver-framed skill icon sprites.</summary>
        public Sprite[] SkillIconsSilver => skillIconsSilver;

        /// <summary>Gets the idle cursor texture.</summary>
        public Texture2D CursorIdle => cursorIdle;
        /// <summary>Gets the pressed cursor texture.</summary>
        public Texture2D CursorPressed => cursorPressed;
        /// <summary>Gets the cursor hotspot offset in pixels.</summary>
        public Vector2 CursorHotspot => cursorHotspot;

        /// <summary>Returns the final settled face frame for the requested card archetype (0=Red, 1=Blue, 2=Yellow, 3=Purple), or null.</summary>
        public Sprite GetCardFace(int archetypeIndex)
        {
            Sprite[] frames = GetCardFlipFrames(archetypeIndex);
            if (frames == null || frames.Length == 0) return null;
            return frames[frames.Length - 1];
        }

        /// <summary>Returns the 4-frame flip sequence for the requested card archetype (0=Red, 1=Blue, 2=Yellow, 3=Purple), or null.</summary>
        public Sprite[] GetCardFlipFrames(int archetypeIndex)
        {
            switch (archetypeIndex)
            {
                case 0: return cardBlankRed;
                case 1: return cardBlankBlue;
                case 2: return cardBlankYellow;
                case 3: return cardBlankPurple;
                default: return null;
            }
        }

        /// <summary>Returns a card illustration wrapped into <see cref="CardIllustrations"/> via modulo indexing, or null.</summary>
        public Sprite GetCardIllustration(int index)
        {
            if (cardIllustrations == null || cardIllustrations.Length == 0) return null;
            int length = cardIllustrations.Length;
            int wrapped = ((index % length) + length) % length;
            return cardIllustrations[wrapped];
        }

        /// <summary>Returns the diamond gem matching the requested archetype (0=Red, 1=Blue, 2=Gold, 3=Purple), or null.</summary>
        public Sprite GetArchetypeGem(int archetypeIndex)
        {
            switch (archetypeIndex)
            {
                case 0: return gemDiamondRed;
                case 1: return gemDiamondBlue;
                case 2: return gemDiamondGold;
                case 3: return gemDiamondPurple;
                default: return null;
            }
        }

        /// <summary>Returns a skill icon for the palette (0=Gold, 1=Red, 2=Silver) wrapped via modulo indexing, or null.</summary>
        public Sprite GetSkillIcon(int paletteIndex, int iconIndex)
        {
            Sprite[] pool;
            switch (paletteIndex)
            {
                case 0:
                    pool = skillIconsGold;
                    break;
                case 1:
                    pool = skillIconsRed;
                    break;
                case 2:
                    pool = skillIconsSilver;
                    break;
                default:
                    return null;
            }

            if (pool == null || pool.Length == 0) return null;
            int length = pool.Length;
            int wrapped = ((iconIndex % length) + length) % length;
            return pool[wrapped];
        }

        /// <summary>Returns true when the core menu and HUD skin sprites are all assigned.</summary>
        public bool HasCoreSprites()
        {
            return panelOrnateGold != null
                && panelHudPlate != null
                && buttonPrimaryIdle != null
                && barFillRed != null
                && gemDiamondRed != null;
        }
    }
}
