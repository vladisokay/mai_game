using UnityEngine;

namespace MaiGame
{
    public sealed class GameUiController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerSpeedTracker playerSpeedTracker;
        [SerializeField] private WaveDirector waveDirector;

        [Header("Input")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
        [SerializeField] private KeyCode restartKey = KeyCode.R;

        private bool isPaused;
        private GUIStyle hudStyle;
        private GUIStyle centeredTitleStyle;
        private GUIStyle centeredBodyStyle;
        private GUIStyle crosshairStyle;
        private GUIStyle controlsHintStyle;
        private Texture2D solidTexture;

        public bool IsPaused => isPaused;
        public bool BlocksGameplayInput => isPaused && playerHealth != null && !playerHealth.IsDead;

        private void OnEnable()
        {
            ApplyPauseState(false, false);
        }

        private void OnDisable()
        {
            ReleaseRuntimeUiState();
        }

        private void OnDestroy()
        {
            ReleaseRuntimeUiState();
        }

        private void OnApplicationQuit()
        {
            ReleaseRuntimeUiState();
        }

        private void Update()
        {
            if (playerHealth == null || playerSpeedTracker == null || waveDirector == null)
            {
                return;
            }

            if (!playerHealth.IsDead && Input.GetKeyDown(pauseKey))
            {
                ApplyPauseState(!isPaused, true);
            }

            if (playerHealth.IsDead)
            {
                if (isPaused)
                {
                    ApplyPauseState(false, false);
                }

                if (Input.GetKeyDown(restartKey))
                {
                    waveDirector.ForceRestartRun();
                }
            }
        }

        private void OnGUI()
        {
            if (playerHealth == null || playerSpeedTracker == null || waveDirector == null)
            {
                return;
            }

            EnsureStyles();

            GUI.Label(new Rect(24f, 20f, 420f, 36f), $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)} / {Mathf.CeilToInt(playerHealth.MaxHealth)}", hudStyle);
            GUI.Label(new Rect(24f, 56f, 420f, 36f), $"SPD {playerSpeedTracker.CurrentPlanarSpeed:0.0}", hudStyle);
            GUI.Label(new Rect(Screen.width - 484f, 20f, 460f, 36f), $"WAVE {Mathf.Max(1, waveDirector.CurrentWave)}  ENEMIES {waveDirector.ActiveEnemyCount}/{waveDirector.TargetEnemyCount}", hudStyle);
            GUI.Label(new Rect(Screen.width - 484f, 56f, 460f, 32f), GetWaveInfoLabel(), centeredBodyStyle);
            GUI.Label(new Rect((Screen.width * 0.5f) - 220f, 20f, 440f, 32f), GetStateLabel(), centeredBodyStyle);
            GUI.Label(new Rect(Screen.width - 500f, Screen.height - 86f, 476f, 56f), "LMB FIRE   RMB IMPACT   SHIFT SPRINT   C SLIDE   SPACE JUMP", controlsHintStyle);
            GUI.Label(new Rect((Screen.width * 0.5f) - 30f, (Screen.height * 0.5f) - 28f, 60f, 56f), "+", crosshairStyle);

            if (isPaused && !playerHealth.IsDead)
            {
                DrawOverlay(new Color(0f, 0f, 0f, 0.72f), "PAUSED", "ESC to resume\nR still restarts the run");
            }

            if (playerHealth.IsDead)
            {
                DrawOverlay(new Color(0.22f, 0f, 0f, 0.78f), "YOU DIED", "R to restart run");
            }
        }

        private string GetStateLabel()
        {
            if (playerHealth.IsDead)
            {
                return "DEAD";
            }

            if (isPaused)
            {
                return "PAUSED";
            }

            if (waveDirector.IsWavePending)
            {
                return $"NEXT WAVE IN {waveDirector.WaveCountdown:0.0}";
            }

            return "LIVE";
        }

        private string GetWaveInfoLabel()
        {
            if (playerHealth.IsDead)
            {
                return "RUN LOST";
            }

            if (waveDirector.IsWavePending)
            {
                return waveDirector.HasWavePickupSpawned ? "HEAL PICKUP LIVE" : "ARENA RESETTING";
            }

            return waveDirector.HasWavePickupSpawned ? "HEAL PICKUP LIVE" : "COMBAT ACTIVE";
        }

        private void DrawOverlay(Color color, string title, string body)
        {
            var oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), solidTexture);
            GUI.color = oldColor;

            var centerX = Screen.width * 0.5f;
            var centerY = Screen.height * 0.5f;

            GUI.Label(new Rect(centerX - 400f, centerY - 110f, 800f, 70f), title, centeredTitleStyle);
            GUI.Label(new Rect(centerX - 500f, centerY - 10f, 1000f, 120f), body, centeredBodyStyle);
        }

        private void ApplyPauseState(bool paused, bool playAudio)
        {
            isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;

            if (playAudio)
            {
                GameAudioController.Instance?.PlayPauseToggle(paused);
            }
        }

        private void EnsureStyles()
        {
            if (hudStyle != null)
            {
                return;
            }

            hudStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            centeredTitleStyle = new GUIStyle(hudStyle)
            {
                fontSize = 42,
                alignment = TextAnchor.MiddleCenter
            };

            centeredBodyStyle = new GUIStyle(hudStyle)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };

            crosshairStyle = new GUIStyle(hudStyle)
            {
                fontSize = 30,
                alignment = TextAnchor.MiddleCenter
            };

            controlsHintStyle = new GUIStyle(centeredBodyStyle)
            {
                fontSize = 18,
                alignment = TextAnchor.LowerRight,
                wordWrap = true
            };

            solidTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            solidTexture.SetPixel(0, 0, Color.white);
            solidTexture.Apply();
        }

        private void ReleaseRuntimeUiState()
        {
            isPaused = false;

            if (Time.timeScale <= 0f)
            {
                Time.timeScale = 1f;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (solidTexture != null)
            {
                Destroy(solidTexture);
                solidTexture = null;
            }
        }
    }
}

