using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RudolphGame.EditorTools
{
    /// <summary>uGUI construction for the HUD, pause / settings / result screens and the main menu scene.</summary>
    public static partial class RudolphGameBuilder
    {
        private static Font uiFont;
        private static DefaultControls.Resources uiResources;

        private static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.19f, 0.94f);
        private static readonly Color PanelBorder = new Color(1f, 0.8f, 0.3f, 0.9f);
        private static readonly Color ButtonColor = new Color(0.78f, 0.12f, 0.15f, 1f);
        private static readonly Color GoldText = new Color(1f, 0.85f, 0.32f);
        private static readonly Color SoftWhite = new Color(0.95f, 0.97f, 1f);
        private static readonly Color IceBlue = new Color(0.7f, 0.86f, 1f);

        private static void InitUI()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            uiResources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
            };
        }

        // ------------------------------------------------------------------ generic UI helpers

        private static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform StretchRect(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        private static Image AddImage(GameObject go, Color color, Sprite sprite = null, bool sliced = true, bool raycast = true)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : roundSprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool border = true, Vector2? pivot = null)
        {
            RectTransform rect = UIRect(name, parent, anchor, position, size, pivot);
            Image image = AddImage(rect.gameObject, color);
            if (border)
            {
                // Separate frame image: an Outline effect would redraw the whole translucent quad
                // in gold behind the panel and tint it.
                RectTransform frame = StretchRect("Frame", rect);
                AddImage(frame.gameObject, PanelBorder, frameSprite, true, false);
            }
            return image;
        }

        private static Image Blocker(string name, Transform parent, float alpha)
        {
            RectTransform rect = StretchRect(name, parent);
            return AddImage(rect.gameObject, new Color(0.01f, 0.02f, 0.06f, alpha), whiteSprite, false);
        }

        private static Text UIText(Transform parent, string name, string text, int size, Color color, TextAnchor alignment,
            Vector2 anchor, Vector2 position, Vector2 box, FontStyle style = FontStyle.Bold, bool outline = true, Vector2? pivot = null)
        {
            RectTransform rect = UIRect(name, parent, anchor, position, box, pivot);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = uiFont;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var shadow = rect.gameObject.AddComponent<Outline>();
                shadow.effectColor = new Color(0f, 0f, 0.05f, 0.85f);
                shadow.effectDistance = new Vector2(2f, -2f);
            }
            return label;
        }

        private static Button UIButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size,
            UnityAction action, int fontSize = 34)
        {
            RectTransform rect = UIRect(name, parent, anchor, position, size);
            Image image = AddImage(rect.gameObject, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = new Color(0.95f, 0.3f, 0.25f);
            colors.selectedColor = new Color(0.95f, 0.3f, 0.25f);
            colors.pressedColor = new Color(0.55f, 0.08f, 0.1f);
            colors.disabledColor = new Color(0.4f, 0.4f, 0.45f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            AddImage(StretchRect("Frame", rect).gameObject, PanelBorder, frameSprite, true, false);
            Text text = UIText(rect, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            rect.gameObject.AddComponent<MenuButtonFx>();
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        /// <summary>World-space sign with a wooden board and readable text.</summary>
        private static void Sign(Transform parent, string text, Vector3 worldPosition, float yaw, Vector2 sizeMeters, int fontSize)
        {
            if (uiFont == null) InitUI();
            var go = new GameObject("Sign_" + text.Replace(' ', '_'), typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.position = worldPosition;
            rect.rotation = Quaternion.Euler(0f, yaw, 0f);
            rect.sizeDelta = sizeMeters * 100f;
            rect.localScale = Vector3.one * 0.01f;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            AddImage(StretchRect("Board", rect).gameObject, new Color(0.42f, 0.24f, 0.12f, 1f), null, true, false);
            AddImage(StretchRect("Frame", rect).gameObject, new Color(1f, 0.85f, 0.4f), frameSprite, true, false);
            Text label = UIText(rect, "Text", text, fontSize, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, sizeMeters * 100f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ------------------------------------------------------------------ settings panel (shared)

        private static SettingsPanel BuildSettingsPanel(Transform canvas, out Button backButton)
        {
            Image panel = Panel("SettingsPanel", canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 900f), PanelColor);
            Transform p = panel.transform;
            UIText(p, "Title", "SETTINGS", 64, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(900f, 90f), FontStyle.Bold, true, new Vector2(0.5f, 0.5f));

            Dropdown difficulty = SettingsDropdown(p, "Difficulty", 0);
            Slider master = SettingsSlider(p, "Master Volume", 1, 0f, 1f, out Text masterValue);
            Slider music = SettingsSlider(p, "Music Volume", 2, 0f, 1f, out Text musicValue);
            Slider sfx = SettingsSlider(p, "Effects Volume", 3, 0f, 1f, out Text sfxValue);
            Slider sensitivity = SettingsSlider(p, "Mouse Sensitivity", 4, SettingsManager.MinSensitivity, SettingsManager.MaxSensitivity, out Text sensitivityValue);
            Dropdown dropdown = SettingsDropdown(p, "Graphics Quality", 5);
            // SettingsPanel fills these at runtime; pre-filling them keeps edit-mode previews and screenshots honest.
            difficulty.ClearOptions();
            difficulty.AddOptions(new System.Collections.Generic.List<string>(SettingsManager.DifficultyNames));
            difficulty.SetValueWithoutNotify(1);
            dropdown.ClearOptions();
            dropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
            dropdown.SetValueWithoutNotify(QualitySettings.GetQualityLevel());

            float rowY = RowY(6);
            UIText(p, "FullscreenLabel", "Fullscreen", 30, SoftWhite, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-250f, rowY), new Vector2(360f, 50f), FontStyle.Normal, true, new Vector2(0.5f, 0.5f));
            GameObject toggleGo = DefaultControls.CreateToggle(uiResources);
            toggleGo.name = "FullscreenToggle";
            var toggleRect = (RectTransform)toggleGo.transform;
            toggleRect.SetParent(p, false);
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 1f);
            toggleRect.anchoredPosition = new Vector2(150f, rowY);
            toggleRect.sizeDelta = new Vector2(400f, 50f);
            var toggleBackground = (RectTransform)toggleRect.Find("Background");
            if (toggleBackground != null)
            {
                toggleBackground.anchorMin = toggleBackground.anchorMax = new Vector2(0f, 0.5f);
                toggleBackground.pivot = new Vector2(0f, 0.5f);
                toggleBackground.anchoredPosition = Vector2.zero;
                toggleBackground.sizeDelta = new Vector2(44f, 44f);
                var check = (RectTransform)toggleBackground.Find("Checkmark");
                if (check != null) { check.anchorMin = Vector2.zero; check.anchorMax = Vector2.one; check.offsetMin = new Vector2(4f, 4f); check.offsetMax = new Vector2(-4f, -4f); }
            }
            Text toggleLabel = toggleGo.GetComponentInChildren<Text>(true);
            if (toggleLabel != null)
            {
                toggleLabel.text = "Windowed / Fullscreen";
                toggleLabel.fontSize = 24;
                toggleLabel.color = IceBlue;
                var labelRect = toggleLabel.rectTransform;
                labelRect.offsetMin = new Vector2(60f, 0f);
            }
            toggleGo.AddComponent<MenuButtonFx>();
            var toggle = toggleGo.GetComponent<Toggle>();

            Text difficultyNote = UIText(p, "DifficultyNote", "", 22, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(900f, 36f), FontStyle.Italic, false, new Vector2(0.5f, 0.5f));
            UIText(p, "SavedNote", "Settings are saved automatically.  Easy: slower Santa, x0.75 score.  Hard: faster, meaner Santa, x1.5 score.", 22, IceBlue, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(960f, 40f), FontStyle.Italic, false, new Vector2(0.5f, 0.5f));
            backButton = UIButton(p, "BackButton", "Back", new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(320f, 74f), null);

            var settings = panel.gameObject.AddComponent<SettingsPanel>();
            Wire(settings,
                ("masterSlider", master), ("musicSlider", music), ("sfxSlider", sfx), ("sensitivitySlider", sensitivity),
                ("masterValueText", masterValue), ("musicValueText", musicValue), ("sfxValueText", sfxValue), ("sensitivityValueText", sensitivityValue),
                ("qualityDropdown", dropdown), ("fullscreenToggle", toggle), ("difficultyDropdown", difficulty), ("difficultyNoteText", difficultyNote),
                ("firstSelected", difficulty));
            panel.gameObject.SetActive(false);
            return settings;
        }

        private static float RowY(int row) => -175f - row * 74f;

        private static Dropdown SettingsDropdown(Transform parent, string label, int row)
        {
            float rowY = RowY(row);
            string id = label.Replace(" ", "");
            UIText(parent, id + "Label", label, 30, SoftWhite, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-250f, rowY), new Vector2(360f, 50f), FontStyle.Normal, true, new Vector2(0.5f, 0.5f));
            GameObject dropdownGo = DefaultControls.CreateDropdown(uiResources);
            dropdownGo.name = id + "Dropdown";
            var dropdownRect = (RectTransform)dropdownGo.transform;
            dropdownRect.SetParent(parent, false);
            dropdownRect.anchorMin = dropdownRect.anchorMax = new Vector2(0.5f, 1f);
            dropdownRect.anchoredPosition = new Vector2(150f, rowY);
            dropdownRect.sizeDelta = new Vector2(400f, 50f);
            foreach (Text t in dropdownGo.GetComponentsInChildren<Text>(true))
            {
                t.fontSize = 26;
                t.color = new Color(0.08f, 0.1f, 0.2f);
            }
            var template = (RectTransform)dropdownRect.Find("Template");
            if (template != null) template.sizeDelta = new Vector2(template.sizeDelta.x, 180f);
            var itemRect = (RectTransform)dropdownRect.Find("Template/Viewport/Content/Item");
            if (itemRect != null) itemRect.sizeDelta = new Vector2(itemRect.sizeDelta.x, 44f);
            var content = (RectTransform)dropdownRect.Find("Template/Viewport/Content");
            if (content != null) content.sizeDelta = new Vector2(content.sizeDelta.x, 48f);
            dropdownGo.AddComponent<MenuButtonFx>();
            return dropdownGo.GetComponent<Dropdown>();
        }

        private static Slider SettingsSlider(Transform parent, string label, int row, float min, float max, out Text valueText)
        {
            float y = RowY(row);
            UIText(parent, label.Replace(" ", "") + "Label", label, 30, SoftWhite, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-250f, y), new Vector2(360f, 50f), FontStyle.Normal, true, new Vector2(0.5f, 0.5f));
            GameObject sliderGo = DefaultControls.CreateSlider(uiResources);
            sliderGo.name = label.Replace(" ", "") + "Slider";
            var rect = (RectTransform)sliderGo.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(130f, y);
            rect.sizeDelta = new Vector2(360f, 26f);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = (min + max) * 0.5f;
            var background = rect.Find("Background")?.GetComponent<Image>();
            if (background != null) background.color = new Color(0.18f, 0.24f, 0.4f);
            var fill = rect.Find("Fill Area/Fill")?.GetComponent<Image>();
            if (fill != null) fill.color = GoldText;
            var handle = rect.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
            if (handle != null) handle.color = Color.white;
            sliderGo.AddComponent<MenuButtonFx>();
            valueText = UIText(parent, label.Replace(" ", "") + "Value", "50%", 28, GoldText, TextAnchor.MiddleRight, new Vector2(0.5f, 1f), new Vector2(400f, y), new Vector2(110f, 50f), FontStyle.Bold, true, new Vector2(0.5f, 0.5f));
            return slider;
        }

        // ------------------------------------------------------------------ in-game UI

        private static void BuildGameUI(RudolphController player, SantaChaser santa, RearViewCamera rearView, out UIManager ui)
        {
            InitUI();
            Canvas canvas = CreateCanvas("GameCanvas");
            CreateEventSystem();
            Transform c = canvas.transform;
            ui = canvas.gameObject.AddComponent<UIManager>();

            // Danger vignette (behind everything)
            RectTransform vignetteRect = StretchRect("DangerVignette", c);
            Image vignette = AddImage(vignetteRect.gameObject, new Color(0.9f, 0.02f, 0.02f, 0f), vignetteSprite, false, false);

            // HUD
            RectTransform hud = StretchRect("HUD", c);

            Image stats = Panel("StatsPanel", hud, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(400f, 156f), new Color(0.03f, 0.05f, 0.14f, 0.72f));
            stats.raycastTarget = false;
            Text score = UIText(stats.transform, "ScoreText", "SCORE  0", 34, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(360f, 44f));
            Text bells = UIText(stats.transform, "BellText", "BELLS  0 / 0", 34, GoldText, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24f, -56f), new Vector2(360f, 44f));
            Text time = UIText(stats.transform, "TimeText", "TIME  0:00.0", 34, IceBlue, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24f, -100f), new Vector2(360f, 44f));

            RectTransform meter = UIRect("SantaMeter", hud, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(620f, 130f));
            Text santaDistance = UIText(meter, "SantaDistanceText", "SANTA  15 m", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(600f, 44f));
            Image meterBackground = Panel("MeterBackground", meter, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(540f, 26f), new Color(0f, 0f, 0.05f, 0.7f));
            meterBackground.sprite = whiteSprite;
            meterBackground.type = Image.Type.Simple;
            RectTransform fillRect = StretchRect("MeterFill", meterBackground.transform, 3f);
            Image meterFill = AddImage(fillRect.gameObject, new Color(0.35f, 0.85f, 0.45f), whiteSprite, false, false);
            meterFill.type = Image.Type.Filled;
            meterFill.fillMethod = Image.FillMethod.Horizontal;
            meterFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            meterFill.fillAmount = 0.2f;
            UIText(meter, "SafeLabel", "safe", 18, IceBlue, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-230f, -86f), new Vector2(120f, 24f), FontStyle.Italic);
            UIText(meter, "CaughtLabel", "caught!", 18, new Color(1f, 0.5f, 0.45f), TextAnchor.MiddleRight, new Vector2(0.5f, 1f), new Vector2(230f, -86f), new Vector2(120f, 24f), FontStyle.Italic);
            Text warning = UIText(meter, "SantaWarningText", "SANTA IS RIGHT BEHIND YOU!", 36, new Color(1f, 0.18f, 0.15f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(800f, 48f));

            Image camFrame = Panel("SantaCamFrame", hud, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(428f, 282f), new Color(0.85f, 0.65f, 0.22f, 1f), false);
            camFrame.raycastTarget = false;
            RectTransform rawRect = StretchRect("SantaCamView", camFrame.transform, 6f);
            rawRect.offsetMin = new Vector2(6f, 40f);
            var raw = rawRect.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;
            UIText(camFrame.transform, "SantaCamLabel", "SANTA CAM", 24, new Color(0.15f, 0.05f, 0.02f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(400f, 32f), FontStyle.Bold, false);

            RectTransform staminaRect = UIRect("Stamina", hud, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(400f, 56f));
            var staminaGroup = staminaRect.gameObject.AddComponent<CanvasGroup>();
            staminaGroup.blocksRaycasts = false;
            UIText(staminaRect, "StaminaLabel", "STAMINA", 20, IceBlue, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(400f, 26f));
            Image staminaBackground = Panel("StaminaBackground", staminaRect, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(380f, 16f), new Color(0f, 0f, 0.05f, 0.7f), false);
            staminaBackground.sprite = whiteSprite;
            staminaBackground.type = Image.Type.Simple;
            Image staminaFill = AddImage(StretchRect("StaminaFill", staminaBackground.transform, 2f).gameObject, GoldText, whiteSprite, false, false);
            staminaFill.type = Image.Type.Filled;
            staminaFill.fillMethod = Image.FillMethod.Horizontal;

            UIText(hud, "ControlsHint", "WASD Run   SPACE Jump   SHIFT Sprint   CTRL Slide   Q Look back   ESC Pause", 20, new Color(1f, 1f, 1f, 0.7f),
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(900f, 30f), FontStyle.Normal, true, new Vector2(0f, 0f));

            Text countdown = UIText(c, "CountdownText", "", 180, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(800f, 260f));
            countdown.horizontalOverflow = HorizontalWrapMode.Overflow;

            Image messagePanel = Panel("MessageBanner", c, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1240f, 96f), new Color(0.03f, 0.05f, 0.14f, 0.78f));
            messagePanel.raycastTarget = false;
            var messageGroup = messagePanel.gameObject.AddComponent<CanvasGroup>();
            messageGroup.blocksRaycasts = false;
            Text message = UIText(messagePanel.transform, "MessageText", "", 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 90f));

            // Pause menu
            Image pauseBlocker = Blocker("PausePanel", c, 0.6f);
            Image pauseBox = Panel("PauseBox", pauseBlocker.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 640f), PanelColor);
            UIText(pauseBox.transform, "Title", "PAUSED", 72, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(560f, 100f));
            Button resume = UIButton(pauseBox.transform, "ResumeButton", "Resume", new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(420f, 82f), ui.OnResumePressed);
            UIButton(pauseBox.transform, "RestartButton", "Restart Level", new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(420f, 82f), ui.OnRestartPressed);
            UIButton(pauseBox.transform, "SettingsButton", "Settings", new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(420f, 82f), ui.OnSettingsPressed);
            UIButton(pauseBox.transform, "MainMenuButton", "Main Menu", new Vector2(0.5f, 1f), new Vector2(0f, -500f), new Vector2(420f, 82f), ui.OnMainMenuPressed);

            // Settings
            SettingsPanel settings = BuildSettingsPanel(c, out Button settingsBack);
            UnityEventTools.AddPersistentListener(settingsBack.onClick, ui.OnSettingsClosed);

            // Results
            Image resultBlocker = Blocker("ResultPanel", c, 0.55f);
            Image resultBox = Panel("ResultBox", resultBlocker.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 780f), PanelColor);
            Text resultTitle = UIText(resultBox.transform, "Title", "YOU ESCAPED!", 84, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(1000f, 110f), FontStyle.Bold, true, new Vector2(0.5f, 0.5f));
            Text resultSubtitle = UIText(resultBox.transform, "Subtitle", "", 28, IceBlue, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -185f), new Vector2(900f, 76f), FontStyle.Italic, true, new Vector2(0.5f, 0.5f));
            Text resultStats = UIText(resultBox.transform, "Stats", "", 32, Color.white, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(940f, 330f), FontStyle.Normal, true, new Vector2(0.5f, 1f));
            resultStats.lineSpacing = 1.15f;
            RectTransform buttonRow = UIRect("Buttons", resultBox.transform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1000f, 90f));
            var layout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 28f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Button continueButton = UIButton(buttonRow, "ContinueButton", "Continue from Checkpoint", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 82f), ui.OnContinuePressed, 28);
            Button retryButton = UIButton(buttonRow, "RetryButton", "Restart Level", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 82f), ui.OnRetryPressed, 30);
            UIButton(buttonRow, "MainMenuButton", "Main Menu", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 82f), ui.OnMainMenuPressed, 30);

            Wire(ui,
                ("player", player), ("santa", santa), ("hudRoot", hud.gameObject),
                ("scoreText", score), ("bellText", bells), ("timeText", time),
                ("santaMeterFill", meterFill), ("santaDistanceText", santaDistance), ("santaWarningText", warning),
                ("staminaGroup", staminaGroup), ("staminaFill", staminaFill), ("dangerVignette", vignette),
                ("countdownText", countdown), ("messageGroup", messageGroup), ("messageText", message),
                ("pausePanel", pauseBlocker.gameObject), ("pauseFirstButton", resume), ("settingsPanel", settings),
                ("resultPanel", resultBlocker.gameObject), ("resultTitleText", resultTitle), ("resultSubtitleText", resultSubtitle),
                ("resultStatsText", resultStats), ("continueButton", continueButton), ("retryButton", retryButton),
                ("retryButtonLabel", retryButton.GetComponentInChildren<Text>()));
            Wire(rearView, ("display", raw));

            pauseBlocker.gameObject.SetActive(false);
            resultBlocker.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ main menu scene

        private static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(1225);
            ApplyRenderSettings(false);
            CreateLighting();

            // Diorama: Santa chasing Rudolph around the village Christmas tree
            Transform diorama = Empty("--- Diorama ---", null).transform;
            Ground("Ground", diorama, -60f, 60f, -60f, 60f, 0f, 2f, "Snow", "Snow");
            Instantiate(christmasTreePrefab, diorama, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.2f;
                Instantiate(lampPrefab, diorama, new Vector3(Mathf.Cos(a) * 11.5f, 0f, Mathf.Sin(a) * 11.5f));
            }
            GameObject[] cabins = { cabinRedPrefab, cabinBluePrefab, cabinGreenPrefab };
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 21f, 0f, Mathf.Sin(a) * 21f);
                float yaw = Mathf.Atan2(-p.x, -p.z) * Mathf.Rad2Deg;
                Instantiate(cabins[i % 3], diorama, p, yaw);
            }
            for (int i = 0; i < 70; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 27f + (float)rng.NextDouble() * 28f;
                Tree(diorama, Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r, 1f, 2f);
            }
            Instantiate(snowmanPrefab, diorama, new Vector3(-14f, 0f, -6f), 120f);
            Instantiate(snowmanPrefab, diorama, new Vector3(13f, 0f, 9f), -60f);
            Instantiate(presentRedPrefab, diorama, new Vector3(3.2f, 0f, -2.6f), 20f, 0.8f);
            Instantiate(presentGreenPrefab, diorama, new Vector3(-3f, 0f, -3f), -15f, 0.7f);
            Instantiate(presentBluePrefab, diorama, new Vector3(0.5f, 0f, 3.6f), 40f, 0.9f);

            var loop = Empty("ChaseLoop", diorama).AddComponent<MenuChaseLoop>();
            GameObject rudolph = Instantiate(rudolphDisplayPrefab, loop.transform, new Vector3(8.5f, 0f, 0f));
            GameObject santa = Instantiate(santaDisplayPrefab, loop.transform, new Vector3(0f, 0f, 8.5f));
            Wire(loop, ("rudolph", rudolph.transform), ("rudolphVisuals", rudolph.GetComponent<RudolphVisuals>()),
                ("santa", santa.transform), ("santaVisuals", santa.GetComponent<SantaVisuals>()), ("radius", 8.5f), ("speed", 6f));

            // Slowly orbiting camera
            var pivot = Empty("CameraPivot", null);
            Wire(pivot.AddComponent<SpinBob>(), ("spinDegreesPerSecond", new Vector3(0f, 4f, 0f)), ("bobHeight", 0f));
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(pivot.transform, false);
            Vector3 cameraPosition = new Vector3(0f, 6.5f, -24f);
            cameraGo.transform.localPosition = cameraPosition;
            cameraGo.transform.localRotation = Quaternion.LookRotation(new Vector3(-6.5f, 3.6f, 0f) - cameraPosition);
            var camera = cameraGo.GetComponent<Camera>();
            camera.fieldOfView = 50f;
            camera.farClipPlane = 300f;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var snowfall = (GameObject)PrefabUtility.InstantiatePrefab(snowfallPrefab);
            Wire(snowfall.GetComponent<FollowTargetXZ>(), ("target", cameraGo.transform), ("offset", new Vector3(0f, 12f, 12f)));
            var volume = new GameObject("Global Volume", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            BuildMainMenuUI();
            MarkEnvironmentStatic(diorama.Find("Ground"));
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void BuildMainMenuUI()
        {
            InitUI();
            Canvas canvas = CreateCanvas("MenuCanvas");
            CreateEventSystem();
            Transform c = canvas.transform;
            var menu = canvas.gameObject.AddComponent<MainMenuController>();

            // Soft dark band on the left so the title and buttons read well over the 3D scene
            RectTransform band = UIRect("LeftBand", c, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1250f, 1400f), new Vector2(0f, 0.5f));
            AddImage(band.gameObject, new Color(0.02f, 0.04f, 0.12f, 0.7f), fadeSprite, false, false);

            // Everything that hides while a sub-menu (settings / how to play) is open.
            RectTransform mainGroup = StretchRect("MainGroup", c);
            mainGroup.gameObject.AddComponent<CanvasGroup>();

            UIText(mainGroup, "TitleRudolph", "RUDOLPH", 150, new Color(0.95f, 0.16f, 0.16f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(100f, -60f), new Vector2(1000f, 170f), FontStyle.Bold, true, new Vector2(0f, 1f))
                .GetComponent<Outline>().effectDistance = new Vector2(4f, -4f);
            UIText(mainGroup, "TitleRedNosed", "THE RED-NOSED", 64, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(108f, -220f), new Vector2(1000f, 80f), FontStyle.Bold, true, new Vector2(0f, 1f));
            UIText(mainGroup, "TitleGame", "( GAME )  RENDER", 46, GoldText, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(112f, -295f), new Vector2(900f, 60f), FontStyle.Bold, true, new Vector2(0f, 1f));
            UIText(mainGroup, "Tagline", "Outrun Santa. Escape to the Reindeer Refuge.", 30, IceBlue, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(112f, -360f), new Vector2(900f, 44f), FontStyle.Italic, true, new Vector2(0f, 1f));

            RectTransform mainPanel = UIRect("MainButtons", mainGroup, new Vector2(0f, 0.5f), new Vector2(110f, -120f), new Vector2(440f, 420f), new Vector2(0f, 0.5f));
            Button play = UIButton(mainPanel, "PlayButton", "PLAY", new Vector2(0f, 1f), new Vector2(220f, -45f), new Vector2(440f, 90f), menu.OnPlayPressed, 42);
            UIButton(mainPanel, "HowToPlayButton", "How to Play", new Vector2(0f, 1f), new Vector2(220f, -150f), new Vector2(440f, 80f), menu.OnHowToPlayPressed);
            UIButton(mainPanel, "SettingsButton", "Settings", new Vector2(0f, 1f), new Vector2(220f, -250f), new Vector2(440f, 80f), menu.OnSettingsPressed);
            UIButton(mainPanel, "ExitButton", "Exit", new Vector2(0f, 1f), new Vector2(220f, -350f), new Vector2(440f, 80f), menu.OnExitPressed);

            Text best = UIText(mainGroup, "BestResultText", "", 26, GoldText, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(110f, 60f), new Vector2(900f, 40f), FontStyle.Bold, true, new Vector2(0f, 0f));
            UIText(c, "Credits", "Original code, low-poly models and procedurally generated audio  |  Unity 6 + URP", 20, new Color(1f, 1f, 1f, 0.75f),
                TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-30f, 28f), new Vector2(1100f, 30f), FontStyle.Normal, true, new Vector2(1f, 0f));

            // How to play
            Image howTo = Panel("HowToPlayPanel", c, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 820f), PanelColor);
            UIText(howTo.transform, "Title", "HOW TO PLAY", 64, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(1100f, 90f), FontStyle.Bold, true, new Vector2(0.5f, 0.5f));
            UIText(howTo.transform, "Body",
                "It's Christmas Eve and Santa wants his favourite reindeer back in the sleigh harness.\n" +
                "Rudolph has other plans: <b>escape to the Reindeer Refuge</b> before Santa catches you!\n\n" +
                "<color=#FFD84A>WASD / Arrows</color>  Run (camera-relative)        <color=#FFD84A>Mouse</color>  Look around\n" +
                "<color=#FFD84A>SPACE</color>  Jump (hold for higher)              <color=#FFD84A>LEFT SHIFT</color>  Sprint (stamina)\n" +
                "<color=#FFD84A>LEFT CTRL / C</color>  Slide under low obstacles   <color=#FFD84A>Jump at a ledge</color>  Climb up\n" +
                "<color=#FFD84A>Q / Right Mouse</color>  Look back at Santa        <color=#FFD84A>ESC</color>  Pause\n\n" +
                "- Santa runs your exact path and gets faster each section: you have to sprint to stay ahead.\n" +
                "- Empty the stamina bar and you're exhausted until it refills. Up close Santa LUNGES; far behind he throws presents.\n" +
                "- In between he throws a <color=#FF6A6A>candy-cane HOOK</color> along a red line: jump, slide or sidestep it.\n" +
                "- Dark water, ice holes and chasms are deadly. Orange/red circles mean something is about to land.\n" +
                "- Collect <color=#FFD84A>golden bells</color> for points. Finish fast for a time bonus.\n" +
                "- Checkpoints let you continue after a mistake (small score penalty).",
                25, SoftWhite, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1080f, 560f), FontStyle.Normal, true, new Vector2(0.5f, 1f));
            Button howToBack = UIButton(howTo.transform, "BackButton", "Back", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(320f, 76f), menu.OnHowToPlayClosed);
            howTo.gameObject.SetActive(false);

            // Settings
            SettingsPanel settings = BuildSettingsPanel(c, out Button settingsBack);
            UnityEventTools.AddPersistentListener(settingsBack.onClick, menu.OnSettingsClosed);

            // Exit confirmation modal
            Image exitBlocker = Blocker("ExitConfirmPanel", c, 0.65f);
            Image exitBox = Panel("ExitBox", exitBlocker.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f), PanelColor);
            UIText(exitBox.transform, "Title", "Leave the North Pole?", 52, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(720f, 70f));
            UIText(exitBox.transform, "Body", "Are you sure you want to exit the game?", 30, SoftWhite, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(720f, 50f), FontStyle.Normal);
            UIButton(exitBox.transform, "ConfirmExitButton", "Yes, Exit", new Vector2(0.5f, 0f), new Vector2(-150f, 75f), new Vector2(260f, 80f), menu.OnExitConfirmed);
            Button cancel = UIButton(exitBox.transform, "CancelButton", "Cancel", new Vector2(0.5f, 0f), new Vector2(150f, 75f), new Vector2(260f, 80f), menu.OnExitCancelled);
            ColorBlock cancelColors = cancel.colors;
            cancelColors.normalColor = new Color(0.2f, 0.45f, 0.3f);
            cancelColors.highlightedColor = cancelColors.selectedColor = new Color(0.3f, 0.65f, 0.42f);
            cancel.colors = cancelColors;
            exitBlocker.gameObject.SetActive(false);

            Wire(menu, ("mainPanel", mainGroup.gameObject), ("settingsPanel", settings), ("howToPlayPanel", howTo.gameObject),
                ("exitConfirmPanel", exitBlocker.gameObject), ("bestResultText", best), ("playButton", play),
                ("howToPlayBackButton", howToBack), ("exitCancelButton", cancel));
        }
    }
}
