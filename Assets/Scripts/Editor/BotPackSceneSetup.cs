#if UNITY_EDITOR
using System.IO;
using BotPack.Core;
using BotPack.Gameplay;
using BotPack.Monetization;
using BotPack.UI;
using BotPack.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BotPack.EditorTools
{
    /// <summary>
    /// ONE-CLICK Scene Builder: BotPack -> Auto-Setup Full Game Scene
    /// Constructs a polished 2D Isometric camera, gradient stage, conveyor, HUD,
    /// dock tray, pod queue, boosters, and modals so you can hit PLAY immediately!
    /// </summary>
    public static class BotPackSceneSetup
    {
        [MenuItem("BotPack/Auto-Setup Full Game Scene", priority = 1)]
        public static void BuildFullScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera (Portrait 2D Isometric framing)
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 7.4f;
            cam.backgroundColor = GamePalette.BgBottom;
            cam.transform.position = new Vector3(0f, -0.3f, -10f);
            camGo.AddComponent<AudioListener>();

            // 2. Soft Vertical Studio Gradient Background
            var bgGo = new GameObject("StudioBackground");
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = IsometricSpriteFactory.GetBackgroundGradient();
            bgSr.sortingOrder = -50;
            bgGo.transform.position = new Vector3(0f, 0f, 5f);
            bgGo.transform.localScale = new Vector3(800f, 9f, 1f);

            // 3. Core Managers
            var sys = new GameObject("GameSystems");
            sys.AddComponent<SoundManager>();
            sys.AddComponent<AdService>();
            var gc = sys.AddComponent<GameController>();

            var conveyorGo = new GameObject("ConveyorTrack");
            gc.Conveyor = conveyorGo.AddComponent<ConveyorTrack>();
            gc.BoardRoot = new GameObject("BoardRoot").transform;
            gc.BotsRoot = new GameObject("BotsRoot").transform;
            gc.EffectsRoot = new GameObject("EffectsRoot").transform;

            // 4. EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // 5. High-DPI Responsive Portrait Canvas (1080 x 1920 reference)
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var ui = canvasGo.AddComponent<GameUIController>();
            gc.UI = ui;

            // --- Top HUD ---
            var topBar = CreateAnchorRect(canvasGo.transform, "TopHUD", new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.97f));
            var lvlCard = UIStyleHelper.CreateRoundedPanel(topBar, "LevelCard", GamePalette.Ink, false);
            SetAnchor(lvlCard.rectTransform, new Vector2(0f, 0.1f), new Vector2(0.28f, 0.9f));
            ui.LevelText = UIStyleHelper.CreateLabel(lvlCard.transform, "LevelText", "LVL 1", 34, Color.white);
            UIStyleHelper.Stretch(ui.LevelText.rectTransform);

            var bossObj = UIStyleHelper.CreateRoundedPanel(lvlCard.transform, "BossBadge", GamePalette.Danger, false);
            SetAnchor(bossObj.rectTransform, new Vector2(0.62f, 0.72f), new Vector2(1.06f, 1.15f));
            var bt = UIStyleHelper.CreateLabel(bossObj.transform, "BT", "BOSS", 16, Color.white);
            UIStyleHelper.Stretch(bt.rectTransform);
            ui.BossBadge = bossObj.gameObject;
            ui.BossBadge.SetActive(false);

            var streakCard = UIStyleHelper.CreateRoundedPanel(topBar, "StreakPill", GamePalette.Surface, false);
            SetAnchor(streakCard.rectTransform, new Vector2(0.31f, 0.14f), new Vector2(0.49f, 0.86f));
            ui.StreakText = UIStyleHelper.CreateLabel(streakCard.transform, "StreakTxt", "🔥 0", 28, GamePalette.Accent);
            UIStyleHelper.Stretch(ui.StreakText.rectTransform);

            var coinCard = UIStyleHelper.CreateRoundedPanel(topBar, "CoinPill", GamePalette.Surface, false);
            SetAnchor(coinCard.rectTransform, new Vector2(0.51f, 0.14f), new Vector2(0.71f, 0.86f));
            ui.CoinText = UIStyleHelper.CreateLabel(coinCard.transform, "CoinTxt", "200", 28, GamePalette.Ink);
            UIStyleHelper.Stretch(ui.CoinText.rectTransform);

            var progCard = UIStyleHelper.CreateRoundedPanel(topBar, "ProgressPill", new Color(0.12f, 0.18f, 0.25f, 0.1f), false);
            SetAnchor(progCard.rectTransform, new Vector2(0.73f, 0.14f), new Vector2(0.87f, 0.86f));
            ui.ProgressText = UIStyleHelper.CreateLabel(progCard.transform, "ProgTxt", "0/0", 24, GamePalette.Ink);
            UIStyleHelper.Stretch(ui.ProgressText.rectTransform);

            var sfxBtn = UIStyleHelper.CreateGlossyButton(topBar, "SoundBtn", "SFX", GamePalette.Surface, GamePalette.Ink, 22, false);
            SetAnchor(sfxBtn.GetComponent<RectTransform>(), new Vector2(0.89f, 0.14f), new Vector2(1f, 0.86f));
            ui.SoundButton = sfxBtn;
            ui.SoundIconText = sfxBtn.GetComponentInChildren<Text>();

            // --- Fever Ribbon ---
            var feverBg = UIStyleHelper.CreateRoundedPanel(canvasGo.transform, "FeverTrack", GamePalette.TrayBg, false);
            SetAnchor(feverBg.rectTransform, new Vector2(0.1f, 0.855f), new Vector2(0.9f, 0.885f));
            var feverFill = new GameObject("FeverFill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            feverFill.transform.SetParent(feverBg.transform, false);
            feverFill.sprite = IsometricSpriteFactory.GetRoundedSprite();
            feverFill.type = Image.Type.Filled;
            feverFill.fillMethod = Image.FillMethod.Horizontal;
            feverFill.fillAmount = 0f;
            feverFill.color = GamePalette.Accent;
            UIStyleHelper.Stretch(feverFill.rectTransform, 4, 4, 4, 4);
            ui.FeverFill = feverFill;
            ui.FeverLabel = UIStyleHelper.CreateLabel(feverBg.transform, "FeverLbl", "FEVER", 20, GamePalette.Ink);
            UIStyleHelper.Stretch(ui.FeverLabel.rectTransform);

            // --- Dock Tray (5 + 1 AD Slots) ---
            var dockTray = UIStyleHelper.CreateRoundedPanel(canvasGo.transform, "DockTray", GamePalette.TrayBg, false);
            SetAnchor(dockTray.rectTransform, new Vector2(0.03f, 0.34f), new Vector2(0.97f, 0.43f));
            var dockGrid = dockTray.gameObject.AddComponent<GridLayoutGroup>();
            dockGrid.padding = new RectOffset(14, 14, 12, 12);
            dockGrid.spacing = new Vector2(12, 0);
            dockGrid.cellSize = new Vector2(152, 134);
            dockGrid.childAlignment = TextAnchor.MiddleCenter;
            dockGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            dockGrid.constraintCount = 6;
            ui.DockContainer = dockTray.rectTransform;

            // --- Pod Queue (3 Columns) ---
            var queueArea = CreateAnchorRect(canvasGo.transform, "QueueArea", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.325f));
            var qGrid = queueArea.gameObject.AddComponent<GridLayoutGroup>();
            qGrid.spacing = new Vector2(18, 0);
            qGrid.cellSize = new Vector2(316, 360);
            qGrid.childAlignment = TextAnchor.UpperCenter;
            qGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            qGrid.constraintCount = 3;
            ui.QueueContainer = queueArea;

            // --- Floating Booster Bar ---
            var boostBar = UIStyleHelper.CreateRoundedPanel(canvasGo.transform, "BoosterBar", new Color(1f, 1f, 1f, 0.85f), false);
            SetAnchor(boostBar.rectTransform, new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.095f));
            var bLayout = boostBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            bLayout.padding = new RectOffset(16, 16, 10, 10);
            bLayout.spacing = 20;
            bLayout.childForceExpandWidth = true;
            bLayout.childForceExpandHeight = true;

            (ui.MagnetBtn, ui.MagnetBadge) = CreateBoosterButton(boostBar.transform, "MAGNET");
            (ui.GrabBtn, ui.GrabBadge) = CreateBoosterButton(boostBar.transform, "CRANE");
            (ui.ShuffleBtn, ui.ShuffleBadge) = CreateBoosterButton(boostBar.transform, "SHUFFLE");

            // --- Floating Toast ---
            var toast = UIStyleHelper.CreateRoundedPanel(canvasGo.transform, "Toast", GamePalette.Ink, false);
            SetAnchor(toast.rectTransform, new Vector2(0.12f, 0.78f), new Vector2(0.88f, 0.835f));
            ui.ToastText = UIStyleHelper.CreateLabel(toast.transform, "ToastTxt", "", 26, Color.white);
            UIStyleHelper.Stretch(ui.ToastText.rectTransform, 14, 14, 4, 4);
            ui.ToastPanel = toast.gameObject;
            ui.ToastPanel.SetActive(false);

            // --- Modals ---
            BuildWinModal(canvasGo.transform, ui);
            BuildFailModal(canvasGo.transform, ui);
            BuildMockAdModal(canvasGo.transform, ui);

            // Save Scene
            string scenesDir = "Assets/Scenes";
            if (!Directory.Exists(scenesDir)) Directory.CreateDirectory(scenesDir);
            string scenePath = $"{scenesDir}/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[BotPack] Scene created successfully at {scenePath}! Hit PLAY to test.");
        }

        private static (Button, Text) CreateBoosterButton(Transform parent, string title)
        {
            var btn = UIStyleHelper.CreateGlossyButton(parent, $"Btn_{title}", title, GamePalette.Surface, GamePalette.Ink, 24, true);
            var badgeBg = UIStyleHelper.CreateRoundedPanel(btn.transform, "Badge", GamePalette.Teal, false);
            SetAnchor(badgeBg.rectTransform, new Vector2(0.76f, 0.68f), new Vector2(1.04f, 1.12f));
            var badgeTxt = UIStyleHelper.CreateLabel(badgeBg.transform, "Qty", "1", 20, Color.white);
            UIStyleHelper.Stretch(badgeTxt.rectTransform);
            return (btn, badgeTxt);
        }

        private static void BuildWinModal(Transform canvas, GameUIController ui)
        {
            var overlay = CreateModalBackdrop(canvas, "WinModal");
            var card = UIStyleHelper.CreateRoundedPanel(overlay, "Card", GamePalette.BgTop, false);
            SetAnchor(card.rectTransform, new Vector2(0.09f, 0.27f), new Vector2(0.91f, 0.73f));

            ui.WinTitleText = UIStyleHelper.CreateLabel(card.transform, "Title", "LEVEL CLEAR!", 44, GamePalette.Ink);
            SetAnchor(ui.WinTitleText.rectTransform, new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.92f));

            ui.WinCoinsText = UIStyleHelper.CreateLabel(card.transform, "Coins", "+50 Coins", 32, GamePalette.Accent);
            SetAnchor(ui.WinCoinsText.rectTransform, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.72f));

            ui.WinBoltsText = UIStyleHelper.CreateLabel(card.transform, "Bolts", "+1 Bolt", 26, GamePalette.Teal);
            SetAnchor(ui.WinBoltsText.rectTransform, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.60f));

            ui.WinStreakText = UIStyleHelper.CreateLabel(card.transform, "Streak", "Streak: 1", 24, GamePalette.Muted);
            SetAnchor(ui.WinStreakText.rectTransform, new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.50f));

            ui.WinTripleAdBtn = UIStyleHelper.CreateGlossyButton(card.transform, "Btn3x", "WATCH AD  •  3x COINS", GamePalette.Accent, Color.white, 26);
            SetAnchor(ui.WinTripleAdBtn.GetComponent<RectTransform>(), new Vector2(0.1f, 0.22f), new Vector2(0.9f, 0.36f));

            ui.NextLevelBtn = UIStyleHelper.CreateGlossyButton(card.transform, "BtnNext", "NEXT LEVEL", GamePalette.Teal, Color.white, 28);
            SetAnchor(ui.NextLevelBtn.GetComponent<RectTransform>(), new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.19f));

            ui.WinModal = overlay.gameObject;
            ui.WinModal.SetActive(false);
        }

        private static void BuildFailModal(Transform canvas, GameUIController ui)
        {
            var overlay = CreateModalBackdrop(canvas, "FailModal");
            var card = UIStyleHelper.CreateRoundedPanel(overlay, "Card", GamePalette.BgTop, false);
            SetAnchor(card.rectTransform, new Vector2(0.09f, 0.24f), new Vector2(0.91f, 0.76f));

            var title = UIStyleHelper.CreateLabel(card.transform, "Title", "DOCK JAMMED!", 42, GamePalette.Danger);
            SetAnchor(title.rectTransform, new Vector2(0.08f, 0.79f), new Vector2(0.92f, 0.93f));

            var warnBox = UIStyleHelper.CreateRoundedPanel(card.transform, "StreakWarn", GamePalette.Hex("#FFE8EA"), false);
            SetAnchor(warnBox.rectTransform, new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.75f));
            ui.StreakWarnText = UIStyleHelper.CreateLabel(warnBox.transform, "Txt", "Don't lose your streak!", 22, GamePalette.Danger);
            UIStyleHelper.Stretch(ui.StreakWarnText.rectTransform, 10, 10, 4, 4);
            ui.StreakWarnBox = warnBox.gameObject;

            ui.ReviveAdBtn = UIStyleHelper.CreateGlossyButton(card.transform, "ReviveAd", "WATCH AD  •  +1 SLOT + CLEAR 3", GamePalette.Accent, Color.white, 24);
            SetAnchor(ui.ReviveAdBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.41f), new Vector2(0.92f, 0.56f));

            ui.ReviveCoinsBtn = UIStyleHelper.CreateGlossyButton(card.transform, "ReviveCoins", "RESCUE  •  300 COINS", GamePalette.Gold, GamePalette.Ink, 25);
            SetAnchor(ui.ReviveCoinsBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.37f));

            ui.RetryBtn = UIStyleHelper.CreateGlossyButton(card.transform, "Retry", "Restart Level", GamePalette.TrayBg, GamePalette.Ink, 24, false);
            SetAnchor(ui.RetryBtn.GetComponent<RectTransform>(), new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.18f));

            ui.FailModal = overlay.gameObject;
            ui.FailModal.SetActive(false);
        }

        private static void BuildMockAdModal(Transform canvas, GameUIController ui)
        {
            var overlay = CreateModalBackdrop(canvas, "MockAdModal");
            var card = UIStyleHelper.CreateRoundedPanel(overlay, "AdCard", GamePalette.Hex("#1A2433"), false);
            SetAnchor(card.rectTransform, new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.68f));

            ui.MockAdTag = UIStyleHelper.CreateLabel(card.transform, "Tag", "SIMULATED REWARDED VIDEO", 24, GamePalette.Gold);
            SetAnchor(ui.MockAdTag.rectTransform, new Vector2(0.08f, 0.75f), new Vector2(0.92f, 0.90f));

            ui.MockAdBody = UIStyleHelper.CreateLabel(card.transform, "Body", "Ad Preview...", 26, Color.white);
            SetAnchor(ui.MockAdBody.rectTransform, new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.72f));

            var barBg = UIStyleHelper.CreateRoundedPanel(card.transform, "BarBg", new Color(1, 1, 1, 0.18f), false);
            SetAnchor(barBg.rectTransform, new Vector2(0.1f, 0.30f), new Vector2(0.9f, 0.37f));
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(barBg.transform, false);
            fill.sprite = IsometricSpriteFactory.GetRoundedSprite();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.color = GamePalette.Teal;
            UIStyleHelper.Stretch(fill.rectTransform, 3, 3, 3, 3);
            ui.MockAdProgress = fill;

            ui.MockAdCloseBtn = UIStyleHelper.CreateGlossyButton(card.transform, "Claim", "CLAIM REWARD & CONTINUE", GamePalette.Teal, Color.white, 24);
            SetAnchor(ui.MockAdCloseBtn.GetComponent<RectTransform>(), new Vector2(0.1f, 0.08f), new Vector2(0.9f, 0.23f));
            ui.MockAdCloseBtn.gameObject.SetActive(false);

            ui.MockAdModal = overlay.gameObject;
            ui.MockAdModal.SetActive(false);
        }

        private static RectTransform CreateModalBackdrop(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.08f, 0.12f, 0.18f, 0.65f);
            UIStyleHelper.Stretch(img.rectTransform);
            return img.rectTransform;
        }

        private static RectTransform CreateAnchorRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            SetAnchor(rt, min, max);
            return rt;
        }

        private static void SetAnchor(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
