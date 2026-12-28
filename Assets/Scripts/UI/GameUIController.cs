using System;
using System.Collections;
using BotPack.Core;
using BotPack.Gameplay;
using BotPack.Monetization;
using BotPack.Visuals;
using UnityEngine;
using UnityEngine.UI;

namespace BotPack.UI
{
    /// <summary>
    /// Modern, high-contrast 2D Toy-Factory UI controller.
    /// Drives HUD pills, Fever ribbon, 5+1 elevated dock tray, 3-column glossy pod queue,
    /// bottom floating booster bar, and Win / Fail / MockAd modals.
    /// </summary>
    public class GameUIController : MonoBehaviour
    {
        [Header("Top HUD")]
        public Text LevelText;
        public GameObject BossBadge;
        public Text StreakText;
        public Text CoinText;
        public Text ProgressText;
        public Text SoundIconText;
        public Button SoundButton;

        [Header("Fever Ribbon")]
        public Image FeverFill;
        public Text FeverLabel;

        [Header("Containers")]
        public RectTransform DockContainer;
        public RectTransform QueueContainer;

        [Header("Boosters")]
        public Button MagnetBtn;
        public Text MagnetBadge;
        public Button GrabBtn;
        public Text GrabBadge;
        public Button ShuffleBtn;
        public Text ShuffleBadge;

        [Header("Toast")]
        public GameObject ToastPanel;
        public Text ToastText;

        [Header("Win Modal")]
        public GameObject WinModal;
        public Text WinTitleText;
        public Text WinCoinsText;
        public Text WinBoltsText;
        public Text WinStreakText;
        public Button WinTripleAdBtn;
        public Button NextLevelBtn;

        [Header("Fail Modal")]
        public GameObject FailModal;
        public GameObject StreakWarnBox;
        public Text StreakWarnText;
        public Button ReviveAdBtn;
        public Button ReviveCoinsBtn;
        public Button RetryBtn;

        [Header("Mock Ad Modal")]
        public GameObject MockAdModal;
        public Text MockAdTag;
        public Text MockAdBody;
        public Image MockAdProgress;
        public Button MockAdCloseBtn;

        private Coroutine _toastRoutine;
        private Action _pendingAdCallback;

        private void Start()
        {
            var gc = GameController.Instance;
            if (SoundButton != null)
            {
                SoundButton.onClick.AddListener(() =>
                {
                    SoundManager.Instance?.ToggleMute();
                    if (SoundIconText != null)
                        SoundIconText.text = (SoundManager.Instance != null && SoundManager.Instance.Muted) ? "MUTE" : "SFX";
                });
            }

            if (MagnetBtn != null) MagnetBtn.onClick.AddListener(() => gc?.TriggerBooster("magnet"));
            if (GrabBtn != null) GrabBtn.onClick.AddListener(() => gc?.TriggerBooster("grab"));
            if (ShuffleBtn != null) ShuffleBtn.onClick.AddListener(() => gc?.TriggerBooster("shuffle"));

            if (WinTripleAdBtn != null) WinTripleAdBtn.onClick.AddListener(() => gc?.OnWinTripleCoinsAd());
            if (NextLevelBtn != null) NextLevelBtn.onClick.AddListener(() => gc?.OnNextLevelPressed());

            if (ReviveAdBtn != null) ReviveAdBtn.onClick.AddListener(() => gc?.OnReviveAdPressed());
            if (ReviveCoinsBtn != null) ReviveCoinsBtn.onClick.AddListener(() => gc?.OnReviveCoinsPressed());
            if (RetryBtn != null) RetryBtn.onClick.AddListener(() => gc?.OnRetryPressed());

            if (MockAdCloseBtn != null)
            {
                MockAdCloseBtn.onClick.AddListener(() =>
                {
                    if (MockAdModal != null) MockAdModal.SetActive(false);
                    var cb = _pendingAdCallback;
                    _pendingAdCallback = null;
                    cb?.Invoke();
                });
            }

            if (AdService.Instance != null)
                AdService.Instance.OnMockAdRequested += HandleMockAd;
        }

        private void OnDestroy()
        {
            if (AdService.Instance != null)
                AdService.Instance.OnMockAdRequested -= HandleMockAd;
        }

        public void RefreshAll(GameController gc)
        {
            RefreshHUD(gc);
            RefreshFever(gc);
            RefreshDock(gc);
            RefreshQueue(gc);
            RefreshBoosters(gc);
        }

