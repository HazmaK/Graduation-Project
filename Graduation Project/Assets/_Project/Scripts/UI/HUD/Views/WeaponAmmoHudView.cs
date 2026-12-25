using RetroFPS.Pause;
using RetroFPS.Combat;
using RetroFPS.Presentation;
using RetroFPS.UI.Menu;
using RetroFPS.Weapons;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Shows localized slot identity and the equipped resource; melee has no ammo controls.</summary>
    public sealed class WeaponAmmoHudView : MonoBehaviour
    {
        [SerializeField] private HudConfig config;
        [SerializeField] private HudTheme theme;
        [SerializeField] private StringTable strings;
        [SerializeField] private TMP_Text weaponName, slotText, currentText, warningText, meleeText;
        [SerializeField] private GameObject ammoGroup, warningChip;
        [SerializeField] private UnityEngine.UI.Image glyph, glyphOutline, fill, warningHighlight;
        [SerializeField] private UnityEngine.UI.Image[] slotBadges;
        [SerializeField] private Color slotActiveColor = new Color(0.95f, 0.72f, 0.29f, 1f);
        [SerializeField] private Color slotInactiveColor = new Color(0.32f, 0.28f, 0.27f, 0.75f);
        private readonly char[] digits = new char[256];
        private string[] names;
        private string empty, warning;
        private PlayerAmmoInventory inventory;
        private AmmoType ammoType;
        private int previousCurrent = -1, previousMaximum = -1;
        private int equippedSlot = -1;
        private bool low, reduceMotion, textDirty, usingSkinGlyph;
        private float pickupUntil;

        /// <summary>Caches names, warning text and TMP capacity before binding events.</summary>
        public void Initialize(PlayerAmmoInventory source)
        {
            inventory = source;
            if (names != null || strings == null) return;
            names = new string[3];
            RefreshLanguage(GameSettings.Current.Language);
            HudText.Prewarm(weaponName, names[0]); HudText.Prewarm(slotText);
            HudText.Prewarm(currentText); HudText.Prewarm(warningText, empty);
            textDirty = true;
        }

        /// <summary>Refreshes identity and ammo copy without equipping again or clearing a pickup flash.</summary>
        public void RefreshLanguage(LanguageSetting language)
        {
            if (names == null || strings == null) return;
            names[0] = strings.Get("hud.weapon.RepeaterArbalest", language);
            names[1] = strings.Get("hud.weapon.ExecutionerBlade", language);
            names[2] = strings.Get("hud.weapon.GothicShotgun", language);
            empty = strings.Get("hud.ammo.empty", language); warning = strings.Get("hud.symbol.warning", language);
            if ((uint)equippedSlot < names.Length && weaponName != null) weaponName.text = names[equippedSlot];
            textDirty = true;
            if (previousCurrent >= 0) AmmoChanged(ammoType, previousCurrent, previousMaximum);
        }

        /// <summary>Updates name, silhouette and type colour, then snapshots the correct inventory pool.</summary>
        public void SetWeapon(WeaponBase weapon)
        {
            if (theme == null || names == null) return;
            gameObject.SetActive(weapon != null);
            if (weapon == null) return;
            int slot = (int)weapon.Slot;
            equippedSlot = slot;
            pickupUntil = 0f;
            weaponName.text = slot >= 0 && slot < names.Length ? names[slot] : string.Empty;
            HudText.Template(slotText, "[{0}]", slot + 1, 0, digits);
            ammoType = weapon.RequiredAmmoType;
            bool melee = ammoType == AmmoType.None;
            ammoGroup.SetActive(!melee && inventory != null); meleeText.gameObject.SetActive(melee);
            UiSkinCatalog skin = theme.Skin;
            Sprite classicSprite = melee ? theme.WeaponBlade : ammoType == AmmoType.Bolts ? theme.WeaponBolt : theme.WeaponShell;
            Sprite skinSprite = skin != null ? (melee ? skin.IconWeaponBlade : ammoType == AmmoType.Bolts ? skin.IconWeaponCrossbow : skin.IconWeaponShotgun) : null;
            Sprite chosenSprite = skinSprite != null ? skinSprite : classicSprite;
            glyph.sprite = chosenSprite;
            usingSkinGlyph = skin != null && chosenSprite != null && chosenSprite != theme.WeaponBolt && chosenSprite != theme.WeaponShell && chosenSprite != theme.WeaponBlade;
            if (usingSkinGlyph)
            {
                glyph.color = Color.white;
                if (glyphOutline != null) glyphOutline.enabled = false;
            }
            else
            {
                if (glyphOutline != null)
                {
                    glyphOutline.sprite = chosenSprite;
                    glyphOutline.enabled = true;
                }
                glyph.color = GetRestoredGlyphColor();
            }
            if (fill != null)
            {
                if (skin != null)
                {
                    Sprite barSprite = ammoType == AmmoType.Bolts
                        ? (skin.BarFillBlue != null ? skin.BarFillBlue : theme.BarFill)
                        : (skin.BarFillGold != null ? skin.BarFillGold : theme.BarFill);
                    fill.sprite = barSprite;
                    bool usingSkinBar = barSprite != null && barSprite != theme.BarFill;
                    fill.color = usingSkinBar ? Color.white : (ammoType == AmmoType.Bolts ? theme.TypeBolts : theme.TypeShells);
                }
                else
                {
                    fill.color = melee ? theme.MenuTheme.Text : ammoType == AmmoType.Bolts ? theme.TypeBolts : theme.TypeShells;
                }
            }
            if (slotBadges != null)
            {
                for (int i = 0; i < slotBadges.Length; i++)
                {
                    if (slotBadges[i] != null)
                        slotBadges[i].color = i == slot ? slotActiveColor : slotInactiveColor;
                }
            }
            previousCurrent = previousMaximum = -1;
            if (inventory != null && !melee) AmmoChanged(ammoType, inventory.GetCurrentAmmo(ammoType), inventory.GetMaxAmmo(ammoType));
            else { low = false; warningChip.SetActive(false); }
        }

        /// <summary>Ignores the inactive ammo pool and writes only changed values.</summary>
        public void AmmoChanged(AmmoType type, int current, int maximum)
        {
            if (type != ammoType || type == AmmoType.None || config == null) return;
            if (!textDirty && previousCurrent == current && previousMaximum == maximum) return;
            textDirty = false;
            previousCurrent = current; previousMaximum = maximum;
            HudText.Template(currentText, "{0}<size=24> / {1}</size>", current, maximum, digits);
            fill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
            low = HudLowStateRules.IsLowAmmo(current, maximum, config.LowAmmoRatio);
            warningChip.SetActive(low);
            warningText.text = HudLowStateRules.IsEmptyAmmo(current, maximum) ? empty : warning;
        }

        /// <summary>Starts a short glyph highlight only for an actual pickup of the equipped resource.</summary>
        public void AmmoCollected(AmmoType type, int added)
        {
            if (type == ammoType && added > 0 && !reduceMotion) pickupUntil = GamePause.UnscaledTime + 0.15f;
        }

        /// <summary>Keeps warning backing opaque and makes its outline static under reduced motion.</summary>
        public void SetReduceMotion(bool value)
        {
            reduceMotion = value; pickupUntil = 0f;
            if (warningHighlight != null && theme != null) warningHighlight.color = theme.MenuTheme.Text;
            if (glyph != null && theme != null)
                glyph.color = GetRestoredGlyphColor();
        }

        private void Update()
        {
            if (theme == null || config == null) return;
            if (warningHighlight != null && low && !reduceMotion)
            {
                Color color = theme.MenuTheme.Text;
                color.a = 0.775f + 0.225f * Mathf.Cos(GamePause.UnscaledTime * Mathf.PI * 2f * config.LowPulseHz);
                warningHighlight.color = color;
            }
            if (pickupUntil > 0f)
            {
                bool activeFlash = GamePause.UnscaledTime < pickupUntil;
                glyph.color = activeFlash ? theme.MenuTheme.Focus : GetRestoredGlyphColor();
                if (!activeFlash) pickupUntil = 0f;
            }
        }

        private Color GetRestoredGlyphColor()
        {
            if (usingSkinGlyph) return Color.white;
            return ammoType == AmmoType.None ? theme.MenuTheme.Text : ammoType == AmmoType.Bolts ? theme.TypeBolts : theme.TypeShells;
        }
    }
}
