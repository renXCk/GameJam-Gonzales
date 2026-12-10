using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RudolphGame
{
    /// <summary>Main menu: Play, How to Play, Settings and Exit (with confirmation).</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private SettingsPanel settingsPanel;
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject exitConfirmPanel;
        [SerializeField] private Text bestResultText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button howToPlayBackButton;
        [SerializeField] private Button exitCancelButton;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance.PlayMusic(MusicTrack.Menu);

            ShowMain();
            if (bestResultText != null)
            {
                int bestScore = ScoreManager.BestScore;
                float bestTime = ScoreManager.BestTime;
                bestResultText.text = bestTime > 0f
                    ? $"Best score: {bestScore:N0}     Best time: {ScoreManager.FormatTime(bestTime)}"
                    : "No escape yet... can you outrun Santa?";
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (settingsPanel != null && settingsPanel.IsOpen) OnSettingsClosed();
            else if (howToPlayPanel != null && howToPlayPanel.activeSelf) OnHowToPlayClosed();
            else if (exitConfirmPanel != null && exitConfirmPanel.activeSelf) OnExitCancelled();
            else OnExitPressed();
        }

        private void ShowMain()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(false);
            SetMainInteractable(true);
            Select(playButton);
        }

        private static void Select(Selectable selectable)
        {
            if (selectable != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        // ---------------------------------------------------------- button hooks (wired in the scene)

        public void OnPlayPressed()
        {
            SceneLoader.LoadGame();
        }

        public void OnSettingsPressed()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.Open();
        }

        public void OnSettingsClosed()
        {
            if (settingsPanel != null) settingsPanel.Close();
            ShowMain();
        }

        public void OnHowToPlayPressed()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
            Select(howToPlayBackButton);
        }

        public void OnHowToPlayClosed()
        {
            ShowMain();
        }

        public void OnExitPressed()
        {
            SetMainInteractable(false);
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(true);
            Select(exitCancelButton);
        }

        public void OnExitConfirmed()
        {
            SceneLoader.QuitGame();
        }

        public void OnExitCancelled()
        {
            if (exitConfirmPanel != null) exitConfirmPanel.SetActive(false);
            SetMainInteractable(true);
            Select(playButton);
        }

        /// <summary>Blocks the main buttons (mouse and keyboard) while the exit modal is open.</summary>
        private void SetMainInteractable(bool interactable)
        {
            if (mainPanel != null && mainPanel.TryGetComponent(out CanvasGroup group)) group.interactable = interactable;
        }
    }
}
