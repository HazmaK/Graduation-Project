#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using RetroFPS.Pause;
using UnityEngine;

namespace RetroFPS.Dev
{
    /// <summary>
    /// Layers an exclusive input gate over the active <see cref="IPauseService"/> while the F9 Dev Panel is open.
    /// Blocks gameplay input and unlocks the cursor; optionally freezes simulation time based on
    /// <see cref="DevCheatsState.FreezeTimeWhenOpen"/>.
    /// </summary>
    public sealed class DevPanelPauseOverlay : IPauseService
    {
        private IPauseService _previous;
        private bool _active;
        private float _savedTimeScale;
        private bool _savedAudioPause;
        private CursorLockMode _savedCursorLock;
        private bool _savedCursorVisible;

        /// <summary>True while this overlay is currently installed on <see cref="GamePause"/>.</summary>
        public bool IsActive => _active;

        /// <inheritdoc />
        public bool IsPaused => _active && DevCheatsState.FreezeTimeWhenOpen;

        /// <inheritdoc />
        public bool SimulationBlocked => _active && DevCheatsState.FreezeTimeWhenOpen;

        /// <inheritdoc />
        public bool GameplayInputBlocked => _active;

        /// <inheritdoc />
        public event Action Changed
        {
            add { if (_previous != null) _previous.Changed += value; }
            remove { if (_previous != null) _previous.Changed -= value; }
        }

        /// <summary>Acquires cursor &amp; gameplay input gate without disturbing the underlying pause service.</summary>
        public void Open()
        {
            if (_active) return;

            _previous = GamePause.Service;
            _savedTimeScale = Time.timeScale;
            _savedAudioPause = AudioListener.pause;
            _savedCursorLock = Cursor.lockState;
            _savedCursorVisible = Cursor.visible;

            _active = true;
            DevCheatsState.IsPanelOpen = true;
            GamePause.SetService(this);

            ApplyEnvironmentState();
        }

        /// <summary>Re-applies time scale and audio pause when Freeze Time or TimeScaleOverride changes.</summary>
        public void ApplyEnvironmentState()
        {
            if (!_active) return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (DevCheatsState.FreezeTimeWhenOpen)
            {
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            else
            {
                Time.timeScale = Mathf.Clamp(DevCheatsState.TimeScaleOverride, 0.05f, 4f);
                AudioListener.pause = false;
            }
        }

        /// <summary>Releases the gate and restores previous pause owner, cursor state, and time scale.</summary>
        public void Close()
        {
            if (!_active) return;

            _active = false;
            DevCheatsState.IsPanelOpen = false;

            if (ReferenceEquals(GamePause.Service, this))
            {
                GamePause.SetService(_previous);
            }

            bool previousOwnsPause = _previous != null && (_previous.IsPaused || _previous.SimulationBlocked);
            if (previousOwnsPause)
            {
                Time.timeScale = _savedTimeScale;
                AudioListener.pause = _savedAudioPause;
                Cursor.lockState = _savedCursorLock;
                Cursor.visible = _savedCursorVisible;
            }
            else
            {
                Time.timeScale = Mathf.Clamp(DevCheatsState.TimeScaleOverride, 0.05f, 4f);
                AudioListener.pause = false;
                Cursor.lockState = _savedCursorLock;
                Cursor.visible = _savedCursorVisible;
            }

            _previous = null;
        }

        /// <inheritdoc />
        public bool TryPause(bool gameplayScene, bool playerAlive, bool trueDeathOpen,
            bool sceneLoadInProgress, bool phaseAllowsPause) => false;

        /// <inheritdoc />
        public void Resume() { }

        /// <inheritdoc />
        public void CancelForExclusiveFlow()
        {
            Close();
        }

        /// <inheritdoc />
        public bool PrepareSceneLeave()
        {
            Close();
            return false;
        }
    }
}
#endif
