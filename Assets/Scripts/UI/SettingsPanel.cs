using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RudolphGame
{
    /// <summary>
    /// Settings UI shared by the main menu and the pause menu. Every control writes straight through
    /// to <see cref="SettingsManager"/>, which applies the change and stores it in PlayerPrefs.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text masterValueText;
        [SerializeField] private Text musicValueText;
        [SerializeField] private Text sfxValueText;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Dropdown qualityDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Dropdown difficultyDropdown;
        [Tooltip("Optional hint shown next to the difficulty row while a run is in progress.")]
        [SerializeField] private Text difficultyNoteText;
        [SerializeField] private Selectable firstSelected;

        public bool IsOpen => gameObject.activeSelf;

        private bool listenersAdded;

        private void Awake() => AddListeners();

        private void AddListeners()
        {
            if (listenersAdded) return;
            listenersAdded = true;
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { SettingsManager.SetMasterVolume(v); UpdateLabels(); });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { SettingsManager.SetMusicVolume(v); UpdateLabels(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { SettingsManager.SetSfxVolume(v); UpdateLabels(); AudioManager.Play(SfxId.Click); });
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(v => { SettingsManager.SetMouseSensitivity(v); UpdateLabels(); });
            if (qualityDropdown != null) qualityDropdown.onValueChanged.AddListener(SettingsManager.SetQualityLevel);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(SettingsManager.SetFullscreen);
            if (difficultyDropdown != null) difficultyDropdown.onValueChanged.AddListener(SettingsManager.SetDifficulty);
        }

        public void Open()
        {
            AddListeners();
            gameObject.SetActive(true);
            Refresh();
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        public void Close()
        {
            SettingsManager.Save();
            gameObject.SetActive(false);
        }

        /// <summary>Pulls the current values from SettingsManager into the controls.</summary>
        public void Refresh()
        {
            SettingsManager.EnsureLoaded();
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(SettingsManager.MasterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(SettingsManager.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(SettingsManager.SfxVolume);
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = SettingsManager.MinSensitivity;
                sensitivitySlider.maxValue = SettingsManager.MaxSensitivity;
                sensitivitySlider.SetValueWithoutNotify(SettingsManager.MouseSensitivity);
            }
            if (qualityDropdown != null)
            {
                qualityDropdown.ClearOptions();
                qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
                qualityDropdown.SetValueWithoutNotify(SettingsManager.QualityLevel);
                qualityDropdown.RefreshShownValue();
            }
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(SettingsManager.Fullscreen);
            if (difficultyDropdown != null)
            {
                difficultyDropdown.ClearOptions();
                difficultyDropdown.AddOptions(new List<string>(SettingsManager.DifficultyNames));
                difficultyDropdown.SetValueWithoutNotify(SettingsManager.Difficulty);
                difficultyDropdown.RefreshShownValue();
            }
            if (difficultyNoteText != null)
                difficultyNoteText.text = GameManager.Instance != null ? "Difficulty changes apply when you restart the level." : "";
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (masterValueText != null) masterValueText.text = Mathf.RoundToInt(SettingsManager.MasterVolume * 100f) + "%";
            if (musicValueText != null) musicValueText.text = Mathf.RoundToInt(SettingsManager.MusicVolume * 100f) + "%";
            if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(SettingsManager.SfxVolume * 100f) + "%";
            if (sensitivityValueText != null) sensitivityValueText.text = SettingsManager.MouseSensitivity.ToString("0.0") + "x";
        }
    }
}
