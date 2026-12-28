using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BotPack.Core;
using BotPack.Monetization;
using BotPack.UI;
using BotPack.Visuals;
using UnityEngine;

namespace BotPack.Gameplay
{
    public enum BoosterMode { None, Magnet, Grab }
    public enum PlayState { Playing, Win, Fail, Ad }

    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        [Header("Scene References")]
        public ConveyorTrack Conveyor;
        public Transform BoardRoot;
        public Transform BotsRoot;
        public Transform EffectsRoot;
        public GameUIController UI;

        [Header("Isometric Tuning")]
        public float TileWidth = 0.64f;
        public float TileHeight = 0.36f;
        public Vector2 BoardOrigin = new Vector2(0f, 1.35f);

        private RuntimeLevelData _level;
        private readonly Dictionary<Vector2Int, CubeView> _cubeViews = new Dictionary<Vector2Int, CubeView>();
        private readonly List<PodData> _slots = new List<PodData>();
        private readonly List<BotAgent> _bots = new List<BotAgent>();
        private readonly List<float> _recentClears = new List<float>();

        private bool _extraDockUnlocked;
        private float _feverTimer;
        private float _gridlockTimer;
        private int _pendingProjectiles;
        private int _lastWinCoins;
        private bool _winTripled;
        private BoosterMode _boosterMode = BoosterMode.None;
        private PlayState _state = PlayState.Playing;

        private class CubeView
        {
            public GameObject Go;
            public SpriteRenderer BaseRenderer;
            public SpriteRenderer IceRenderer;
            public SpriteRenderer ShadowRenderer;
            public CubeCell Cell;
        }

        private class BotAgent
        {
            public int PodUid;
            public string ColorKey;
            public float T;
            public float Cooldown;
            public float BobPhase;
            public GameObject Go;
        }