        public void RefreshHUD(GameController gc)
        {
            if (gc == null || gc.CurrentLevel == null) return;
            var save = SaveService.Data;
            if (LevelText != null) LevelText.text = $"LVL {gc.CurrentLevel.LevelNumber}";
            if (BossBadge != null) BossBadge.SetActive(gc.CurrentLevel.IsBoss);
            if (StreakText != null) StreakText.text = $"🔥 {save.streak}";
            if (CoinText != null) CoinText.text = $"{save.coins}";
            if (ProgressText != null) ProgressText.text = $"{gc.CurrentLevel.CollectedHp}/{gc.CurrentLevel.TotalHp}";
        }

        public void RefreshFever(GameController gc)
        {
            if (FeverFill != null) FeverFill.fillAmount = gc.FeverProgress;
            if (FeverLabel != null)
            {
                FeverLabel.text = gc.FeverRemaining > 0f
                    ? $"FEVER x2.2  {gc.FeverRemaining:0.0}s"
                    : "FEVER";
            }
        }

        public void RefreshDock(GameController gc)
        {
            if (DockContainer == null) return;
            ClearChildren(DockContainer);

            bool danger = gc.Slots.Count >= gc.MaxSlots;

            for (int i = 0; i < 6; i++)
            {
                if (i == 5 && !gc.ExtraDockUnlocked)
                {
                    var adSlot = UIStyleHelper.CreateGlossyButton(
                        DockContainer, "ExtraDockAD", "+1 SLOT\nAD",
                        GamePalette.Ink, GamePalette.Gold, 18, false
                    );
                    var outline = adSlot.gameObject.AddComponent<Outline>();
                    outline.effectColor = GamePalette.Gold;
                    outline.effectDistance = new Vector2(2f, -2f);
                    adSlot.onClick.AddListener(() => gc.RequestExtraDockAd());
                    continue;
                }

                if (i < gc.Slots.Count)
                {
                    var pod = gc.Slots[i];
                    var pal = GamePalette.Get(pod.ColorKey);
                    var card = UIStyleHelper.CreateRoundedPanel(DockContainer, $"Slot_{i}", pal.Main, true);

                    if (pod.IsVip && pod.VipTimeLeft > 0f)
                    {
                        var o = card.gameObject.AddComponent<Outline>();
                        o.effectColor = GamePalette.Gold;
                        o.effectDistance = new Vector2(3f, -3f);
                    }
                    else if (danger)
                    {
                        var o = card.gameObject.AddComponent<Outline>();
                        o.effectColor = GamePalette.Danger;
                        o.effectDistance = new Vector2(2.5f, -2.5f);
                    }

                    var num = UIStyleHelper.CreateLabel(card.transform, "Count", pod.Remaining.ToString(), 32, Color.white);
                    num.rectTransform.anchorMin = new Vector2(0, 0.25f);
                    num.rectTransform.anchorMax = new Vector2(1, 0.92f);
                    num.rectTransform.offsetMin = num.rectTransform.offsetMax = Vector2.zero;

                    var sym = UIStyleHelper.CreateLabel(card.transform, "Sym", pal.Symbol, 16, new Color(1, 1, 1, 0.9f));
                    sym.rectTransform.anchorMin = new Vector2(0, 0.05f);
                    sym.rectTransform.anchorMax = new Vector2(1, 0.35f);
                    sym.rectTransform.offsetMin = sym.rectTransform.offsetMax = Vector2.zero;

                    if (pod.IsVip && pod.VipTimeLeft > 0f)
                    {
                        var vip = UIStyleHelper.CreateRoundedPanel(card.transform, "VipTimer", GamePalette.Gold, false);
                        vip.rectTransform.anchorMin = new Vector2(0.08f, 0.8f);
                        vip.rectTransform.anchorMax = new Vector2(0.92f, 1.12f);
                        vip.rectTransform.offsetMin = vip.rectTransform.offsetMax = Vector2.zero;
                        var vt = UIStyleHelper.CreateLabel(vip.transform, "VT", $"VIP {Mathf.CeilToInt(pod.VipTimeLeft)}s", 13, GamePalette.Ink);
                        UIStyleHelper.Stretch(vt.rectTransform);
                    }
                }
                else
                {
                    var empty = UIStyleHelper.CreateRoundedPanel(DockContainer, $"Empty_{i}", new Color(1f, 1f, 1f, 0.45f), false);
                    var num = UIStyleHelper.CreateLabel(empty.transform, "Idx", (i + 1).ToString(), 20, new Color(0.15f, 0.2f, 0.3f, 0.22f));
                    UIStyleHelper.Stretch(num.rectTransform);
                }
            }
        }

