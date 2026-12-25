using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.UI.Menu
{
    /// <summary>Applies the Pixel Quest custom cursor when visible and unlocked, restoring OS cursor otherwise.</summary>
    [DisallowMultipleComponent]
    public sealed class UiCursorController : MonoBehaviour
    {
        [SerializeField] private MenuTheme theme;
        [SerializeField] private UiSkinCatalog skinOverride;

        private bool _appliedVisible;
        private bool _appliedPressed;
        private Texture2D _appliedTexture;
        private Vector2 _appliedHotspot;

        /// <summary>Binds a <see cref="MenuTheme"/> at runtime.</summary>
        public void SetTheme(MenuTheme menuTheme)
        {
            theme = menuTheme;
        }

        /// <summary>Resolves which cursor texture should be active for the given visibility, lock mode, and press state.</summary>
        public static Texture2D ResolveTargetTexture(UiSkinCatalog skin, bool visible, CursorLockMode lockMode, bool pressed)
        {
            if (skin == null || !visible || lockMode == CursorLockMode.Locked)
            {
                return null;
            }

            if (pressed && skin.CursorPressed != null)
            {
                return skin.CursorPressed;
            }

            return skin.CursorIdle;
        }

        private void Update()
        {
            UiSkinCatalog skin = skinOverride != null ? skinOverride : (theme != null ? theme.Skin : null);
            bool visible = Cursor.visible;
            CursorLockMode lockMode = Cursor.lockState;
            Mouse mouse = Mouse.current;
            bool pressed = mouse != null && mouse.leftButton.isPressed;

            Texture2D target = ResolveTargetTexture(skin, visible, lockMode, pressed);
            if (target == null)
            {
                ResetAppliedCursor();
                return;
            }

            Vector2 hotspot = skin.CursorHotspot;
            if (_appliedTexture != target || !_appliedVisible || _appliedHotspot != hotspot)
            {
                Cursor.SetCursor(target, hotspot, CursorMode.Auto);
                _appliedTexture = target;
                _appliedHotspot = hotspot;
            }

            _appliedVisible = true;
            _appliedPressed = pressed;
        }

        private void OnDisable()
        {
            ResetAppliedCursor();
        }

        private void OnDestroy()
        {
            ResetAppliedCursor();
        }

        private void ResetAppliedCursor()
        {
            if (_appliedTexture == null && !_appliedVisible && !_appliedPressed)
            {
                return;
            }

            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            _appliedTexture = null;
            _appliedVisible = false;
            _appliedPressed = false;
            _appliedHotspot = Vector2.zero;
        }
    }
}