        public RuntimeLevelData CurrentLevel => _level;
        public IReadOnlyList<PodData> Slots => _slots;
        public bool ExtraDockUnlocked => _extraDockUnlocked;
        public int MaxSlots => _extraDockUnlocked ? 6 : 5;
        public BoosterMode ActiveBoosterMode => _boosterMode;
        public float FeverRemaining => _feverTimer;
        public float FeverProgress => _feverTimer > 0f ? _feverTimer / 6f : Mathf.Clamp01(_recentClears.Count / 3f);

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            SaveService.Load();
            StartLevel(SaveService.Data.level);
        }

        public void StartLevel(int levelNumber)
        {
            StopAllCoroutines();
            ClearContainer(BoardRoot);
            ClearContainer(BotsRoot);
            ClearContainer(EffectsRoot);
            _cubeViews.Clear();
            _slots.Clear();
            _bots.Clear();
            _recentClears.Clear();

            _extraDockUnlocked = false;
            _feverTimer = 0f;
            _gridlockTimer = 0f;
            _pendingProjectiles = 0;
            _winTripled = false;
            _boosterMode = BoosterMode.None;
            _state = PlayState.Playing;

            _level = LevelBuilder.Build(levelNumber);
            BuildIsometricBoard();
            AnalyticsService.LogLevelStart(levelNumber, _level.IsBoss);

            if (Conveyor != null) Conveyor.SetFeverVisual(false);
            if (UI != null)
            {
                UI.HideModals();
                UI.RefreshAll(this);
            }
        }

        private void BuildIsometricBoard()
        {
            // Adapt scale cleanly so larger boss levels still fit comfortably inside portrait screen
            float maxDim = Mathf.Max(_level.Rows, _level.Cols);
            float scaleFit = Mathf.Clamp(7.5f / maxDim, 0.72f, 1.15f);
            float tw = TileWidth * scaleFit;
            float th = TileHeight * scaleFit;

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            int idx = 0;

            for (int r = 0; r < _level.Rows; r++)
            {
                for (int c = 0; c < _level.Cols; c++)
                {
                    var cell = _level.Grid[r, c];
                    if (cell == null) continue;

                    // Classic 2D Isometric diamond projection
                    float wx = BoardOrigin.x + (c - r) * (tw * 0.5f);
                    float wy = BoardOrigin.y - (c + r) * (th * 0.5f) + (_level.Rows + _level.Cols) * (th * 0.25f);
                    minX = Mathf.Min(minX, wx);
                    maxX = Mathf.Max(maxX, wx);
                    minY = Mathf.Min(minY, wy);
                    maxY = Mathf.Max(maxY, wy);

                    var go = new GameObject($"Cube_{r}_{c}");
                    go.transform.SetParent(BoardRoot, false);
                    go.transform.position = new Vector3(wx, wy, 0f);
                    Vector3 finalScale = Vector3.one * (0.68f * scaleFit);
                    go.transform.localScale = finalScale;

                    int sortBase = 10 + (r + c) * 4;

                    var shadowGo = new GameObject("Shadow");
                    shadowGo.transform.SetParent(go.transform, false);
                    shadowGo.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                    shadowGo.transform.localScale = new Vector3(0.95f, 0.45f, 1f);
                    var shSr = shadowGo.AddComponent<SpriteRenderer>();
                    shSr.sprite = IsometricSpriteFactory.GetShadowCircle();
                    shSr.sortingOrder = sortBase - 1;

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = IsometricSpriteFactory.GetIsometricCube(cell.ColorKey);
                    sr.sortingOrder = sortBase;

                    SpriteRenderer iceSr = null;
                    if (cell.MaxHp >= 2)
                    {
                        var iceGo = new GameObject("Ice");
                        iceGo.transform.SetParent(go.transform, false);
                        iceGo.transform.localPosition = Vector3.zero;
                        iceGo.transform.localScale = Vector3.one * 1.04f;
                        iceSr = iceGo.AddComponent<SpriteRenderer>();
                        iceSr.sprite = IsometricSpriteFactory.GetIceOverlay();
                        iceSr.sortingOrder = sortBase + 1;
                    }

                    // Collider for Magnet Vacuum booster tapping
                    var col = go.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(0.9f, 0.9f);

                    _cubeViews[new Vector2Int(r, c)] = new CubeView
                    {
                        Go = go,
                        BaseRenderer = sr,
                        IceRenderer = iceSr,
                        ShadowRenderer = shSr,
                        Cell = cell
                    };

                    StartCoroutine(DelayedPop(go.transform, finalScale, idx * 0.012f));
                    idx++;
                }
            }

            if (Conveyor != null && minX < maxX)
            {
                Vector2 center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f - 0.06f);
                Conveyor.Configure(center, (maxX - minX) * 0.5f + 0.95f, (maxY - minY) * 0.5f + 0.85f);
            }
        }

        private IEnumerator DelayedPop(Transform tr, Vector3 scale, float delay)
        {
            tr.localScale = Vector3.zero;
            yield return new WaitForSeconds(delay);
            yield return TweenUtil.PopScale(tr, scale, 0.22f);
        }

        private void Update()
        {
            if (_state != PlayState.Playing || _level == null) return;

            HandleMagnetTap();

            bool feverActive = _feverTimer > 0f;
            if (feverActive)
            {
                _feverTimer = Mathf.Max(0f, _feverTimer - Time.deltaTime);
                if (_feverTimer <= 0f && Conveyor != null) Conveyor.SetFeverVisual(false);
            }
            else
            {
                float now = Time.unscaledTime;
                _recentClears.RemoveAll(t => now - t > 12f);
            }

            // Update VIP countdowns
            bool dockDirty = false;
            foreach (var p in _slots)
            {
                if (p.IsVip && p.VipTimeLeft > 0f)
                {
                    p.VipTimeLeft = Mathf.Max(0f, p.VipTimeLeft - Time.deltaTime);
                    dockDirty = true;
                }
            }

            float speedMult = (feverActive ? 2.2f : 1.0f) * (SaveService.Data.streak >= 2 ? 1.15f : 1.0f);
            bool anyMatched = false;

            foreach (var bot in _bots.ToList())
            {
                var pod = _slots.FirstOrDefault(s => s.Uid == bot.PodUid);
                if (pod == null || pod.Remaining <= 0) continue;

                bot.T = Mathf.Repeat(bot.T + Time.deltaTime * 0.24f * speedMult, 1f);
                bot.BobPhase += Time.deltaTime * 11f * speedMult;
                bot.Cooldown -= Time.deltaTime;

                Vector3 pos = Conveyor != null ? Conveyor.GetPoint(bot.T) : Vector3.zero;
                bot.Go.transform.position = pos + new Vector3(0f, Mathf.Sin(bot.BobPhase) * 0.04f, 0f);

                if (bot.Cooldown <= 0f && pod.Remaining > 0)
                {
                    var match = FindNearestExposedMatch(pos, bot.ColorKey);
                    if (match != null)
                    {
                        ExecuteCubePickup(bot, pod, match, feverActive);
                        bot.Cooldown = feverActive ? 0.14f : 0.24f;
                        anyMatched = true;
                        dockDirty = true;
                    }
                }
            }

            if (dockDirty && UI != null) UI.RefreshDock(this);
            if (UI != null) UI.RefreshFever(this);

            // Gridlock detection (strictly safe: waits 1.8s with zero exposed matches & zero flying cubes)
            bool allFull = _slots.Count >= MaxSlots;
            bool anyExposedColorMatches = _slots.Any(p => p.Remaining > 0 && HasAnyExposedCube(p.ColorKey));

            if (allFull && !anyExposedColorMatches && _pendingProjectiles == 0 && !anyMatched)
            {
                _gridlockTimer += Time.deltaTime;
                if (_gridlockTimer >= 1.8f) TriggerFail();
            }
            else
            {
                _gridlockTimer = Mathf.Max(0f, _gridlockTimer - Time.deltaTime * 2f);
            }

            if (_level.CollectedHp >= _level.TotalHp && _pendingProjectiles == 0)
            {
                TriggerWin();
            }
        }

        private void HandleMagnetTap()
        {
            if (_boosterMode != BoosterMode.Magnet || !Input.GetMouseButtonDown(0)) return;
            var cam = Camera.main;
            if (cam == null) return;

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            var hit = Physics2D.OverlapPoint(world);
            if (hit == null) return;

            foreach (var kv in _cubeViews)
            {
                if (kv.Value.Go == hit.gameObject && kv.Value.Cell.IsAlive)
                {
                    RunMagnetVacuum(kv.Value.Cell.ColorKey);
                    break;
                }
            }
        }

        public void TryDeployPod(int colIdx, int rowIdx)
        {
            if (_state != PlayState.Playing || _level == null) return;
            if (colIdx < 0 || colIdx >= 3 || rowIdx < 0 || rowIdx >= _level.Columns[colIdx].Count) return;

            bool isGrab = _boosterMode == BoosterMode.Grab;
            if (!isGrab && rowIdx != 0)
            {
                UI?.ShowToast("Only front row is unlocked (or use Crane!)");
                return;
            }

            var pod = _level.Columns[colIdx][rowIdx];
            var batch = new List<(int c, int r, PodData p)> { (colIdx, rowIdx, pod) };

            if (pod.LinkGroup != 0 && !isGrab)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (c == colIdx || _level.Columns[c].Count == 0) continue;
                    var partner = _level.Columns[c][0];
                    if (partner.LinkGroup == pod.LinkGroup)
                    {
                        batch.Add((c, 0, partner));
                    }
                }
                if (batch.Count < 2)
                {
                    UI?.ShowToast("Linked partner isn't at front row yet!");
                    return;
                }
            }

            if (_slots.Count + batch.Count > MaxSlots)
            {
                UI?.ShowToast(batch.Count > 1 ? "Need 2 free slots for linked pods!" : "Dock is full!");
                SoundManager.Instance?.PlayFail();
                return;
            }

            foreach (var item in batch.OrderByDescending(x => x.r))
            {
                _level.Columns[item.c].RemoveAt(item.r);
                item.p.IsMystery = false;
                _slots.Add(item.p);
                SpawnBot(item.p);
            }

            if (isGrab)
            {
                SaveService.Data.grabCount = Mathf.Max(0, SaveService.Data.grabCount - 1);
                SaveService.Save();
                _boosterMode = BoosterMode.None;
            }

            SoundManager.Instance?.PlayPodDrop();
            _gridlockTimer = 0f;
            UI?.RefreshAll(this);
        }

        private void SpawnBot(PodData pod)
        {
            var go = new GameObject($"Bot_{pod.Uid}");
            go.transform.SetParent(BotsRoot, false);
            float t = 0.5f + UnityEngine.Random.Range(-0.08f, 0.08f);
            go.transform.position = Conveyor != null ? Conveyor.GetPoint(t) : Vector3.zero;
            go.transform.localScale = Vector3.one * 0.52f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = IsometricSpriteFactory.GetBotSprite(pod.ColorKey);
            sr.sortingOrder = 120;

            _bots.Add(new BotAgent { PodUid = pod.Uid, ColorKey = pod.ColorKey, T = t, Cooldown = 0.08f, Go = go });
            StartCoroutine(TweenUtil.PopScale(go.transform, Vector3.one * 0.52f, 0.18f));
        }

        private CubeView FindNearestExposedMatch(Vector3 botPos, string colorKey)
        {
            CubeView best = null;
            float bestDist = 3.2f;
            foreach (var kv in _cubeViews)
            {
                var view = kv.Value;
                if (!view.Cell.IsAlive || !view.Cell.IsExposed || view.Cell.ColorKey != colorKey) continue;
                float d = Vector2.Distance(botPos, view.Go.transform.position);
                if (d < bestDist) { bestDist = d; best = view; }
            }
            return best;
        }

        private bool HasAnyExposedCube(string colorKey)
        {
            return _cubeViews.Values.Any(v => v.Cell.IsAlive && v.Cell.IsExposed && v.Cell.ColorKey == colorKey);
        }

        private void ExecuteCubePickup(BotAgent bot, PodData pod, CubeView view, bool isFever)
        {
            bool wasIce = view.Cell.Hp >= 2;
            view.Cell.Hp -= 1;
            pod.Remaining -= 1;
            _level.CollectedHp += 1;

            if (wasIce)
            {
                if (view.IceRenderer != null) Destroy(view.IceRenderer.gameObject);
                SoundManager.Instance?.PlayIceCrack();
                StartCoroutine(TweenUtil.PunchScale(view.Go.transform, view.Go.transform.localScale, 0.22f, 0.15f));
            }
            else
            {
                view.BaseRenderer.enabled = false;
                if (view.ShadowRenderer != null) view.ShadowRenderer.enabled = false;
                SoundManager.Instance?.PlayCubePop(isFever);
                LevelBuilder.RefreshExposure(_level);
            }

            SpawnProjectile(view.Go.transform.position, bot.Go.transform.position, GamePalette.Get(bot.ColorKey).Main, isFever);

            if (pod.Remaining <= 0) CompletePod(pod);
            UI?.RefreshHUD(this);
        }

        private void SpawnProjectile(Vector3 start, Vector3 end, Color color, bool isFever)
        {
            _pendingProjectiles++;
            var go = new GameObject("FlyCube");
            go.transform.SetParent(EffectsRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = IsometricSpriteFactory.GetWhiteCircle();
            sr.color = color;
            sr.sortingOrder = 140;
            go.transform.position = start;
            go.transform.localScale = Vector3.one * 0.28f;

            StartCoroutine(TweenUtil.FlyArc(go.transform, start, end, 0.45f, isFever ? 0.15f : 0.22f, () =>
            {
                _pendingProjectiles = Mathf.Max(0, _pendingProjectiles - 1);
                if (go != null) Destroy(go);
            }));
        }

        private void CompletePod(PodData pod)
        {
            _slots.RemoveAll(s => s.Uid == pod.Uid);
            var bot = _bots.FirstOrDefault(b => b.PodUid == pod.Uid);
            if (bot != null)
            {
                if (bot.Go != null) Destroy(bot.Go);
                _bots.Remove(bot);
            }

            if (pod.IsVip && pod.VipTimeLeft > 0f)
            {
                SaveService.Data.coins += 45;
                SaveService.Save();
                UI?.ShowToast("VIP Order Complete! +45 Coins");
            }

            float now = Time.unscaledTime;
            _recentClears.RemoveAll(t => now - t > 12f);
            _recentClears.Add(now);

            if (_recentClears.Count >= 3 && _feverTimer <= 0f)
            {
                _feverTimer = 6f;
                _recentClears.Clear();
                if (Conveyor != null) Conveyor.SetFeverVisual(true);
                SoundManager.Instance?.PlayFeverStart();
                UI?.ShowToast("TURBO FEVER! Speed x2.2!");
            }
            else
            {
                SoundManager.Instance?.PlayDroneLift();
            }

            _gridlockTimer = 0f;
            UI?.RefreshAll(this);
        }

        private void TriggerWin()
        {
            if (_state != PlayState.Playing) return;
            _state = PlayState.Win;
            SaveService.Data.streak += 1;
            _lastWinCoins = _level.IsBoss ? 110 : 50 + Mathf.Min(50, _level.LevelNumber * 3);
            int bolts = _level.IsBoss ? 2 : 1;
            SaveService.Data.coins += _lastWinCoins;
            SaveService.Data.bolts += bolts;
            SaveService.Save();

            SoundManager.Instance?.PlayWin();
            AnalyticsService.LogLevelWin(_level.LevelNumber, SaveService.Data.streak);
            UI?.ShowWinModal(_level.LevelNumber, _level.Name, _lastWinCoins, bolts, SaveService.Data.streak);
        }

        private void TriggerFail()
        {
            if (_state != PlayState.Playing) return;
            _state = PlayState.Fail;
            SoundManager.Instance?.PlayFail();
            AnalyticsService.LogLevelFail(_level.LevelNumber);
            UI?.ShowFailModal(SaveService.Data.streak);
        }

        // ---------- Boosters & Ads ----------
        public void RequestExtraDockAd()
        {
            if (_extraDockUnlocked || _state != PlayState.Playing) return;
            AdService.Instance.ShowRewarded("extra_dock_slot", "Unlock Extra Dock Slot (+1)", () =>
            {
                _extraDockUnlocked = true;
                _gridlockTimer = 0f;
                UI?.ShowToast("Extra Dock Slot Unlocked!");
                UI?.RefreshAll(this);
            });
        }

        public void TriggerBooster(string type)
        {
            if (_state != PlayState.Playing) return;
            int qty = GetBoosterCount(type);
            if (qty <= 0)
            {
                AdService.Instance.ShowRewarded($"free_booster_{type}", $"Free {type.ToUpper()} Booster", () =>
                {
                    AddBooster(type, 1);
                    UI?.ShowToast($"+1 {type.ToUpper()} Ready!");
                    UI?.RefreshAll(this);
                });
                return;
            }

            if (type == "shuffle")
            {
                SmartShuffleQueue();
                AddBooster("shuffle", -1);
                UI?.ShowToast("Queue Shuffled!");
                UI?.RefreshAll(this);
                return;
            }

            if (type == "magnet")
            {
                _boosterMode = _boosterMode == BoosterMode.Magnet ? BoosterMode.None : BoosterMode.Magnet;
                UI?.ShowToast(_boosterMode == BoosterMode.Magnet ? "Tap any cube to vacuum its color!" : "Cancelled");
            }
            else if (type == "grab")
            {
                _boosterMode = _boosterMode == BoosterMode.Grab ? BoosterMode.None : BoosterMode.Grab;
                UI?.ShowToast(_boosterMode == BoosterMode.Grab ? "Tap ANY pod in the queue!" : "Cancelled");
            }
            UI?.RefreshAll(this);
        }

        public void CancelBoosterMode()
        {
            _boosterMode = BoosterMode.None;
            UI?.RefreshAll(this);
        }

        private void SmartShuffleQueue()
        {
            var all = new List<PodData>();
            for (int c = 0; c < 3; c++) { all.AddRange(_level.Columns[c]); _level.Columns[c].Clear(); }

            var exposedColors = new HashSet<string>(_cubeViews.Values.Where(v => v.Cell.IsAlive && v.Cell.IsExposed).Select(v => v.Cell.ColorKey));
            all = all.OrderBy(p => exposedColors.Contains(p.ColorKey) ? 0 : 1).ThenBy(_ => UnityEngine.Random.value).ToList();

            for (int i = 0; i < all.Count; i++)
            {
                all[i].LinkGroup = 0;
                _level.Columns[i % 3].Add(all[i]);
            }
        }

        private void RunMagnetVacuum(string colorKey)
        {
            int cleared = 0;
            foreach (var v in _cubeViews.Values)
            {
                if (v.Cell.IsAlive && v.Cell.ColorKey == colorKey)
                {
                    cleared += v.Cell.Hp;
                    v.Cell.Hp = 0;
                    v.BaseRenderer.enabled = false;
                    if (v.IceRenderer != null) Destroy(v.IceRenderer.gameObject);
                    if (v.ShadowRenderer != null) v.ShadowRenderer.enabled = false;
                }
            }
            if (cleared == 0) return;
            _level.CollectedHp += cleared;
            LevelBuilder.RefreshExposure(_level);

            int rem = cleared;
            foreach (var p in _slots.Where(x => x.ColorKey == colorKey).ToList())
            {
                if (rem <= 0) break;
                int take = Mathf.Min(rem, p.Remaining);
                p.Remaining -= take; rem -= take;
                if (p.Remaining <= 0) CompletePod(p);
            }

            for (int c = 0; c < 3 && rem > 0; c++)
            {
                for (int r = _level.Columns[c].Count - 1; r >= 0 && rem > 0; r--)
                {
                    var p = _level.Columns[c][r];
                    if (p.ColorKey != colorKey) continue;
                    int take = Mathf.Min(rem, p.Remaining);
                    p.Remaining -= take; rem -= take;
                    if (p.Remaining <= 0)
                    {
                        if (p.LinkGroup != 0)
                        {
                            int lg = p.LinkGroup;
                            for (int cc = 0; cc < 3; cc++)
                                foreach (var o in _level.Columns[cc])
                                    if (o.LinkGroup == lg) o.LinkGroup = 0;
                        }
                        _level.Columns[c].RemoveAt(r);
                    }
                }
            }

            AddBooster("magnet", -1);
            _boosterMode = BoosterMode.None;
            SoundManager.Instance?.PlayFeverStart();
            UI?.ShowToast($"MAGNET! Cleared {cleared}");
            UI?.RefreshAll(this);
        }

        public void OnWinTripleCoinsAd()
        {
            if (_winTripled) return;
            AdService.Instance.ShowRewarded("level_complete_3x_coins", "Claim 3x Coin Bonus", () =>
            {
                _winTripled = true;
                SaveService.Data.coins += _lastWinCoins * 2;
                SaveService.Save();
                UI?.MarkWinTripled(_lastWinCoins * 3);
                UI?.RefreshHUD(this);
            });
        }

        public void OnNextLevelPressed()
        {
            UI?.HideModals();
            AdService.Instance.TryShowInterstitial("level_complete_next", () =>
            {
                SaveService.Data.level += 1;
                SaveService.Save();
                StartLevel(SaveService.Data.level);
            });
        }

        public void OnReviveAdPressed()
        {
            AdService.Instance.ShowRewarded("gridlock_revive", "Rescue (+1 Slot + Clear 3)", ExecuteRescue);
        }

        public void OnReviveCoinsPressed()
        {
            if (SaveService.Data.coins < 300) { UI?.ShowToast("Need 300 Coins!"); return; }
            SaveService.Data.coins -= 300;
            SaveService.Save();
            ExecuteRescue();
        }

        public void OnRetryPressed()
        {
            SaveService.Data.streak = 0;
            SaveService.Save();
            StartLevel(SaveService.Data.level);
        }

        private void ExecuteRescue()
        {
            _extraDockUnlocked = true;
            _state = PlayState.Playing;
            _gridlockTimer = 0f;
            UI?.HideModals();

            int freed = 0;
            foreach (var pod in _slots.ToList())
            {
                if (freed >= 3) break;
                foreach (var v in _cubeViews.Values)
                {
                    if (freed >= 3 || pod.Remaining <= 0) break;
                    if (!v.Cell.IsAlive || v.Cell.ColorKey != pod.ColorKey) continue;
                    v.Cell.Hp -= 1;
                    pod.Remaining -= 1;
                    _level.CollectedHp += 1;
                    freed++;
                    if (!v.Cell.IsAlive)
                    {
                        v.BaseRenderer.enabled = false;
                        if (v.IceRenderer != null) Destroy(v.IceRenderer.gameObject);
                        if (v.ShadowRenderer != null) v.ShadowRenderer.enabled = false;
                    }
                    if (pod.Remaining <= 0) CompletePod(pod);
                }
            }
            LevelBuilder.RefreshExposure(_level);
            UI?.ShowToast("Rescued! +1 Slot Unlocked!");
            UI?.RefreshAll(this);
        }

        private int GetBoosterCount(string type)
        {
            return type switch
            {
                "magnet" => SaveService.Data.magnetCount,
                "grab" => SaveService.Data.grabCount,
                "shuffle" => SaveService.Data.shuffleCount,
                _ => 0
            };
        }

        private void AddBooster(string type, int delta)
        {
            if (type == "magnet") SaveService.Data.magnetCount = Mathf.Max(0, SaveService.Data.magnetCount + delta);
            else if (type == "grab") SaveService.Data.grabCount = Mathf.Max(0, SaveService.Data.grabCount + delta);
            else if (type == "shuffle") SaveService.Data.shuffleCount = Mathf.Max(0, SaveService.Data.shuffleCount + delta);
            SaveService.Save();
        }

        private static void ClearContainer(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }
    }
}