        public void RefreshQueue(GameController gc)
        {
            if (QueueContainer == null || gc.CurrentLevel == null) return;
            ClearChildren(QueueContainer);

            for (int c = 0; c < 3; c++)
            {
                var colObj = new GameObject($"Col_{c}", typeof(RectTransform), typeof(VerticalLayoutGroup));
                colObj.transform.SetParent(QueueContainer, false);
                var vlg = colObj.GetComponent<VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                var list = gc.CurrentLevel.Columns[c];
                int visibleCount = Mathf.Min(3, list.Count);
                for (int r = 0; r < visibleCount; r++)
                {
                    int colCapture = c;
                    int rowCapture = r;
                    var pod = list[r];
                    bool isFront = r == 0;
                    bool isGrab = gc.ActiveBoosterMode == BoosterMode.Grab;

                    Color cardBg;
                    string labelText;
                    if (pod.IsMystery)
                    {
                        cardBg = GamePalette.Hex("#334459");
                        labelText = $"?  {pod.Remaining}";
                    }
                    else
                    {
                        var pal = GamePalette.Get(pod.ColorKey);
                        cardBg = isFront || isGrab ? pal.Main : Color.Lerp(pal.Main, new Color(0.75f, 0.72f, 0.68f), 0.32f);
                        labelText = $"{pod.Remaining}   {pal.Symbol}";
                    }

                    var btn = UIStyleHelper.CreateGlossyButton(colObj.transform, $"Pod_{c}_{r}", labelText, cardBg, Color.white, isFront ? 30 : 24, isFront);
                    var le = btn.gameObject.AddComponent<LayoutElement>();
                    le.preferredHeight = isFront ? 104f : 82f;
                    btn.onClick.AddListener(() => gc.TryDeployPod(colCapture, rowCapture));

                    if (isFront)
                    {
                        var rim = btn.gameObject.AddComponent<Outline>();
                        rim.effectColor = pod.IsVip ? GamePalette.Gold : new Color(1, 1, 1, 0.85f);
                        rim.effectDistance = new Vector2(2.5f, -2.5f);
                    }
                    else if (isGrab)
                    {
                        var rim = btn.gameObject.AddComponent<Outline>();
                        rim.effectColor = GamePalette.Gold;
                        rim.effectDistance = new Vector2(3f, -3f);
                    }

                    if (pod.LinkGroup != 0)
                    {
                        var link = UIStyleHelper.CreateRoundedPanel(btn.transform, "LinkBadge", GamePalette.Ink, false);
                        link.rectTransform.anchorMin = new Vector2(0.55f, 0.78f);
                        link.rectTransform.anchorMax = new Vector2(0.96f, 1.08f);
                        link.rectTransform.offsetMin = link.rectTransform.offsetMax = Vector2.zero;
                        var lt = UIStyleHelper.CreateLabel(link.transform, "LT", "LINKED", 12, GamePalette.ConveyorNeon);
                        UIStyleHelper.Stretch(lt.rectTransform);
                    }

                    if (pod.IsVip)
                    {
                        var vip = UIStyleHelper.CreateRoundedPanel(btn.transform, "VipBadge", GamePalette.Gold, false);
                        vip.rectTransform.anchorMin = new Vector2(0.05f, 0.78f);
                        vip.rectTransform.anchorMax = new Vector2(0.45f, 1.08f);
                        vip.rectTransform.offsetMin = vip.rectTransform.offsetMax = Vector2.zero;
                        var vt = UIStyleHelper.CreateLabel(vip.transform, "VT", "VIP 3x", 12, GamePalette.Ink);
                        UIStyleHelper.Stretch(vt.rectTransform);
                    }

                    if (pod.IsMystery && pod.MysteryHint != null && pod.MysteryHint.Length >= 2)
                    {
                        for (int h = 0; h < 2; h++)
                        {
                            var dot = new GameObject($"Hint_{h}", typeof(RectTransform), typeof(Image));
                            dot.transform.SetParent(btn.transform, false);
                            var img = dot.GetComponent<Image>();
                            img.sprite = IsometricSpriteFactory.GetWhiteCircle();
                            img.color = GamePalette.Get(pod.MysteryHint[h]).Main;
                            var rt = img.rectTransform;
                            rt.anchorMin = rt.anchorMax = new Vector2(0.18f + h * 0.14f, 0.22f);
                            rt.sizeDelta = new Vector2(18f, 18f);
                        }
                    }
                }
            }
        }

