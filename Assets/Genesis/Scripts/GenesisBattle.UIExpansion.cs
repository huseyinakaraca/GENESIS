using System;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        // ---- Dynamic Ability Bar refs ----
        GameObject abilityBarGo;
        RectTransform energyFillRect;
        readonly RectTransform[] abilityHitRects = new RectTransform[AbilityCount];
        Text energyValueText;
        readonly Image[] abilityBtnBg = new Image[AbilityCount];
        readonly Image[] abilityBtnIcon = new Image[AbilityCount];
        readonly Image[] abilityReadyGlow = new Image[AbilityCount];
        readonly Text[] abilityCdText = new Text[AbilityCount];
        readonly Text[] abilityCostText = new Text[AbilityCount];
        readonly GameObject[] abilityCostObjects = new GameObject[AbilityCount];
        readonly GameObject[] abilityGlowObjects = new GameObject[AbilityCount];
        readonly GameObject[] abilityCooldownObjects = new GameObject[AbilityCount];
        readonly GameObject[] abilityCooldownLabels = new GameObject[AbilityCount];
        readonly RectTransform[] abilityCooldownRects = new RectTransform[AbilityCount];
        readonly string[] abilityTargetLabels = new string[AbilityCount];
        readonly int[] displayedCooldowns = new int[AbilityCount];
        Color[] abilityTints;
        string[] energyLabels, cooldownLabels;
        float displayedEnergyRatio;
        int displayedEnergy, displayedTargetHint;

        // ---- Target Priority Pill refs ----
        GameObject priorityBtnGo;
        Image priorityBtnBg;
        Text priorityBtnText;

        // ---- Main Menu extra button toast badge ----
        GameObject menuAchDot;
        int hudLastAchDotMask = -1;

        // ---- Wave Banner & Achievement Toast & Target Hint ----
        RectTransform waveBannerRt;
        Image waveBannerBg;
        Text waveBannerText;
        float waveBannerTimer;
        const float DefaultWaveBannerDuration = 1.65f;
        float waveBannerDuration;
        bool compactBossBanner;
        Color waveBannerTint = Color.white;

        RectTransform achToastRt;
        CanvasGroup achToastGroup;
        float achToastGap;
        Text achToastTitle;
        Text achToastSub;
        float achToastTimer;
        const float AchToastDuration = 3.2f;

        GameObject targetHintGo;
        Text targetHintText;

        // ---- Enhanced Results celebration ref ----
        RectTransform endRecordBadgeRt;
        float endCelebrateStart = -10f;

        // ---- Encyclopedia active tab (0..5) ----
        int encTab;

        readonly Color bioDanger = new Color(0.95f, 0.36f, 0.28f, 1f);
        readonly Color bioViolet = new Color(0.68f, 0.48f, 1f, 1f);
        readonly Color bioGreen = new Color(0.40f, 0.96f, 0.56f, 1f);
        readonly Color bioEnergy = new Color(0.24f, 0.92f, 1f, 1f);

        // ---- Ability Icon Helper (with safe fallback) ----

        public Sprite AbilityIcon(int idx)
        {
            if (visuals && visuals.abilityIcons != null && idx >= 0 && idx < visuals.abilityIcons.Length && visuals.abilityIcons[idx])
                return visuals.abilityIcons[idx];
            if (idx == 0) return UiIcon(12);
            if (idx == 1) return UiIcon(5);
            if (idx == 2) return UiIcon(13);
            if (idx == 3) return UiIcon(3);
            if (idx == 4) return UiIcon(6);
            if (idx == 5) return UiIcon(15);
            if (idx == 6) return UiIcon(2);
            if (idx == 7) return UiIcon(14);
            return UiIcon(idx);
        }

        Image UiAbilityIconImg(string name, Transform parent, int idx, Vector2 pos, float size, Color color)
        {
            var r = UiRect(name, parent, pos, Vector2.one * size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = AbilityIcon(idx);
            img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // ---- 1. Battle Ability Bar (flanks bottom core cleanly without blocking path) ----

        public void BuildAbilityBar(Transform barParent)
        {
            var view = barParent.GetComponent<GenesisAbilityHudView>();
            battleCoreValue = view ? view.coreValue : null;
            if (!view || view.slots == null || view.slots.Length != AbilityCount) return;

            abilityBarGo = view.abilityBar;
            energyFillRect = view.energyFill;
            energyValueText = view.energyValue;
            view.energyCaption.text = hudDesign.Caption(view.energyCaption, L("BİYO-ENERJİ", "BIO-ENERGY"));
            targetHintGo = view.targetHint;
            targetHintText = view.targetText;
            PrepareAbilityLabels();
            for (int i = 0; i < AbilityCount; i++)
            {
                int id = i;
                var slot = view.slots[i];
                abilityBtnBg[i] = slot.surface;
                abilityBtnIcon[i] = slot.icon;
                abilityCostText[i] = slot.cost;
                abilityCostObjects[i] = slot.cost.gameObject;
                slot.cost.text = AbilityCost(i).ToString();
                if (slot.button.transform.Find("Purpose") is RectTransform label && label.TryGetComponent<Text>(out var purpose))
                    purpose.text = hudDesign.Caption(purpose, ShortAbilityPurpose(i));
                abilityReadyGlow[i] = slot.readyGlow;
                abilityGlowObjects[i] = slot.readyGlow.gameObject;
                abilityCooldownRects[i] = slot.cooldown.rectTransform;
                abilityCooldownObjects[i] = slot.cooldown.gameObject;
                abilityCdText[i] = slot.seconds;
                abilityCooldownLabels[i] = slot.seconds.gameObject;
                abilityHitRects[i] = (RectTransform)slot.button.transform;
                GetOrAdd<TouchValve>(slot.button.gameObject);
                slot.button.onClick.AddListener(() => PressBattleAbility(id));
            }
            SyncAbilityBar();
        }

        void PressBattleAbility(int id)
        {
            if (phase != Phase.Battle || panel != "") return;
            bool acted = BeginOrCastAbility(id);
            if (acted && !AbilityRequiresTarget(id))
            {
                UpdateHUD();
                Notify(AbilityName(id) + " · " + AbilityPurpose(id));
            }
            SyncAbilityBar();
        }

        string ShortAbilityPurpose(int id) => id switch
        {
            0 => L("Hasar", "Damage"),
            1 => L("Yavaşlat", "Slow"),
            2 => L("Kalkan", "Shield"),
            3 => L("Güçlendir", "Boost"),
            _ => ""
        };

        string AbilityPurpose(int id) => id switch
        {
            0 => L("Bölgedeki düşmanlara hasar ver", "Damage enemies in an area"),
            1 => L("Bölgedeki düşmanları yavaşlat", "Slow enemies in an area"),
            2 => L("Çekirdeğe kalkan ekle", "Add a shield to the core"),
            3 => L("Savunmacıların atış hızını ve hasarını artır", "Boost defender fire rate and damage"),
            _ => ""
        };

        string HybridRole(int id) => id switch
        {
            0 => L("Zehir", "Poison"),
            1 => L("Hızlı atış", "Rapid fire"),
            2 => L("Yaralı düşmanlara ek hasar", "Extra damage to wounded enemies"),
            3 => L("Zehir ve çekirdek kalkanı", "Poison and core shield"),
            4 => L("Grup hasarı ve yavaşlatma", "Group damage and slowing"),
            5 => L("Yakın destek ve DNA", "Nearby support and DNA"),
            _ => ""
        };

        bool IsAbilityHudPress(Vector2 position)
        {
            if (!abilityBarGo || !abilityBarGo.activeInHierarchy) return false;
            foreach (var rect in abilityHitRects)
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, position))
                    return true;
            return false;
        }

        public void SyncAbilityBar()
        {
            if (!abilityBarGo) return;
            bool show = phase == Phase.Battle && panel == "";
            SetAbilityVisible(abilityBarGo, show);
            if (!show)
            {
                SetAbilityVisible(targetHintGo, false);
                return;
            }

            float ratio = Mathf.Clamp01(abilityEnergy / MaxAbilityEnergy);
            if (ratio != displayedEnergyRatio)
            {
                energyFillRect.localScale = new Vector3(ratio, 1f, 1f);
                displayedEnergyRatio = ratio;
            }

            int energy = Mathf.Clamp(Mathf.FloorToInt(abilityEnergy), 0, energyLabels.Length - 1);
            if (energy != displayedEnergy)
            {
                energyValueText.text = energyLabels[energy];
                displayedEnergy = energy;
            }

            float pulseGlow = 0.55f + 0.45f * Mathf.Sin(visualTime * 5.2f);
            for (int i = 0; i < AbilityCount; i++)
            {
                float cooldown = AbilityCooldownRemaining(i);
                bool ready = CanCastAbility(i);
                bool targeting = targetingAbility == i;
                Color tint = abilityTints[i];

                SetGraphicColor(abilityCostText[i], HudTint(abilityCostText[i], abilityEnergy >= AbilityCost(i) ? gold : new Color(1f, 0.5f, 0.46f)));

                SetAbilityVisible(abilityGlowObjects[i], ready || targeting);
                if (targeting)
                    SetGraphicColor(abilityReadyGlow[i], HudTint(abilityReadyGlow[i], new Color(1f, 0.84f, 0.28f, 0.38f + 0.25f * pulseGlow)));
                else if (ready)
                    SetGraphicColor(abilityReadyGlow[i], HudTint(abilityReadyGlow[i], new Color(tint.r, tint.g, tint.b, 0.18f + 0.16f * pulseGlow)));

                SetGraphicColor(abilityBtnBg[i], HudTint(abilityBtnBg[i], targeting
                    ? new Color(0.32f, 0.28f, 0.08f, 0.96f)
                    : ready ? Color.Lerp(bioSlate, tint, 0.19f) : new Color(.075f,.13f,.18f,1f)));
                SetGraphicColor(abilityBtnIcon[i], HudTint(abilityBtnIcon[i], targeting ? gold : ready ? tint : new Color(0.45f, 0.56f, 0.62f, 0.72f)));

                bool onCooldown = cooldown > .05f;
                SetAbilityVisible(abilityCooldownObjects[i], onCooldown);
                SetAbilityVisible(abilityCooldownLabels[i], onCooldown);
                SetAbilityVisible(abilityCostObjects[i], !onCooldown);
                if (!onCooldown) continue;

                float baseCooldown = Mathf.Max(.1f, AbilityBaseCooldown(i));
                abilityCooldownRects[i].localScale = new Vector3(1f, Mathf.Clamp01(cooldown / baseCooldown), 1f);
                int seconds = Mathf.CeilToInt(cooldown);
                if (seconds != displayedCooldowns[i])
                {
                    abilityCdText[i].text = seconds < cooldownLabels.Length ? cooldownLabels[seconds] : seconds + "s";
                    displayedCooldowns[i] = seconds;
                }
            }

            bool aim = targetingAbility >= 0 && targetingAbility < AbilityCount;
            if (aim && displayedTargetHint != targetingAbility)
                targetHintText.text = abilityTargetLabels[targetingAbility];
            displayedTargetHint = aim ? targetingAbility : -1;
            SetAbilityVisible(targetHintGo, aim);
        }

        static void SetAbilityVisible(GameObject element, bool visible)
        {
            if (element && element.activeSelf != visible) element.SetActive(visible);
        }

        void PrepareAbilityLabels()
        {
            if (energyLabels == null)
            {
                int maxEnergy = Mathf.RoundToInt(MaxAbilityEnergy);
                energyLabels = new string[maxEnergy + 1];
                string suffix = " / " + maxEnergy;
                for (int i = 0; i < energyLabels.Length; i++) energyLabels[i] = i + suffix;

                int maxCooldown = 0;
                for (int i = 0; i < AbilityCount; i++)
                    maxCooldown = Mathf.Max(maxCooldown, Mathf.CeilToInt(AbilityBaseCooldown(i)));
                cooldownLabels = new string[maxCooldown + 1];
                for (int i = 0; i < cooldownLabels.Length; i++) cooldownLabels[i] = i + "s";

                abilityTints = new[] { bioEnergy, new Color(0.55f, 0.79f, 0.91f), new Color(.56f,.83f,.74f), new Color(.74f,.83f,.54f) };
            }
            string hint = "  ·  " + L("Hedef için sahaya dokun", "Tap the arena to cast");
            for (int i = 0; i < AbilityCount; i++)
            {
                abilityTargetLabels[i] = AbilityPurpose(i) + hint;
                displayedCooldowns[i] = -1;
            }
            displayedEnergy = displayedTargetHint = -1;
            displayedEnergyRatio = -1f;
        }

        // ---- 2. Target Priority 1-Tap Pill (selected unit) ----

        public void BuildPriorityButton(Transform barParent)
        {
            if (!barParent) return;
            ClearDynamicChild(barParent, "DynamicPriorityButton");

            var bg = UiBox("DynamicPriorityButton", barParent, new Vector2(288f, -792f), new Vector2(300f, 74f), new Color(0.14f, 0.28f, 0.42f, 0.96f), true, true);
            priorityBtnGo = bg.gameObject;
            priorityBtnBg = bg;
            GetOrAdd<TouchValve>(bg.gameObject);
            var btn = GetOrAdd<Button>(bg.gameObject);
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                if (phase != Phase.Battle || selected < 0 || units == null || selected >= units.Length || units[selected] == null)
                    return;
                PlaySfx(SfxEvent.UiClick);
                CycleUnitPriority(selected);
                SyncPriorityButton(units[selected]);
            });

            UiAbilityIconImg("TargetIcon", bg.transform, 6, new Vector2(-112f, 0f), 38f, mint);
            priorityBtnText = UiText("Label", bg.transform, "", new Vector2(18f, 0f), new Vector2(216f, 56f), 26, white, TextAnchor.MiddleCenter, false);
            priorityBtnText.resizeTextForBestFit = true;
            priorityBtnText.resizeTextMinSize = 18;
            priorityBtnText.resizeTextMaxSize = 27;

            priorityBtnGo.SetActive(false);
        }

        void SyncPriorityButton(Unit u)
        {
            if (!priorityBtnGo) return;
            bool show = u != null && phase == Phase.Battle;
            priorityBtnGo.SetActive(show);
            if (!show) return;
            if (priorityBtnText)
                priorityBtnText.text = hudDesign.Caption(priorityBtnText, PriorityLabel(u.priority));
            if (priorityBtnBg)
            {
                switch (u.priority)
                {
                    case TargetPriority.Strongest: priorityBtnBg.color = HudTint(priorityBtnBg, new Color(0.36f, 0.22f, 0.44f, 0.96f)); break;
                    case TargetPriority.Nearest:   priorityBtnBg.color = HudTint(priorityBtnBg, new Color(0.16f, 0.36f, 0.34f, 0.96f)); break;
                    case TargetPriority.Last:      priorityBtnBg.color = HudTint(priorityBtnBg, new Color(0.32f, 0.28f, 0.16f, 0.96f)); break;
                    default:                       priorityBtnBg.color = HudTint(priorityBtnBg, new Color(0.14f, 0.28f, 0.42f, 0.96f)); break;
                }
            }
        }

        bool HasClaimableAchievement()
        {
            int count = AchievementCount();
            for (int i = 0; i < count; i++)
                if (IsAchievementUnlocked(i) && !IsAchievementClaimed(i)) return true;
            return false;
        }

        // ---- 4. Upgraded Biomes Panel (Locks, Difficulty, Endless, Strategy Hints) ----

        public void BuildBiomeProgressionUI()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicBiomes");

            var root = UiRect("DynamicBiomes", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            var bTitle = UiText("Title", root, L("Biyomlar", "Biomes"), new Vector2(0f, 836f), new Vector2(960f, 74f), 54, white, TextAnchor.MiddleCenter, true);
            bTitle.resizeTextForBestFit = true; bTitle.resizeTextMinSize = 36; bTitle.resizeTextMaxSize = 54;
            var bSub = UiText("Subtitle", root, L("Zorluk seç, biyom fethet veya Sonsuz Moda gir", "Pick difficulty, conquer biomes, or enter Endless"),
                new Vector2(0f, 774f), new Vector2(960f, 40f), 24, mint, TextAnchor.MiddleCenter, false);
            bSub.resizeTextForBestFit = true; bSub.resizeTextMinSize = 17; bSub.resizeTextMaxSize = 24;

            // Difficulty Selector Bar (Normal / Zor / Kâbus)
            var diffBar = UiBox("DifficultyBar", root, new Vector2(0f, 692f), new Vector2(940f, 82f), bioSlate, false, true);
            UiAbilityIconImg("DiffIcon", diffBar.transform, 7, new Vector2(-416f, 0f), 40f, difficulty == Difficulty.Nightmare ? bioDanger : difficulty == Difficulty.Hard ? bioAmberBright : mint);

            for (int d = 0; d < 3; d++)
            {
                Difficulty diff = (Difficulty)d;
                bool active = difficulty == diff;
                float x = -236f + d * 276f;
                Color dCol = d == 0 ? mint : d == 1 ? bioAmberBright : bioDanger;
                var pill = UiBox("Diff_" + d, diffBar.transform, new Vector2(x, 0f), new Vector2(258f, 68f),
                    active ? Color.Lerp(bioSlate, dCol, 0.42f) : bioLocked, true, true);
                GetOrAdd<TouchValve>(pill.gameObject);
                var b = GetOrAdd<Button>(pill.gameObject);
                b.targetGraphic = pill;
                b.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); difficulty = diff; uiDirty = true; });
                string multStr = "×" + GetDifficultyDef(d).rewardScale.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                var dl = UiText("Lbl", pill.transform, DifficultyName(diff) + "  " + multStr, Vector2.zero, new Vector2(246f, 52f), 23, active ? Color.white : new Color(0.68f, 0.78f, 0.84f), TextAnchor.MiddleCenter, active);
                dl.resizeTextForBestFit = true; dl.resizeTextMinSize = 17; dl.resizeTextMaxSize = 23;
            }

            // 3 Biome Cards (equal size 960x356, uniform 26px gap)
            for (int i = 0; i < 3; i++)
            {
                int biomeId = i;
                bool unlocked = IsBiomeUnlocked(i);
                float y = 340f - i * 382f;
                var board = Board(i);
                Color tone = board && board.channel ? board.channel.color : mint;
                tone.a = 1f;

                var card = UiBox("BiomeCard_" + i, root, new Vector2(0f, y), new Vector2(960f, 356f),
                    unlocked ? Color.Lerp(bioSlate, tone, 0.14f) : bioLocked, false, true);

                // Preview strip
                Sprite bgArt = visuals ? visuals.GetBiomeBg(i) : Landscape(i);
                if (bgArt)
                {
                    var preview = UiBox("Preview", card.transform, new Vector2(-344f, 0f), new Vector2(220f, 304f),
                        unlocked ? Color.white : new Color(0.26f, 0.30f, 0.36f, 0.7f), false, false);
                    preview.sprite = bgArt;
                    preview.preserveAspect = false;
                }

                // Biome title
                var bNameTxt = UiText("Name", card.transform, RegionName(i), new Vector2(68f, 126f), new Vector2(560f, 48f), 34, unlocked ? white : new Color(0.62f, 0.70f, 0.76f), TextAnchor.MiddleLeft, unlocked);
                bNameTxt.resizeTextForBestFit = true;
                bNameTxt.resizeTextMinSize = 22;
                bNameTxt.resizeTextMaxSize = 34;

                 if (unlocked)
                {
                    var enmTxt = UiText("Enemies", card.transform, L("Tehditler: ", "Threats: ") + BiomeEnemiesHint(i), new Vector2(118f, 57f), new Vector2(660f, 66f), 24, new Color(0.84f, 0.92f, 0.94f), TextAnchor.MiddleLeft, false);
                    enmTxt.resizeTextForBestFit = true; enmTxt.resizeTextMinSize = 15; enmTxt.resizeTextMaxSize = 24;
                    var tipTxt = UiText("Hint", card.transform, L("İpucu: ", "Tip: ") + BiomeStrategyHint(i), new Vector2(118f, -17f), new Vector2(660f, 62f), 23, mint, TextAnchor.MiddleLeft, false);
                    tipTxt.resizeTextForBestFit = true; tipTxt.resizeTextMinSize = 15; tipTxt.resizeTextMaxSize = 23;

                    // Campaign play button
                    var playBtn = UiBox("Play_" + i, card.transform, new Vector2(-42f, -110f), new Vector2(360f, 76f),
                        Color.Lerp(bioTeal, tone, 0.35f), true, true);
                    GetOrAdd<TouchValve>(playBtn.gameObject);
                    var pb = GetOrAdd<Button>(playBtn.gameObject);
                    pb.targetGraphic = playBtn;
                    pb.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); endlessMode = false; PickRegion(biomeId); });
                    UiIconImg("PlayIcon", playBtn.transform, 1, new Vector2(-128f, 0f), 36f, gold);
                    var plLbl = UiText("Lbl", playBtn.transform, L("Başla", "Start"), new Vector2(18f, 0f), new Vector2(280f, 56f), 24, Color.white, TextAnchor.MiddleCenter, true);
                    plLbl.resizeTextForBestFit = true; plLbl.resizeTextMinSize = 17; plLbl.resizeTextMaxSize = 24;

                    // Endless mode button
                    var endBtn = UiBox("Endless_" + i, card.transform, new Vector2(302f, -110f), new Vector2(290f, 76f),
                        new Color(0.24f, 0.16f, 0.40f, 0.96f), true, true);
                    GetOrAdd<TouchValve>(endBtn.gameObject);
                    var eb = GetOrAdd<Button>(endBtn.gameObject);
                    eb.targetGraphic = endBtn;
                    eb.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); StartEndless(biomeId); });
                    UiAbilityIconImg("InfIcon", endBtn.transform, 5, new Vector2(-98f, 0f), 38f, bioViolet);
                    var endLbl = UiText("Lbl", endBtn.transform, L("Sonsuz Mod", "Endless"), new Vector2(20f, 0f), new Vector2(206f, 56f), 24, Color.white, TextAnchor.MiddleCenter, false);
                    endLbl.resizeTextForBestFit = true; endLbl.resizeTextMinSize = 17; endLbl.resizeTextMaxSize = 24;
                }
                else
                {
                    UiIconImg("LockIcon", card.transform, 13, new Vector2(-344f, 0f), 84f, gold);
                    var lt = UiText("LockTitle", card.transform, L("KİLİTLİ BİYOM", "LOCKED BIOME"), new Vector2(118f, 16f), new Vector2(640f, 44f), 30, gold, TextAnchor.MiddleLeft, true);
                    lt.resizeTextForBestFit = true; lt.resizeTextMinSize = 20; lt.resizeTextMaxSize = 30;
                    var lr = UiText("LockReq", card.transform, BiomeUnlockCondition(i), new Vector2(118f, -44f), new Vector2(640f, 72f), 24, white, TextAnchor.MiddleLeft, false);
                    lr.resizeTextForBestFit = true; lr.resizeTextMinSize = 16; lr.resizeTextMaxSize = 24;
                }
            }

            BuildBackPill(root, -820f, () => { panel = ""; uiDirty = true; });
        }

        // ---- 5. Permanent Core Upgrades Panel (6 branches inside Evolution menu) ----

        public void BuildPermanentUpgradesUI()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicUpgrades");

            var root = UiRect("DynamicUpgrades", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            var uTitle = UiText("Title", root, L("Çekirdek gelişimi", "Core evolution"),
                new Vector2(0f, 832f), new Vector2(980f, 74f), 48, white, TextAnchor.MiddleCenter, true);
            uTitle.resizeTextForBestFit = true; uTitle.resizeTextMinSize = 32; uTitle.resizeTextMaxSize = 48;
            var uSamples = UiText("Samples", root, save.samples + L(" örnek", " samples") + " / " + L("Toplam seviye: ", "Total level: ") + TotalUpgradeLevels() + "/26",
                new Vector2(0f, 766f), new Vector2(920f, 42f), 28, gold, TextAnchor.MiddleCenter, false);
            uSamples.resizeTextForBestFit = true; uSamples.resizeTextMinSize = 18; uSamples.resizeTextMaxSize = 28;

            int[] iconMap = { 13, 0, 2, 3, 6, 15 };
            for (int b = 0; b < 6; b++)
            {
                int branchId = b;
                int col = b % 2;
                int row = b / 2;
                float x = (col == 0 ? -246f : 246f);
                float y = 384f - row * 390f;

                int lv = GetUpgradeLevel(b);
                int maxLv = UpgradeMaxLevel(b);
                bool maxed = lv >= maxLv;
                int cost = UpgradeCost(b);
                bool canBuy = CanBuyUpgrade(b);

                var card = UiBox("Upgrade_" + b, root, new Vector2(x, y), new Vector2(464f, 364f),
                    maxed ? new Color(0.14f, 0.34f, 0.28f, 0.96f) : bioSlate, false, true);

                var iconBox = UiBox("IconBg", card.transform, new Vector2(-162f, 108f), new Vector2(78f, 78f),
                    maxed ? new Color(0.22f, 0.56f, 0.44f, 0.95f) : bioTeal, false, true);
                if (b == 1 || b == 4 || b == 2)
                    UiAbilityIconImg("Icon", iconBox.transform, b == 1 ? 0 : b == 2 ? 2 : 6, Vector2.zero, 48f, maxed ? gold : mint);
                else
                    UiIconImg("Icon", iconBox.transform, iconMap[b], Vector2.zero, 48f, maxed ? gold : mint);

                var titleTxt = UiText("Title", card.transform, UpgradeTitle(b), new Vector2(46f, 118f), new Vector2(316f, 52f), 28, white, TextAnchor.MiddleLeft, false);
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 20;
                titleTxt.resizeTextMaxSize = 29;
                UiText("LvBadge", card.transform, "Lv " + lv + " / " + maxLv, new Vector2(46f, 74f), new Vector2(316f, 34f), 23, maxed ? bioGreen : gold, TextAnchor.MiddleLeft, false);

                // Segmented level pips
                float pipStart = -182f;
                float pipStep = 364f / Mathf.Max(1, maxLv);
                for (int p = 0; p < maxLv; p++)
                {
                    UiBox("Pip_" + p, card.transform, new Vector2(pipStart + pipStep * (p + 0.5f), 30f),
                        new Vector2(Mathf.Max(22f, pipStep - 12f), 14f), p < lv ? (maxed ? bioGreen : mint) : bioOff, false, false);
                }

                var uDesc = UiText("Desc", card.transform, UpgradeDesc(b), new Vector2(0f, -34f), new Vector2(420f, 84f), 23, new Color(0.84f, 0.94f, 0.92f), TextAnchor.MiddleCenter, false);
                uDesc.resizeTextForBestFit = true; uDesc.resizeTextMinSize = 16; uDesc.resizeTextMaxSize = 23;

                var buyBtn = UiBox("Buy", card.transform, new Vector2(0f, -124f), new Vector2(404f, 74f),
                    maxed ? bioOff : canBuy ? new Color(0.16f, 0.54f, 0.48f, 0.98f) : bioLocked, !maxed, true);
                if (!maxed)
                {
                    GetOrAdd<TouchValve>(buyBtn.gameObject);
                    var bb = GetOrAdd<Button>(buyBtn.gameObject);
                    bb.targetGraphic = buyBtn;
                    bb.onClick.AddListener(() =>
                    {
                        if (BuyUpgrade(branchId))
                        {
                            PlaySfx(SfxEvent.Evolve);
                            uiDirty = true;
                        }
                        else
                        {
                            PlaySfx(SfxEvent.UiClick);
                            Notify(L("Yetersiz örnek", "Not enough samples"));
                        }
                    });
                }
                string btnLbl = maxed ? L("MAKSİMUM SEVİYE", "MAX LEVEL") : L("Geliştir  ·  ", "Upgrade  ·  ") + cost + L(" örnek", " samples");
                var bl = UiText("BuyLbl", buyBtn.transform, btnLbl, Vector2.zero, new Vector2(384f, 56f), 24, maxed ? mint : canBuy ? Color.white : new Color(0.68f, 0.76f, 0.80f), TextAnchor.MiddleCenter, canBuy);
                bl.resizeTextForBestFit = true; bl.resizeTextMinSize = 17; bl.resizeTextMaxSize = 24;
            }

            BuildBackPill(root, -820f, () => { panel = ""; branch = -1; uiDirty = true; });
        }

        // ---- 6. Achievements Panel (Scrollable 22 GENESIS achievements + one-time claim) ----

        float? achievementScrollAfterClaim;

        void RestoreAchievementScroll()
        {
            if (!achievementScrollAfterClaim.HasValue) return;
            float position = achievementScrollAfterClaim.Value;
            achievementScrollAfterClaim = null;
            if (panel != "achievements" || !premiumPageRoot) return;
            var viewport = premiumPageRoot.Find("AchScroll");
            if (!viewport || !viewport.TryGetComponent<ScrollRect>(out var scroll)) return;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = position;
        }

        public void BuildAchievementsUI()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicAchievements");

            var root = UiRect("DynamicAchievements", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            int total = AchievementCount();
            int unlockedCount = 0;
            int claimableCount = 0;
            for (int i = 0; i < total; i++)
            {
                if (IsAchievementUnlocked(i))
                {
                    unlockedCount++;
                    if (!IsAchievementClaimed(i)) claimableCount++;
                }
            }

            UiText("Title", root, L("Başarımlar", "Achievements"), new Vector2(0f, 836f), new Vector2(960f, 74f), 50, white, TextAnchor.MiddleCenter, true);
            string sumLine = unlockedCount + " / " + total + L(" Açıldı", " Unlocked") + "   ·   " + save.samples + L(" örnek", " samples");
            if (claimableCount > 0) sumLine += "   ·   " + claimableCount + L(" Ödül hazır!", " Ready!");
            UiText("Summary", root, sumLine, new Vector2(0f, 772f), new Vector2(960f, 40f), 25, claimableCount > 0 ? bioAmberBright : gold, TextAnchor.MiddleCenter, false);

            // ScrollRect container
            var scrollGo = UiRect("AchScroll", root, new Vector2(0f, 16f), new Vector2(1000f, 1410f));
            var maskImg = scrollGo.gameObject.AddComponent<Image>();
            maskImg.color = new Color(0f, 0f, 0f, 0.02f);
            scrollGo.gameObject.AddComponent<RectMask2D>();
            var sr = scrollGo.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 36f;

            const float rowH = 148f;
            const float gap = 14f;
            float contentH = total * (rowH + gap) + 24f;
            var listRt = UiRect("Content", scrollGo, Vector2.zero, new Vector2(980f, contentH));
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = Vector2.zero;
            sr.content = listRt;
            sr.viewport = scrollGo;

            for (int i = 0; i < total; i++)
            {
                int achId = i;
                bool unlocked = IsAchievementUnlocked(i);
                bool claimed = IsAchievementClaimed(i);
                int prog = AchievementProgress(i);
                int target = Mathf.Max(1, AchievementTarget(i));
                int rew = AchievementReward(i);

                float y = -12f - i * (rowH + gap) - rowH * 0.5f;
                Color cardCol = claimed ? new Color(0.08f, 0.22f, 0.20f, 0.94f)
                    : unlocked ? new Color(0.16f, 0.34f, 0.26f, 0.98f)
                    : bioSlate;
                var row = UiBox("Ach_" + i, listRt, new Vector2(0f, y), new Vector2(960f, rowH), cardCol, false, true);
                row.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                row.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                row.rectTransform.anchoredPosition = new Vector2(0f, y);

                var badge = UiBox("Badge", row.transform, new Vector2(-406f, 0f), new Vector2(88f, 88f),
                    claimed ? bioTeal : unlocked ? new Color(0.46f, 0.34f, 0.10f, 0.95f) : bioLocked, false, true);
                UiAbilityIconImg("Trophy", badge.transform, 4, Vector2.zero, 52f, unlocked ? gold : new Color(0.46f, 0.56f, 0.62f));

                var an = UiText("Name", row.transform, AchievementTitle(i), new Vector2(-60f, 34f), new Vector2(540f, 40f), 27, unlocked ? white : new Color(0.76f, 0.84f, 0.88f), TextAnchor.MiddleLeft, unlocked && !claimed);
                an.resizeTextForBestFit = true; an.resizeTextMinSize = 18; an.resizeTextMaxSize = 27;
                var ad = UiText("Desc", row.transform, AchievementDesc(i), new Vector2(-60f, -4f), new Vector2(540f, 36f), 23, new Color(0.72f, 0.86f, 0.88f), TextAnchor.MiddleLeft, false);
                ad.resizeTextForBestFit = true; ad.resizeTextMinSize = 16; ad.resizeTextMaxSize = 23;

                // Progress bar
                var barTrack = UiBox("ProgTrack", row.transform, new Vector2(-120f, -42f), new Vector2(420f, 16f), bioOff, false, false);
                var barFill = UiBox("ProgFill", barTrack.transform, new Vector2(-210f, 0f), new Vector2(420f, 16f), unlocked ? bioGreen : mint, false, false);
                barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
                barFill.rectTransform.anchoredPosition = new Vector2(-210f, 0f);
                barFill.rectTransform.localScale = new Vector3(Mathf.Clamp01((float)prog / target), 1f, 1f);
                UiText("ProgTxt", row.transform, Mathf.Min(prog, target) + " / " + target, new Vector2(154f, -42f), new Vector2(120f, 26f), 19, mint, TextAnchor.MiddleLeft, false);

                // Claim / Claimed / Locked button
                bool canClaim = unlocked && !claimed;
                var actionBg = UiBox("StateBtn", row.transform, new Vector2(360f, 0f), new Vector2(198f, 78f),
                    canClaim ? new Color(0.86f, 0.56f, 0.14f, 0.98f) : claimed ? bioTeal : bioLocked, canClaim, true);
                if (canClaim)
                {
                    GetOrAdd<TouchValve>(actionBg.gameObject);
                    var b = GetOrAdd<Button>(actionBg.gameObject);
                    b.targetGraphic = actionBg;
                    b.onClick.AddListener(() =>
                    {
                        if (ClaimAchievement(achId))
                        {
                            achievementScrollAfterClaim = Mathf.Clamp01(sr.verticalNormalizedPosition);
                            PlaySfx(SfxEvent.Achievement);
                            uiDirty = true;
                        }
                    });
                }
                string stateLbl = canClaim ? L("Al  +", "Claim +") + rew : claimed ? L("Alındı", "Claimed") : "+" + rew + L(" örnek", " smp");
                var sl = UiText("Lbl", actionBg.transform, stateLbl, Vector2.zero, new Vector2(184f, 54f), 22, canClaim ? Color.white : claimed ? mint : new Color(0.68f, 0.76f, 0.80f), TextAnchor.MiddleCenter, canClaim);
                sl.resizeTextForBestFit = true; sl.resizeTextMinSize = 16; sl.resizeTextMaxSize = 22;
            }

            BuildBackPill(root, -826f, () => { panel = ""; uiDirty = true; });
        }

        // ---- 7. 6-Tab Bio-Encyclopedia ----

        public void BuildEncyclopediaUI()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicEncyclopedia");

            var root = UiRect("DynamicEncyclopedia", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            UiText("Title", root, L("Biyoansiklopedi", "Bio-encyclopedia"),
                new Vector2(0f, 838f), new Vector2(980f, 70f), 46, white, TextAnchor.MiddleCenter, true);

            // 6 Tabs (2 rows of 3 for comfortable thumb targets!)
            string[] tabLabels = save.english
                ? new[] { "Defenders (6)", "Hybrids (6)", "Enemies (5)", "Mini-Boss (6)", "Bosses (3)", "Abilities (4)" }
                : new[] { "Savunma (6)", "Melezler (6)", "Düşman (5)", "Mini-Boss (6)", "Bosslar (3)", "Yetenek (4)" };

            for (int t = 0; t < 6; t++)
            {
                int tid = t;
                int col = t % 3;
                int row = t / 3;
                float x = (col - 1) * 324f;
                float y = 749f - row * 77f;
                bool active = encTab == t;
                var tabBg = UiBox("Tab_" + t, root, new Vector2(x, y), new Vector2(306f, 67f),
                    active ? bioTeal : bioSlate, true, true);
                GetOrAdd<TouchValve>(tabBg.gameObject);
                var b = GetOrAdd<Button>(tabBg.gameObject);
                b.targetGraphic = tabBg;
                b.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); encTab = tid; uiDirty = true; });
                var tl = UiText("Lbl", tabBg.transform, tabLabels[t], Vector2.zero, new Vector2(292f, 48f), 22, active ? Color.white : new Color(0.70f, 0.84f, 0.86f), TextAnchor.MiddleCenter, active);
                tl.resizeTextForBestFit = true; tl.resizeTextMinSize = 16; tl.resizeTextMaxSize = 22;
            }

            // Content Scroll Area
            var scrollGo = UiRect("EncScroll", root, new Vector2(0f, -66f), new Vector2(1000f, 1280f));
            var maskImg = scrollGo.gameObject.AddComponent<Image>();
            maskImg.color = new Color(0f, 0f, 0f, 0.02f);
            scrollGo.gameObject.AddComponent<RectMask2D>();
            var sr = scrollGo.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 36f;

            int count = encTab == 0 ? 6 : encTab == 1 ? 6 : encTab == 2 ? 5 : encTab == 3 ? 6 : encTab == 4 ? 3 : 4;
            const float cardH = 266f;
            const float gap = 18f;
            float contentH = count * (cardH + gap) + 28f;
            var listRt = UiRect("Content", scrollGo, Vector2.zero, new Vector2(980f, contentH));
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = Vector2.zero;
            sr.content = listRt;
            sr.viewport = scrollGo;

            for (int i = 0; i < count; i++)
            {
                float y = -14f - i * (cardH + gap) - cardH * 0.5f;
                BuildEncyclopediaCard(listRt, encTab, i, y, cardH);
            }

            BuildBackPill(root, -826f, () => { panel = ""; uiDirty = true; });
        }

        void BuildEncyclopediaCard(Transform parent, int tab, int idx, float y, float h)
        {
            string title = "";
            string lore = "";
            string statsLine = "";
            string counterLine = "";
            Sprite portrait = null;
            bool discovered = true;

            if (tab == 0)
            {
                bool ok = species != null && idx < species.Length && species[idx];
                var sp = ok ? species[idx] : null;
                title = ok ? (save.english ? sp.englishName : sp.turkishName) : "—";
                portrait = visuals ? visuals.GetTowerTier(idx, 2) : (cells != null && idx < cells.Length ? cells[idx] : null);
                statsLine = ok ? sp.cost + " DNA  ·  " + L("Hasar ", "DMG ") + sp.damage.ToString("0.#") + "  ·  " + L("Menzil ", "RNG ") + sp.range.ToString("0.#") : "";
                lore = SpeciesTraitLine(idx, sp);
                counterLine = idx == 0 ? L("Güçlü: Tek hedef  ·  Zayıf: Kalabalık sürü", "Strong: Single target  ·  Weak: Dense swarms")
                    : idx == 1 ? L("Güçlü: Zırhlı & Alan  ·  Zayıf: Yavaş atış", "Strong: Armored and groups  ·  Weak: Slow fire rate")
                    : idx == 2 ? L("Güçlü: Hızlılar & Yavaşlatma  ·  Zayıf: Düşük hasar", "Strong: Swift & Slow  ·  Weak: Lower raw damage")
                    : idx == 3 ? L("Güçlü: Zırhlı ve bosslara zehir  ·  Zayıf: Tek hedef", "Strong: Poison vs armored and bosses  ·  Weak: Single target")
                    : idx == 4 ? L("Güçlü: Sürü imha  ·  Zayıf: Zırhlı tanklar", "Strong: Swarm clear  ·  Weak: Armored tanks")
                    : L("Güçlü: Kalkan ve yakın destek  ·  Zayıf: Düşük saldırı", "Strong: Shield and nearby support  ·  Weak: Low attack damage");
            }
            else if (tab == 1)
            {
                discovered = (save.hybrids & (1 << idx)) != 0;
                title = discovered ? HybridName(idx) : "???";
                portrait = visuals ? visuals.GetHybrid(idx) : (idx < 3 ? MixedArt(idx) : null);
                statsLine = discovered ? HybridRole(idx) : L("Biyoarşivde oluşturma yolunu gör.", "See how to create it in the Bioarchive.");
                lore = discovered ? HybridNote(idx) : L("Bu canlıyı henüz keşfetmedin.", "You have not discovered this defender yet.");
                counterLine = discovered ? L("Eş seviyede iki aynı melez birleşebilir.", "Two equal-tier matching hybrids can merge further.") : L("Keşfedilmedi", "Undiscovered");
            }
            else if (tab == 2)
            {
                discovered = (save.discoveredEnemiesMask & (1 << idx)) != 0 || save.best > 0;
                string[] eTr = { "Standart Sürüklenen", "Hızlı Akıntıcı", "Zırhlı Kabuk", "Ağır Leviatan", "Sürü Parçacığı" };
                string[] eEn = { "Standard Drifter", "Swift Runner", "Armored Carapace", "Heavy Brute", "Swarm Shard" };
                title = save.english ? eEn[idx] : eTr[idx];
                int visIdx = idx == 1 ? 1 : idx == 4 ? 2 : (idx == 2 || idx == 3) ? 3 : 0;
                portrait = visuals ? visuals.GetEnemy(region, visIdx) : (cells != null && cells.Length > 3 ? cells[3] : null);
                string[] st = save.english
                    ? new[] { "HP x1.0  ·  Speed x1.0", "HP x0.71  ·  Speed x1.52", "HP x1.0  ·  Armor 45% resist", "HP x2.15  ·  2 Core DMG", "HP x0.49  ·  Tight waves" }
                    : new[] { "Can x1.0  ·  Hız x1.0", "Can x0.71  ·  Hız x1.52", "Can x1.0  ·  %45 Zırh", "Can x2.15  ·  2 Çekirdek Hasarı", "Can x0.49  ·  Kalabalık sürü" };
                string[] lr = save.english
                    ? new[] { "Balanced cellular threat drifting along the current.", "Fast runner slipping past slow un-chilled defenses.", "Hard outer membrane reducing non-piercing hits.", "Dense apex-class carrier causing heavy core damage.", "Fragile colony swarm meant to overwhelm single shots." }
                    : new[] { "Akıntıda ilerleyen dengeli hücresel tehdit.", "Yavaşlatılmamış savunmalardan hızla sıyrılır.", "Zırh delmeyen atışları azaltan sert kabuk.", "Çekirdeğe yüksek hasar veren ağır taşıyıcı.", "Tek hedefli savunmaları bunaltan hızlı sürü." };
                string[] ct = save.english
                    ? new[] { "Counter: Any balanced colony.", "Counter: Vesper / ChronoSpore slow.", "Counter: Spor Zırhı / Venom pierce.", "Counter: Venom poison and Aster.", "Counter: Burst blasts or Bio-Pulse." }
                    : new[] { "Karşı: Dengeli koloni.", "Karşı: Vesper / KronoSpor yavaşlatma.", "Karşı: Spor Zırhı / Venom delme.", "Karşı: Venom zehir + Aster.", "Karşı: Burst alan / BiyoDarbe." };
                statsLine = st[idx]; lore = lr[idx]; counterLine = ct[idx];
            }
            else if (tab == 3)
            {
                int mbBiome = idx / 2;
                int mbVar = idx % 2;
                discovered = (save.discoveredBossesMask & (1 << idx)) != 0 || GetBiomeBestWave(mbBiome) >= (mbVar == 0 ? 4 : 6);
                title = MiniBossName(mbBiome, mbVar);
                portrait = visuals ? visuals.GetMiniBoss(mbBiome, mbVar) : null;
                statsLine = RegionName(mbBiome) + "  ·  " + (mbVar == 0 ? L("Dalga 4", "Wave 4") : L("Dalga 6", "Wave 6"));
                lore = mbBiome == 0 ? L("Akıntı Hamlesi ile anlık hızlanarak savunmayı zorlar.", "Surges rapidly along the current to pressure lines.")
                    : mbBiome == 1 ? L("Termal Kabuk açarak delici olmayan hasarı %45 azaltır.", "Hardens shell reducing non-piercing damage by 45%.")
                    : L("Kristal Kalkan üretir ve yenilenir (kırılabilir).", "Generates a regenerating crystal shield.");
                counterLine = mbBiome == 0 ? L("Karşı: Vesper/ChronoSpore ile durdur.", "Counter: Slow with Vesper/ChronoSpore.")
                    : mbBiome == 1 ? L("Karşı: Spor Zırhı & Venom delici hasar.", "Counter: Spor & Venom armor pierce.")
                    : L("Karşı: Yüksek DPS & BiyoDarbe ile kalkan kır.", "Counter: Use rapid damage or Bio-Pulse to break the shield.");
            }
            else if (tab == 4)
            {
                discovered = IsBiomeClearedOn(idx, Difficulty.Normal) || IsBiomeClearedOn(idx, Difficulty.Hard) || IsBiomeClearedOn(idx, Difficulty.Nightmare) || (save.discoveredBossesMask & (1 << (6 + idx))) != 0;
                string[] bNames = { L("Abisal Leviatan", "Abyssal Leviathan"), L("Volkanik Titan", "Volcanic Titan"), L("Kristal Hükümdar", "Crystal Sovereign") };
                title = bNames[idx];
                portrait = visuals ? visuals.GetBoss(idx) : null;
                statsLine = RegionName(idx) + "  ·  " + L("Final Dalga 8", "Final Wave 8");
                lore = L("Şok dalgası ile çekirdek kalkanına/canına saldırır. Ulaşırsa çekirdek düşer!", "Launches periodic shockwaves at core; instant loss if it reaches the nucleus!");
                counterLine = L("Karşı: Çekirdek Kalkanı + Zehir/Büyüme + seviye 3-4 melezler.", "Counter: Core Shield + Venom/Overgrowth + Tier 3-4 hybrids.");
            }
            else
            {
                title = AbilityName(idx);
                portrait = AbilityIcon(idx);
                statsLine = L("Maliyet: ", "Cost: ") + AbilityCost(idx) + "  ·  " + L("Bekleme: ", "CD: ") + AbilityBaseCooldown(idx).ToString("0") + "s" + (AbilityRequiresTarget(idx) ? L("  ·  Hedefli", "  ·  Targeted") : L("  ·  Anlık", "  ·  Instant"));
                lore = AbilityDesc(idx);
                counterLine = idx == 0 ? L($"Sürülere +%{Mathf.RoundToInt((bioPulseSwarmMultiplier - 1f) * 100f)} hasar; bosslarda max %{Mathf.RoundToInt(bioPulseBossMaxHpRatio * 100f)} can limiti.", $"+{Mathf.RoundToInt((bioPulseSwarmMultiplier - 1f) * 100f)}% vs Swarm; capped at {Mathf.RoundToInt(bioPulseBossMaxHpRatio * 100f)}% boss max HP.")
                    : idx == 1 ? L("Vesper yavaşlatmasıyla birikmez (en yüksek alınır).", "Non-stacking with Vesper slow (uses strongest).")
                    : idx == 2 ? L($"Kalkan toplamda en fazla {MaxCoreShield} olur.", $"Globally capped at {MaxCoreShield} total shields.")
                    : L($"Ateş hızı ×{overgrowthSpeedMult:0.##}, hasar ×{overgrowthDamageMult:0.##} ({overgrowthDuration:0.#} sn).", $"Fire rate x{overgrowthSpeedMult:0.##}, damage x{overgrowthDamageMult:0.##} ({overgrowthDuration:0.#}s).");
            }

            var card = UiBox("Enc_" + tab + "_" + idx, parent, new Vector2(0f, y), new Vector2(960f, h), discovered ? bioSlate : bioLocked, false, true);
            card.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            card.rectTransform.anchoredPosition = new Vector2(0f, y);

            // Portrait frame
            var pf = UiBox("PortraitFrame", card.transform, new Vector2(-366f, 0f), new Vector2(180f, 180f),
                discovered ? bioTeal : bioLocked, false, true);
            if (portrait)
            {
                var pImg = UiBox("Portrait", pf.transform, Vector2.zero, new Vector2(142f, 142f),
                    discovered ? (tab == 5 ? bioEnergy : Color.white) : new Color(0.10f, 0.14f, 0.18f, 0.9f), false, false);
                pImg.sprite = portrait;
                pImg.preserveAspect = true;
            }
            if (!discovered)
                UiIconImg("Lock", pf.transform, 13, new Vector2(58f, 58f), 42f, gold);

            var ecTitle = UiText("Title", card.transform, title, new Vector2(106f, 88f), new Vector2(690f, 44f), 31, discovered ? white : new Color(0.70f, 0.78f, 0.82f), TextAnchor.MiddleLeft, discovered);
            ecTitle.resizeTextForBestFit = true; ecTitle.resizeTextMinSize = 20; ecTitle.resizeTextMaxSize = 31;
            var ecStats = UiText("Stats", card.transform, statsLine, new Vector2(106f, 44f), new Vector2(690f, 34f), 22, gold, TextAnchor.MiddleLeft, false);
            ecStats.resizeTextForBestFit = true; ecStats.resizeTextMinSize = 16; ecStats.resizeTextMaxSize = 22;
            var ecLore = UiText("Lore", card.transform, lore, new Vector2(106f, -14f), new Vector2(690f, 72f), 24, new Color(0.84f, 0.94f, 0.94f), TextAnchor.MiddleLeft, false);
            ecLore.resizeTextForBestFit = true; ecLore.resizeTextMinSize = 16; ecLore.resizeTextMaxSize = 24;
            var ecCount = UiText("Counter", card.transform, counterLine, new Vector2(106f, -84f), new Vector2(690f, 49f), 23, mint, TextAnchor.MiddleLeft, false);
            ecCount.resizeTextForBestFit = true; ecCount.resizeTextMinSize = 16; ecCount.resizeTextMaxSize = 23;
        }

        // ---- 8. Enhanced Victory / Defeat Summary (Rich stats + MVP + Personal Record Celebration) ----

        public void BuildEnhancedEndUI(bool won)
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicEndStats");

            var root = UiRect("DynamicEndStats", content, Vector2.zero, new Vector2(1080f, 1920f));
            Color tone = won ? mint : bioDanger;
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            // Header badge
            string modeTag = endlessMode ? L("  ·  SONSUZ MOD", "  ·  ENDLESS") : "  ·  " + DifficultyName(difficulty);
            UiText("Region", root, RegionName(region) + modeTag, new Vector2(0f, 842f), new Vector2(960f, 42f), 28, tone, TextAnchor.MiddleCenter, false);
            var headTxt = UiText("Headline", root, won ? L("Koloni yaşadı", "Colony survived") : L("Çekirdek düştü", "Core lost"),
                new Vector2(0f, 772f), new Vector2(960f, 80f), 58, white, TextAnchor.MiddleCenter, true);
            headTxt.resizeTextForBestFit = true; headTxt.resizeTextMinSize = 36; headTxt.resizeTextMaxSize = 58;

            // Personal record celebration pill
            endRecordBadgeRt = null;
            if (stats.isNewBestWave || stats.isNewBestEndless)
            {
                var rec = UiBox("RecordBadge", root, new Vector2(0f, 700f), new Vector2(540f, 52f), new Color(0.86f, 0.56f, 0.14f, 0.98f), false, true);
                endRecordBadgeRt = rec.rectTransform;
                endCelebrateStart = visualTime;
                UiAbilityIconImg("Star", rec.transform, 4, new Vector2(-224f, 0f), 34f, Color.white);
                UiText("Lbl", rec.transform, stats.isNewBestEndless ? L("YENİ SONSUZ REKORU!", "NEW ENDLESS RECORD!") : L("YENİ KİŞİSEL REKOR!", "NEW PERSONAL RECORD!"),
                    new Vector2(14f, 0f), new Vector2(440f, 44f), 24, Color.white, TextAnchor.MiddleCenter, true);
            }

            // MVP Species card
            int mvpIdx = TopSpeciesIndex();
            float mvpDmg = TopSpeciesDamage();
            var mvpCard = UiBox("MvpCard", root, new Vector2(0f, 526f), new Vector2(940f, 240f), Color.Lerp(bioSlate, tone, 0.16f), false, true);
            Sprite mvpSp = (mvpIdx >= 0 && visuals) ? visuals.GetTowerTier(mvpIdx, 3) : (mvpIdx >= 0 && cells != null && mvpIdx < cells.Length ? cells[mvpIdx] : heart);
            if (mvpSp)
            {
                var mvpImg = UiBox("MvpPortrait", mvpCard.transform, new Vector2(-334f, 0f), new Vector2(180f, 180f), Color.white, false, false);
                mvpImg.sprite = mvpSp;
                mvpImg.preserveAspect = true;
            }
            string mvpName = (mvpIdx >= 0 && species != null && mvpIdx < species.Length && species[mvpIdx])
                ? (save.english ? species[mvpIdx].englishName : species[mvpIdx].turkishName)
                : L("Yok", "None");
            UiText("MvpHdr", mvpCard.transform, L("MVP SAVUNMACI", "MVP DEFENDER"), new Vector2(114f, 68f), new Vector2(640f, 34f), 24, gold, TextAnchor.MiddleLeft, false);
            var mvpNameTxt = UiText("MvpName", mvpCard.transform, mvpName, new Vector2(114f, 18f), new Vector2(640f, 52f), 42, white, TextAnchor.MiddleLeft, true);
            mvpNameTxt.resizeTextForBestFit = true; mvpNameTxt.resizeTextMinSize = 26; mvpNameTxt.resizeTextMaxSize = 42;
            var mvpDmgTxt = UiText("MvpDmg", mvpCard.transform, L("Toplam hasar: ", "Damage dealt: ") + Mathf.RoundToInt(mvpDmg) + "   ·   " + L("Savaş hasarı: ", "Total DMG: ") + Mathf.RoundToInt(stats.totalDamage),
                new Vector2(114f, -44f), new Vector2(640f, 38f), 24, mint, TextAnchor.MiddleLeft, false);
            mvpDmgTxt.resizeTextForBestFit = true; mvpDmgTxt.resizeTextMinSize = 17; mvpDmgTxt.resizeTextMaxSize = 24;

            // 2x5 detailed stat grid
            var gridCard = UiBox("StatsGrid", root, new Vector2(0f, 128f), new Vector2(940f, 500f), bioSlate, false, true);
            int mins = Mathf.FloorToInt(stats.battleDuration / 60f);
            int secs = Mathf.FloorToInt(stats.battleDuration % 60f);
            string durStr = mins + ":" + secs.ToString("D2");

            (string lbl, string val, Color col)[] cellsData =
            {
                (L("Dalga", "Wave"), wave + (endlessMode ? " (∞)" : " / " + TotalWaves), tone),
                (L("Kalan Çekirdek", "Core HP"), Mathf.Max(0, hp) + (shield > 0 ? " (+" + shield + ")" : ""), hp > 0 ? bioGreen : bioDanger),
                (L("Elenen Düşman", "Enemies Killed"), stats.enemiesKilled.ToString(), white),
                (L("Mini / Final Boss", "Mini / Final Boss"), stats.miniBossKills + " / " + stats.bossKills, gold),
                (L("Birleşme / Melez", "Merges / Hybrids"), stats.mergesMade + " / " + stats.hybridsCreated, mint),
                (L("Yetenek / Geri Dönüşüm", "Abilities / Recycles"), stats.abilitiesUsed + " / " + stats.unitsRecycled, bioEnergy),
                (L("Kazanılan DNA", "DNA Earned"), stats.dnaEarned.ToString(), gold),
                (L("Harcanan DNA", "DNA Spent"), stats.dnaSpent.ToString(), white),
                (L("Süre", "Duration"), durStr, mint),
                (L("Hasarsız Çekirdek", "Flawless Core"), stats.tookCoreDamage ? L("Hayır", "No") : L("Evet!", "Yes!"), stats.tookCoreDamage ? new Color(0.75f, 0.80f, 0.82f) : bioGreen),
            };

            for (int i = 0; i < cellsData.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? -224f : 224f;
                float cy = 192f - row * 94f;
                var gl = UiText("Lbl_" + i, gridCard.transform, cellsData[i].lbl, new Vector2(cx, cy + 16f), new Vector2(400f, 28f), 21, new Color(0.66f, 0.82f, 0.86f), TextAnchor.MiddleCenter, false);
                gl.resizeTextForBestFit = true; gl.resizeTextMinSize = 15; gl.resizeTextMaxSize = 21;
                var gv = UiText("Val_" + i, gridCard.transform, cellsData[i].val, new Vector2(cx, cy - 18f), new Vector2(400f, 38f), 29, cellsData[i].col, TextAnchor.MiddleCenter, false);
                gv.resizeTextForBestFit = true; gv.resizeTextMinSize = 20; gv.resizeTextMaxSize = 29;
            }

            // Samples reward card
            int finalReward = endlessMode
                ? ComputeEndlessSampleReward(wave, stats.enemiesKilled)
                : Mathf.RoundToInt((earned / 4 + (won ? 15 : 0)) * DifficultyRewardScale());
            reward = finalReward;
            lastReward = -1;
            rewardStart = visualTime;

            var rewCard = UiBox("RewardCard", root, new Vector2(0f, -242f), new Vector2(720f, 118f), new Color(0.16f, 0.30f, 0.28f, 0.96f), false, true);
            UiText("RewHdr", rewCard.transform, L("Kazanılan örnek", "Samples earned"), new Vector2(0f, 28f), new Vector2(680f, 30f), 22, mint, TextAnchor.MiddleCenter, false);
            rewardText = UiText("RewVal", rewCard.transform, "+" + finalReward + L(" örnek", " samples"), new Vector2(0f, -18f), new Vector2(680f, 54f), 46, gold, TextAnchor.MiddleCenter, true);

            // Actions: Restart / Next / Endless + Main Menu
            var restartBtn = UiBox("RestartBtn", root, new Vector2(0f, -514f), new Vector2(760f, 152f), bioTeal, true, true);
            GetOrAdd<TouchValve>(restartBtn.gameObject);
            var rb = GetOrAdd<Button>(restartBtn.gameObject);
            rb.targetGraphic = restartBtn;
            rb.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); if (endlessMode) StartEndless(region); else StartBattle(); });
            UiIconImg("Icon", restartBtn.transform, 1, new Vector2(-240f, 0f), 58f, gold);
            UiText("Lbl", restartBtn.transform, L("Tekrar başla", "Play again"), new Vector2(22f, 0f), new Vector2(460f, 70f), 42, white, TextAnchor.MiddleCenter, true);

            var menuBtn = UiBox("MenuBtn", root, new Vector2(0f, -722f), new Vector2(620f, 126f), bioSlate, true, true);
            GetOrAdd<TouchValve>(menuBtn.gameObject);
            var mb = GetOrAdd<Button>(menuBtn.gameObject);
            mb.targetGraphic = menuBtn;
            mb.onClick.AddListener(() => { PlaySfx(SfxEvent.UiClick); endlessMode = false; panel = ""; phase = Phase.Menu; uiDirty = true; });
            UiIconImg("Icon", menuBtn.transform, 11, new Vector2(-190f, 0f), 50f, mint);
            UiText("Lbl", menuBtn.transform, L("Ana menü", "Main menu"), new Vector2(20f, 0f), new Vector2(380f, 64f), 36, white, TextAnchor.MiddleCenter, false);
        }

        // ---- 9. Wave Banner & Achievement Unlock Toast + Tick ----

        Vector2 bannerOrigin, toastOrigin;

        void StyleNotifications()
        {
            EnsureOverlayWidgets();
            hudDesign.StyleHud(waveBannerRt);
            hudDesign.StyleHud(achToastRt);
            bannerOrigin = waveBannerRt.anchoredPosition;
            toastOrigin = achToastRt.anchoredPosition;
        }

        void EnsureOverlayWidgets()
        {
            if (!frame) return;

            if (!waveBannerRt)
            {
                var bg = UiBox("DynamicWaveBanner", frame, new Vector2(0f, 592f), new Vector2(760f, 74f), new Color(0.03f, 0.11f, 0.18f, 0.88f), false, true);
                bg.raycastTarget = false;
                var topLine = UiBox("TopAccent", bg.transform, new Vector2(0f, 35f), new Vector2(680f, 2.5f), new Color(0.37f, 0.95f, 0.82f, 0.72f), false, false);
                topLine.raycastTarget = false;
                var botLine = UiBox("BotAccent", bg.transform, new Vector2(0f, -35f), new Vector2(680f, 2.5f), new Color(0.37f, 0.95f, 0.82f, 0.72f), false, false);
                botLine.raycastTarget = false;
                waveBannerRt = bg.rectTransform;
                waveBannerBg = bg;
                waveBannerText = UiText("Text", bg.transform, "", Vector2.zero, new Vector2(710f, 58f), 36, Color.white, TextAnchor.MiddleCenter, true);
                waveBannerText.resizeTextForBestFit = true;
                waveBannerText.resizeTextMinSize = 24;
                waveBannerText.resizeTextMaxSize = 36;
                waveBannerText.raycastTarget = false;
                waveBannerRt.gameObject.SetActive(false);
            }

            if (!achToastRt)
            {
                var bg = UiBox("DynamicAchievementToast", frame, new Vector2(0f, 590f), new Vector2(940f, 76f),
                    new Color(0.03f, 0.14f, 0.18f, 0.98f), false, true);
                achToastRt = bg.rectTransform;
                achToastGroup = bg.gameObject.AddComponent<CanvasGroup>();
                achToastGroup.blocksRaycasts = false;
                UiAbilityIconImg("Trophy", bg.transform, 4, new Vector2(-412f, 0f), 46f, gold);
                achToastTitle = UiText("Title", bg.transform, "", new Vector2(-206f, 0f), new Vector2(340f, 48f), 24, gold, TextAnchor.MiddleLeft, true);
                achToastSub = UiText("Sub", bg.transform, "", new Vector2(192f, 0f), new Vector2(436f, 48f), 26, white, TextAnchor.MiddleRight);
                foreach (var label in new[] { achToastTitle, achToastSub })
                {
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 16;
                    label.resizeTextMaxSize = label.fontSize;
                }
                achToastRt.gameObject.SetActive(false);
            }
        }

        public void ShowWaveBanner(string text, Color tint, float duration = DefaultWaveBannerDuration, bool compact = false)
        {
            EnsureOverlayWidgets();
            if (!waveBannerRt || !waveBannerText) return;
            waveBannerTint = tint;
            waveBannerText.text = hudDesign ? hudDesign.Caption(waveBannerText, text) : text;
            waveBannerText.color = tint;
            waveBannerDuration = waveBannerTimer = duration;
            compactBossBanner = compact;
            if (achToastRt) achToastRt.gameObject.SetActive(false);
            waveBannerRt.gameObject.SetActive(true);
            waveBannerRt.SetAsLastSibling();
        }

        void TickAchievementToast(float dt)
        {
            // A wave or boss warning owns the overlay until it finishes.
            if (waveBannerTimer > 0f || panel != "" || phase == Phase.Paused)
            {
                if (achToastRt && achToastRt.gameObject.activeSelf) achToastRt.gameObject.SetActive(false);
                return;
            }
            if (achToastGap > 0f)
            {
                achToastGap -= dt;
                return;
            }
            if (achToastTimer <= 0f)
            {
                if (save.pendingAchievementToasts.Count == 0) return;
                EnsureOverlayWidgets();
                if (!achToastRt) return;
                achToastTitle.text = hudDesign.Caption(achToastTitle, L("BAŞARIM AÇILDI!", "ACHIEVEMENT UNLOCKED!"));
                achToastSub.text = hudDesign.Caption(achToastSub, AchievementTitle(save.pendingAchievementToasts[0]));
                achToastTimer = AchToastDuration;
                PlaySfx(SfxEvent.Achievement);
            }

            achToastTimer -= dt;
            if (achToastTimer <= 0f)
            {
                achToastRt.gameObject.SetActive(false);
                achToastGap = .3f;
                save.pendingAchievementToasts.RemoveAt(0);
                if (phase == Phase.Battle) MarkSaveDirty();
                else Persist();
                return;
            }
            float alpha = Mathf.Clamp01(Mathf.Min((AchToastDuration - achToastTimer) / .2f, achToastTimer / .25f));
            float safeHeight = safe.height > 0f ? safe.height : sh;
            float halfExtra = (scaler && scaler.scaleFactor > 0f) ? Mathf.Max(0f, safeHeight / scaler.scaleFactor - 1920f) * 0.5f : 0f;
            float y = phase == Phase.Battle ? 590f : 910f + Mathf.Min(halfExtra * 0.75f, 160f);
            achToastRt.anchoredPosition = toastOrigin + new Vector2(0f, y - 590f + (1f - alpha) * 10f);
            achToastGroup.alpha = alpha;
            if (!achToastRt.gameObject.activeSelf) achToastRt.gameObject.SetActive(true);
            if (achToastRt.GetSiblingIndex() != frame.childCount - 1) achToastRt.SetAsLastSibling();
        }

        public void TickUIExpansion(float dt)
        {
            // Keep Ability Bar synced smoothly during Battle
            if (phase == Phase.Battle && panel == "")
                SyncAbilityBar();

            // Wave Banner animation (compact non-blocking ribbon)
            if (waveBannerRt && waveBannerTimer > 0f)
            {
                waveBannerTimer -= Time.unscaledDeltaTime;
                if (waveBannerTimer <= 0f)
                {
                    waveBannerRt.gameObject.SetActive(false);
                }
                else
                {
                    float elapsed = waveBannerDuration - waveBannerTimer;
                    float enterT = Mathf.Clamp01(elapsed / 0.22f);
                    float exitT = Mathf.Clamp01(waveBannerTimer / 0.35f);
                    float alpha = Mathf.Min(enterT, exitT);
                    float slideY = Mathf.Lerp(632f, 592f, 1f - (1f - enterT) * (1f - enterT));
                    float scale = elapsed < 0.22f ? Mathf.Lerp(0.92f, 1.02f, enterT) : 1f;
                    waveBannerRt.anchoredPosition = bannerOrigin + new Vector2(compactBossBanner ? -225f : 0f, slideY - 592f);
                    waveBannerRt.localScale = Vector3.one * (compactBossBanner ? scale * .73f : scale);
                    if (waveBannerBg) waveBannerBg.color = HudTint(waveBannerBg, new Color(.03f, .11f, .18f, .88f)) * new Color(1, 1, 1, alpha);
                    if (waveBannerText) waveBannerText.color = HudTint(waveBannerText, waveBannerTint) * new Color(1, 1, 1, alpha);
                }
            }

            TickAchievementToast(Time.unscaledDeltaTime);

            // Personal record celebration pulse on Results screen
            if (endRecordBadgeRt && (phase == Phase.Won || phase == Phase.Lost))
            {
                float s = 1f + 0.06f * Mathf.Sin((visualTime - endCelebrateStart) * 5.2f);
                endRecordBadgeRt.localScale = Vector3.one * s;
            }

            // Keep MainMenu trophy claim dot synced only when achievement masks change
            if (phase == Phase.Menu && panel == "" && menuAchDot)
            {
                int claimMask = save.achievementUnlockedMask & ~save.achievementClaimedMask;
                if (claimMask != hudLastAchDotMask)
                {
                    hudLastAchDotMask = claimMask;
                    bool claimable = HasClaimableAchievement();
                    if (menuAchDot.activeSelf != claimable) menuAchDot.SetActive(claimable);
                }
            }
        }
    }
}