        public void RefreshBoosters(GameController gc)
        {
            var s = SaveService.Data;
            UpdateBadge(MagnetBadge, s.magnetCount);
            UpdateBadge(GrabBadge, s.grabCount);
            UpdateBadge(ShuffleBadge, s.shuffleCount);
            HighlightBooster(MagnetBtn, gc.ActiveBoosterMode == BoosterMode.Magnet);
            HighlightBooster(GrabBtn, gc.ActiveBoosterMode == BoosterMode.Grab);
        }

        private void UpdateBadge(Text txt, int qty)
        {
            if (txt == null) return;
            txt.text = qty > 0 ? qty.ToString() : "AD";
            if (txt.transform.parent != null && txt.transform.parent.TryGetComponent<Image>(out var bg))
                bg.color = qty > 0 ? GamePalette.Teal : GamePalette.Accent;
        }

        private void HighlightBooster(Button btn, bool active)
        {
            if (btn != null && btn.TryGetComponent<Image>(out var img))
                img.color = active ? GamePalette.Hex("#FFF1C2") : GamePalette.Surface;
        }

        public void ShowToast(string msg)
        {
            if (ToastPanel == null || ToastText == null) return;
            ToastText.text = msg;
            ToastPanel.SetActive(true);
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(HideToastAfter(1.9f));
        }

        private IEnumerator HideToastAfter(float s)
        {
            yield return new WaitForSecondsRealtime(s);
            if (ToastPanel != null) ToastPanel.SetActive(false);
        }

        public void HideModals()
        {
            if (WinModal != null) WinModal.SetActive(false);
            if (FailModal != null) FailModal.SetActive(false);
            if (MockAdModal != null) MockAdModal.SetActive(false);
        }

        public void ShowWinModal(int lvl, string name, int coins, int bolts, int streak)
        {
            if (WinTitleText != null) WinTitleText.text = $"LEVEL {lvl} CLEAR!";
            if (WinCoinsText != null) WinCoinsText.text = $"+{coins} Coins";
            if (WinBoltsText != null) WinBoltsText.text = $"+{bolts} Bolt";
            if (WinStreakText != null) WinStreakText.text = $"Streak: {streak}";
            if (WinTripleAdBtn != null)
            {
                WinTripleAdBtn.interactable = true;
                var l = WinTripleAdBtn.GetComponentInChildren<Text>();
                if (l != null) l.text = "WATCH AD  •  3x COINS";
            }
            if (WinModal != null) WinModal.SetActive(true);
        }

        public void MarkWinTripled(int totalCoins)
        {
            if (WinCoinsText != null) WinCoinsText.text = $"+{totalCoins} Coins";
            if (WinTripleAdBtn != null)
            {
                WinTripleAdBtn.interactable = false;
                var l = WinTripleAdBtn.GetComponentInChildren<Text>();
                if (l != null) l.text = "3x REWARD CLAIMED!";
            }
        }

        public void ShowFailModal(int streak)
        {
            if (StreakWarnBox != null) StreakWarnBox.SetActive(streak >= 2);
            if (StreakWarnText != null) StreakWarnText.text = $"Don't lose your {streak}-win streak!";
            if (FailModal != null) FailModal.SetActive(true);
        }

        private void HandleMockAd(string tag, string body, float duration, Action onComplete)
        {
            if (MockAdModal == null) { onComplete?.Invoke(); return; }
            _pendingAdCallback = onComplete;
            MockAdModal.SetActive(true);
            if (MockAdTag != null) MockAdTag.text = tag;
            if (MockAdBody != null) MockAdBody.text = body;
            if (MockAdCloseBtn != null) MockAdCloseBtn.gameObject.SetActive(false);
            StartCoroutine(AnimateMockAd(duration));
        }

        private IEnumerator AnimateMockAd(float dur)
        {
            float e = 0f;
            while (e < dur)
            {
                e += Time.unscaledDeltaTime;
                if (MockAdProgress != null) MockAdProgress.fillAmount = Mathf.Clamp01(e / dur);
                yield return null;
            }
            if (MockAdCloseBtn != null) MockAdCloseBtn.gameObject.SetActive(true);
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }
    }
}
