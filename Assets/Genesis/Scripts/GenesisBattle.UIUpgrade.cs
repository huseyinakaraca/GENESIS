using System;
using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        // Active buy-deck page: 0 = Silyum/Spor/Vesper, 1 = Venom/Burst/Guardian
        public int deckPage;

        GameObject deckSwitchGo;
        Image deckSwitchBg;
        Image deckSwitchIcon;
        Text deckSwitchLabel;

        GameObject recycleBtnGo;
        Image recycleBtnBg;
        Image recycleBtnIcon;
        Text recycleBtnText;

        SpriteRenderer rangeDisc;
        [Header("Range indicator")]
        [SerializeField, Range(0f, 0.1f)] float rangeFillOpacity = 0.025f;
        [SerializeField, Range(0.004f, 0.04f)] float rangeOutlineWidth = 0.016f;
        [SerializeField, Range(0f, 1f)] float rangeOutlineOpacity = 0.68f;


        readonly Color bioSlate = new Color(0.055f, 0.145f, 0.21f, 0.94f);
        readonly Color bioTeal = new Color(0.11f, 0.36f, 0.41f, 0.94f);
        readonly Color bioLocked = new Color(0.08f, 0.12f, 0.17f, 0.92f);
        readonly Color bioAmber = new Color(0.95f, 0.56f, 0.16f, 1f);
        readonly Color bioAmberBright = new Color(1f, 0.80f, 0.28f, 1f);
        readonly Color bioOff = new Color(0.24f, 0.33f, 0.39f, 0.95f);

        // ---- Public Icon & Styling Helpers ----

        public Sprite UiIcon(int idx)
        {
            if (visuals && visuals.uiIcons != null && idx >= 0 && idx < visuals.uiIcons.Length && visuals.uiIcons[idx])
                return visuals.uiIcons[idx];
            if (glyph != null && glyph.Length > 0)
                return glyph[Mathf.Abs(idx) % glyph.Length];
            return null;
        }

        public void ApplyBioTextStyle(Text t, bool glowAccent = false)
        {
            if (!t) return;
            var outline = GetOrAdd<Outline>(t.gameObject);
            outline.effectColor = new Color(0.01f, 0.03f, 0.055f, 0.86f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            outline.useGraphicAlpha = true;

            var shadow = GetOrAdd<Shadow>(t.gameObject);
            shadow.effectColor = glowAccent
                ? new Color(0.24f, 0.95f, 0.84f, 0.46f)
                : new Color(0f, 0f, 0f, 0.62f);
            shadow.effectDistance = glowAccent ? new Vector2(0f, -2.5f) : new Vector2(2f, -2.5f);
            shadow.useGraphicAlpha = true;
        }

        Sprite UiPanelFrame() => visuals && visuals.uiPanelFrame ? visuals.uiPanelFrame : valve;

        void ApplyPanelFrame(Image img, Color tint)
        {
            if (!img) return;
            var sp = UiPanelFrame();
            if (sp)
            {
                img.sprite = sp;
                img.type = visuals && visuals.uiPanelFrame ? Image.Type.Sliced : Image.Type.Simple;
            }
            img.color = tint;
        }

        // Non-binding runtime UI builders (NEVER touch GenesisScreen.nodes or cursor!)
        RectTransform UiRect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            if (premiumPage && parent == content && name.StartsWith("Dynamic", StringComparison.Ordinal)) premiumPageRoot = r;
            return r;
        }

        Image UiBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color, bool raycast = true, bool sliced = false)
        {
            var r = UiRect(name, parent, pos, size);
            var img = r.gameObject.AddComponent<Image>();
            if (premiumPage) color = premiumPage.SurfaceColor(name, color, sliced);
            if (sliced) ApplyPanelFrame(img, color);
            else img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        Image UiIconImg(string name, Transform parent, int iconIdx, Vector2 pos, float size, Color color)
        {
            var r = UiRect(name, parent, pos, Vector2.one * size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = UiIcon(iconIdx);
            img.preserveAspect = true;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text UiText(string name, Transform parent, string text, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool glowAccent = false)
        {
            var r = UiRect(name, parent, pos, size);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (premiumPage) premiumPage.FormatText(t, glowAccent);
            else ApplyBioTextStyle(t, glowAccent);
            return t;
        }

        void ClearDynamicChild(Transform parent, string childName)
        {
            if (!parent) return;
            var existing = parent.Find(childName);
            if (!existing) return;
            existing.gameObject.SetActive(false);
            Destroy(existing.gameObject);
        }

        // ---- Battle Deck Switcher (Page 0: Core 0..2, Page 1: New 3..5) ----

        public int DeckSpeciesIndex(int cardSlot)
        {
            if (species == null || species.Length == 0) return 0;
            return Mathf.Clamp(deckPage * 3 + cardSlot, 0, species.Length - 1);
        }

        public void BuildDeckSwitcher(Transform barParent)
        {
            if (!barParent) return;
            ClearDynamicChild(barParent, "DeckSwitcher");

            var bg = UiBox("DeckSwitcher", barParent, new Vector2(386f, -598f), new Vector2(222f, 76f), bioTeal, true, true);
            deckSwitchGo = bg.gameObject;
            deckSwitchBg = bg;
            GetOrAdd<TouchValve>(bg.gameObject);
            var btn = GetOrAdd<Button>(bg.gameObject);
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() =>
            {
                Sound();
                int pages = species != null && species.Length > 3 ? 2 : 1;
                deckPage = (deckPage + 1) % pages;
                buying = -1;
                SyncDeckCards();
                UpdateHUD();
            });

            deckSwitchIcon = UiIconImg("Icon", bg.transform, 12, new Vector2(-75f, 0f), 31f, mint);
            deckSwitchLabel = UiText("Label", bg.transform, "", new Vector2(18f, 0f), new Vector2(155f, 52f), 25, white, TextAnchor.MiddleCenter, false);
            deckSwitchLabel.resizeTextForBestFit = true;
            deckSwitchLabel.resizeTextMinSize = 18;
            deckSwitchLabel.resizeTextMaxSize = 26;

            SyncDeckCards();
        }

        public void SyncDeckCards()
        {
            var u = (units != null && selected >= 0 && selected < units.Length) ? units[selected] : null;
            bool hasTwoPages = species != null && species.Length > 3;
            if (!hasTwoPages) deckPage = 0;

            bool showSwitcher = u == null && hasTwoPages;
            if (deckSwitchGo)
            {
                deckSwitchGo.SetActive(showSwitcher);
                if (showSwitcher)
                {
                    string pageText = deckPage == 0
                        ? L("1/2  Temel", "1/2  Core")
                        : L("2/2  Yeni", "2/2  New");
                    if (deckSwitchLabel)
                    {
                        deckSwitchLabel.text = hudDesign ? hudDesign.Caption(deckSwitchLabel, pageText) : pageText;
                        deckSwitchLabel.color = HudTint(deckSwitchLabel, deckPage == 0 ? white : gold);
                    }
                    if (deckSwitchBg)
                        deckSwitchBg.color = HudTint(deckSwitchBg, deckPage == 0 ? new Color(.15f,.30f,.34f,1f) : new Color(.35f,.28f,.17f,1f));
                    if (deckSwitchIcon)
                        deckSwitchIcon.color = HudTint(deckSwitchIcon, deckPage == 0 ? mint : gold);
                }
            }

            if (hintLine)
            {
                SetHintLayout(!showSwitcher);
            }

            if (cards == null || portraits == null || titles == null || costs == null || species == null) return;

            for (int j = 0; j < 3; j++)
            {
                int specIdx = deckPage * 3 + j;
                bool exists = specIdx >= 0 && specIdx < species.Length && species[specIdx] != null;
                bool showCard = u == null && exists;

                if (j < cards.Length && cards[j])
                {
                    Visible(cards[j], showCard);
                }
                if (j < titles.Length && titles[j])
                {
                    Visible(titles[j], showCard);
                    if (showCard)
                    {
                        var sp = species[specIdx];
                        titles[j].text = save.english ? sp.englishName : sp.turkishName;
                        ApplyBioTextStyle(titles[j], false);
                    }
                }
                if (j < costs.Length && costs[j])
                {
                    Visible(costs[j], showCard);
                    if (showCard)
                    {
                        var sp = species[specIdx];
                        costs[j].text = sp.cost + " DNA";
                        costs[j].color = HudTint(costs[j], dna >= sp.cost ? gold : new Color(1f, 0.54f, 0.5f));
                        ApplyBioTextStyle(costs[j], false);
                    }
                }
                if (j < portraits.Length && portraits[j] && showCard)
                {
                    Sprite art = visuals ? visuals.GetTowerTier(specIdx, 1) : (cells != null && specIdx < cells.Length ? cells[specIdx] : null);
                    if (art) portraits[j].sprite = hudDesign ? hudDesign.Artwork(portraits[j], art) : art;
                    portraits[j].preserveAspect = true;
                }
            }
        }

        // ---- Recycle Button & Selected Action Bar ----

        public void BuildRecycleButton(Transform barParent)
        {
            if (!barParent) return;
            ClearDynamicChild(barParent, "RecycleButton");

            var bg = UiBox("RecycleButton", barParent, new Vector2(0f, -792f), new Vector2(640f, 74f), new Color(0.18f, 0.38f, 0.44f, 0.96f), true, true);
            recycleBtnGo = bg.gameObject;
            recycleBtnBg = bg;
            GetOrAdd<TouchValve>(bg.gameObject);
            var recycleBtn = GetOrAdd<Button>(bg.gameObject);
            recycleBtn.targetGraphic = bg;
            recycleBtn.onClick.AddListener(() =>
            {
                if (phase != Phase.Battle || selected < 0 || units == null || selected >= units.Length || units[selected] == null)
                    return;
                Sound();
                Recycle(selected);
                uiDirty = true;
            });

            recycleBtnIcon = UiIconImg("Icon", bg.transform, 15, new Vector2(-248f, 0f), 42f, mint);
            recycleBtnText = UiText("Label", bg.transform, "", new Vector2(22f, 0f), new Vector2(500f, 58f), 29, white, TextAnchor.MiddleCenter, false);
            recycleBtnText.resizeTextForBestFit = true;
            recycleBtnText.resizeTextMinSize = 20;
            recycleBtnText.resizeTextMaxSize = 30;

            recycleBtnGo.SetActive(false);
        }

        Vector2 deckHintPosition, deckHintSize;

        void SetHintLayout(bool expanded)
        {
            var rect = hintLine.rectTransform;
            rect.anchoredPosition = deckHintPosition + (expanded ? new Vector2(128, 6) : Vector2.zero);
            rect.sizeDelta = deckHintSize + (expanded ? new Vector2(306, 0) : Vector2.zero);
            hintLine.alignment = expanded ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            ApplyBioTextStyle(hintLine, false);
        }

        void SyncSelectedActionBar(Unit u)
        {
            if (u == null)
            {
                if (recycleBtnGo) recycleBtnGo.SetActive(false);
                SyncDeckCards();
                UpdateEnhancedRange(null);
                return;
            }

            if (deckSwitchGo) deckSwitchGo.SetActive(false);

            if (hintLine) SetHintLayout(true);
            if (recycleBtnGo)
            {
                recycleBtnGo.SetActive(true);
                int refund = RecycleRefund(u);
                bool armed = recycleConfirmSlot == selected;
                if (armed)
                {
                    float pulseT = Mathf.PingPong(visualTime * 3.8f, 1f);
                    recycleBtnBg.color = HudTint(recycleBtnBg, Color.Lerp(bioAmber, bioAmberBright, pulseT));
                    if (recycleBtnIcon) recycleBtnIcon.color = HudTint(recycleBtnIcon, Color.white);
                    if (recycleBtnText)
                    {
                        recycleBtnText.text = L("Onayla?  +", "Confirm?  +") + refund + " DNA";
                        recycleBtnText.color = HudTint(recycleBtnText, Color.white);
                    }
                }
                else
                {
                    recycleBtnBg.color = HudTint(recycleBtnBg, new Color(.14f,.27f,.32f,1f));
                    if (recycleBtnIcon) recycleBtnIcon.color = HudTint(recycleBtnIcon, mint);
                    if (recycleBtnText)
                    {
                        recycleBtnText.text = L("Geri Dönüştür  +", "Recycle  +") + refund + " DNA";
                        recycleBtnText.color = HudTint(recycleBtnText, white);
                    }
                }
            }

            UpdateEnhancedRange(u);
        }

        // ---- Enhanced Targeting Range Disc + Glow Rim ----

        public void PrepareEnhancedRange()
        {
            if (!reach) return;

            // Vary thickness while keeping each point at the true range.
            reach.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.78f), new Keyframe(0.12f, 1f),
                new Keyframe(0.25f, 0.62f), new Keyframe(0.39f, 0.93f),
                new Keyframe(0.55f, 0.68f), new Keyframe(0.71f, 1f),
                new Keyframe(0.86f, 0.66f), new Keyframe(1f, 0.78f));
            reach.widthMultiplier = rangeOutlineWidth;

            var existingDisc = reach.transform.Find("RangeFillDisc");
            if (!existingDisc)
            {
                const int sz = 256;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                var px = new Color32[sz * sz];
                float half = sz * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                        if (r > 1f)
                        {
                            px[y * sz + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }
                        float body = Mathf.Lerp(0.32f, 1f, r * r);
                        float edgeFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.94f, 1f, r));
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(body * edgeFade * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(true, true);
                tex.wrapMode = TextureWrapMode.Clamp;

                // PPU = half so radius == exactly 1.0 world unit (matches reach LineRenderer radius 1.0!)
                var discSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), half, 0, SpriteMeshType.FullRect);
                var discGo = new GameObject("RangeFillDisc");
                discGo.transform.SetParent(reach.transform, false);
                discGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                rangeDisc = discGo.AddComponent<SpriteRenderer>();
                rangeDisc.sprite = discSprite;
                rangeDisc.sortingOrder = -7;
            }
            else
            {
                rangeDisc = existingDisc.GetComponent<SpriteRenderer>();
            }
        }

        void UpdateEnhancedRange(Unit u)
        {
            if (!reach) return;
            if (u == null) return;
            Color accent = (species != null && u.type >= 0 && u.type < species.Length && species[u.type])
                ? species[u.type].accent
                : mint;
            Color blended = Color.Lerp(mint, accent, 0.35f);
            reach.startColor = reach.endColor = new Color(blended.r, blended.g, blended.b, rangeOutlineOpacity);
            if (rangeDisc)
                rangeDisc.color = new Color(blended.r, blended.g, blended.b, rangeFillOpacity);
        }

        // ---- Modern Settings Panel (Icons 4, 8, 9, 10, 11) ----

        public void BuildModernSettings()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicSettings");

            var root = UiRect("DynamicSettings", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            var sTitle = UiText("Title", root, L("Ayarlar", "Settings"), new Vector2(0f, 821f), new Vector2(960f, 92f), 58, white, TextAnchor.MiddleCenter, true);
            sTitle.resizeTextForBestFit = true; sTitle.resizeTextMinSize = 36; sTitle.resizeTextMaxSize = 58;
            var sSub = UiText("Subtitle", root, L("Ses, dil ve geri bildirim", "Audio, language and feedback"), new Vector2(0f, 746f), new Vector2(900f, 44f), 28, mint, TextAnchor.MiddleCenter, false);
            sSub.resizeTextForBestFit = true; sSub.resizeTextMinSize = 18; sSub.resizeTextMaxSize = 28;
            UiBox("Divider", root, new Vector2(0f, 688f), new Vector2(820f, 2f), new Color(0.37f, 0.95f, 0.82f, 0.45f), false, false);

            BuildSettingRow(root, 4, L("Dil", "Language"), save.english ? "English" : "Türkçe", true, 436f, () =>
            {
                save.english = !save.english;
                Persist();
                uiDirty = true;
            }, "TR / EN");

            BuildSettingRow(root, 8, L("Müzik", "Music"), L("Ortam melodisi", "Ambient melody"), !save.muteMusic, 204f, () =>
            {
                save.muteMusic = !save.muteMusic;
                if (ambience)
                {
                    if (save.muteMusic) ambience.Stop();
                    else ambience.Play();
                }
                Persist();
                uiDirty = true;
            });

            BuildSettingRow(root, 9, L("Efektler", "Effects"), L("Savaş ve arayüz sesleri", "Combat and UI audio"), save.sound, -28f, () =>
            {
                save.sound = !save.sound;
                Persist();
                uiDirty = true;
            });

            BuildSettingRow(root, 10, L("Titreşim", "Vibration"), L("Dalga ve hasar bildirimi", "Wave and impact haptics"), save.haptic, -260f, () =>
            {
                save.haptic = !save.haptic;
                Persist();
                uiDirty = true;
            });

            BuildBackPill(root, -810f, () => { panel = ""; branch = -1; uiDirty = true; });
        }

        void BuildSettingRow(Transform parent, int iconIdx, string title, string subtitle, bool on, float y, Action onClick, string customBadge = null)
        {
            var card = UiBox("Setting_" + iconIdx, parent, new Vector2(0f, y), new Vector2(840f, 162f),
                on ? new Color(0.11f, 0.30f, 0.35f, 0.96f) : new Color(0.06f, 0.14f, 0.20f, 0.94f), true, true);
            GetOrAdd<TouchValve>(card.gameObject);
            var btn = GetOrAdd<Button>(card.gameObject);
            btn.targetGraphic = card;
            btn.onClick.AddListener(() => { Sound(); onClick(); });

            var iconFrame = UiBox("IconBg", card.transform, new Vector2(-315f, 0f), new Vector2(104f, 104f),
                on ? new Color(0.16f, 0.46f, 0.48f, 0.95f) : new Color(0.12f, 0.20f, 0.26f, 0.95f), false, true);
            UiIconImg("Icon", iconFrame.transform, iconIdx, Vector2.zero, 64f, on ? mint : new Color(0.62f, 0.74f, 0.80f));

            var rt = UiText("Title", card.transform, title, new Vector2(-10f, 20f), new Vector2(440f, 48f), 36, white, TextAnchor.MiddleLeft, false);
            rt.resizeTextForBestFit = true; rt.resizeTextMinSize = 22; rt.resizeTextMaxSize = 36;
            var rs = UiText("Sub", card.transform, subtitle, new Vector2(-10f, -26f), new Vector2(440f, 38f), 24, on ? mint : new Color(0.62f, 0.74f, 0.78f), TextAnchor.MiddleLeft, false);
            rs.resizeTextForBestFit = true; rs.resizeTextMinSize = 16; rs.resizeTextMaxSize = 24;

            var pill = UiBox("TogglePill", card.transform, new Vector2(290f, 0f), new Vector2(182f, 70f),
                on ? new Color(0.18f, 0.62f, 0.56f, 0.98f) : bioOff, false, true);
            string badgeLabel = customBadge ?? (on ? L("Açık", "On") : L("Kapalı", "Off"));
            var rb = UiText("Badge", pill.transform, badgeLabel, Vector2.zero, new Vector2(168f, 58f), 26, on ? Color.white : new Color(0.75f, 0.82f, 0.86f), TextAnchor.MiddleCenter, false);
            rb.resizeTextForBestFit = true; rb.resizeTextMinSize = 17; rb.resizeTextMaxSize = 26;
        }

        void BuildBackPill(Transform parent, float y, Action onClick)
        {
            var btnImg = UiBox("BackButton", parent, new Vector2(0f, y), new Vector2(520f, 122f), new Color(0.14f, 0.34f, 0.40f, 0.96f), true, true);
            GetOrAdd<TouchValve>(btnImg.gameObject);
            var btn = GetOrAdd<Button>(btnImg.gameObject);
            btn.targetGraphic = btnImg;
            btn.onClick.AddListener(() => { Sound(); onClick(); });
            UiIconImg("Icon", btnImg.transform, 11, new Vector2(-148f, 0f), 54f, mint);
            UiText("Label", btnImg.transform, L("Geri", "Back"), new Vector2(24f, 0f), new Vector2(320f, 64f), 36, white, TextAnchor.MiddleCenter, false);
        }

        // ---- Expanded BioArchive (6 Base Species + 6 Hybrids + Detail Dossier) ----

        public void BuildExpandedArchive()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicArchive");

            var root = UiRect("DynamicArchive", content, Vector2.zero, new Vector2(1080f, 1920f));
            var bd = UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), Color.clear, false, false);
            bd.enabled = false;

            if (detail < 0) BuildArchiveGrid(root);
            else BuildArchiveDetail(root, detail);

            BuildBackPill(root, -826f, () =>
            {
                if (detail >= 0) detail = -1;
                else { panel = ""; branch = -1; }
                uiDirty = true;
            });
        }

        void BuildArchiveGrid(Transform root)
        {
            int baseCount = species != null ? Mathf.Min(6, species.Length) : 0;
            int foundHybrids = 0;
            for (int h = 0; h < 6; h++)
                if ((save.hybrids & (1 << h)) != 0) foundHybrids++;

            UiText("Title", root, L("Biyoarşiv", "Bioarchive"), new Vector2(0f, 816f), new Vector2(960f, 80f), 54, white, TextAnchor.MiddleCenter, true);
            UiText("Count", root, baseCount + "/6 " + L("Tür", "Species") + "   ·   " + foundHybrids + "/6 " + L("Melez", "Hybrids"),
                new Vector2(0f, 748f), new Vector2(920f, 42f), 27, gold, TextAnchor.MiddleCenter, false);

            // Top 3x2: Base Species
            UiText("BaseHeader", root, L("Temel türler", "Base species"), new Vector2(0f, 676f), new Vector2(980f, 44f), 32, mint, TextAnchor.MiddleCenter, false);
            for (int i = 0; i < 6; i++)
            {
                int id = i;
                int col = i % 3;
                int row = i / 3;
                float x = (col - 1) * 334f;
                float y = 506f - row * 284f;
                bool exists = species != null && i < species.Length && species[i] != null;

                var accent = exists ? species[i].accent : mint;
                var cardTint = Color.Lerp(bioSlate, accent, 0.16f);
                cardTint.a = 0.96f;
                var card = UiBox("Base_" + i, root, new Vector2(x, y), new Vector2(314f, 264f), cardTint, exists, true);
                if (exists)
                {
                    GetOrAdd<TouchValve>(card.gameObject);
                    var b = GetOrAdd<Button>(card.gameObject);
                    b.targetGraphic = card;
                    b.onClick.AddListener(() => { Sound(); detail = id; uiDirty = true; });
                }

                Sprite sp = visuals ? visuals.GetTowerTier(i, 1) : (cells != null && i < cells.Length ? cells[i] : null);
                if (sp)
                {
                    var img = UiBox("Portrait", card.transform, new Vector2(0f, 34f), new Vector2(146f, 146f), Color.white, false, false);
                    img.sprite = sp;
                    img.preserveAspect = true;
                }
                string name = exists ? (save.english ? species[i].englishName : species[i].turkishName) : "—";
                var bn = UiText("Name", card.transform, name, new Vector2(0f, -64f), new Vector2(286f, 42f), 32, white, TextAnchor.MiddleCenter, false);
                bn.resizeTextForBestFit = true; bn.resizeTextMinSize = 20; bn.resizeTextMaxSize = 32;
                string sub = exists ? species[i].cost + " DNA" : L("Yakında", "Soon");
                UiText("Cost", card.transform, sub, new Vector2(0f, -100f), new Vector2(286f, 32f), 26, gold, TextAnchor.MiddleCenter, false);
            }

            // Bottom 3x2: 6 Hybrids
            UiText("HybridHeader", root, L("Melezler", "Hybrids"),
                new Vector2(0f, 52f), new Vector2(980f, 44f), 32, gold, TextAnchor.MiddleCenter, false);
            for (int h = 0; h < 6; h++)
            {
                int detailId = 6 + h;
                int col = h % 3;
                int row = h / 3;
                float x = (col - 1) * 334f;
                float y = -118f - row * 284f;
                bool unlocked = (save.hybrids & (1 << h)) != 0;

                var card = UiBox("Hybrid_" + h, root, new Vector2(x, y), new Vector2(314f, 264f), unlocked ? bioTeal : bioLocked, true, true);
                GetOrAdd<TouchValve>(card.gameObject);
                var b = GetOrAdd<Button>(card.gameObject);
                b.targetGraphic = card;
                b.onClick.AddListener(() => { Sound(); detail = detailId; uiDirty = true; });

                Sprite sp = visuals ? visuals.GetHybrid(h) : (h < 3 ? MixedArt(h) : null);
                if (!unlocked)
                    UiBox("Pod", card.transform, new Vector2(0f, 38f), new Vector2(158f, 158f), new Color(0.015f, 0.038f, 0.062f, 0.92f), false, true);
                if (sp)
                {
                    var img = UiBox("Portrait", card.transform, new Vector2(0f, 38f), new Vector2(138f, 138f),
                        unlocked ? Color.white : new Color(0.02f, 0.05f, 0.08f, 0.96f), false, false);
                    img.sprite = sp;
                    img.preserveAspect = true;
                }
                if (!unlocked)
                {
                    var lockBadge = UiBox("LockBadge", card.transform, new Vector2(0f, 38f), new Vector2(64f, 64f), new Color(0.03f, 0.08f, 0.12f, 0.90f), false, true);
                    UiIconImg("Lock", lockBadge.transform, 13, Vector2.zero, 38f, gold);
                    UiText("LockedTag", card.transform, L("KİLİTLİ", "LOCKED"), new Vector2(0f, -24f), new Vector2(200f, 24f), 16, new Color(1f, 0.80f, 0.40f, 0.88f), TextAnchor.MiddleCenter, false);
                }

                string hName = unlocked ? HybridName(h) : "???";
                var hn = UiText("Name", card.transform, hName, new Vector2(0f, -60f), new Vector2(286f, 38f), 30, unlocked ? white : new Color(0.68f, 0.76f, 0.80f), TextAnchor.MiddleCenter, unlocked);
                hn.resizeTextForBestFit = true; hn.resizeTextMinSize = 20; hn.resizeTextMaxSize = 30;
                string recipe = HybridRecipe(h);
                var rText = UiText("Recipe", card.transform, recipe, new Vector2(0f, -98f), new Vector2(292f, 34f), 22, unlocked ? mint : gold, TextAnchor.MiddleCenter, false);
                rText.resizeTextForBestFit = true;
                rText.resizeTextMinSize = 15;
                rText.resizeTextMaxSize = 21;
            }

        }

        void BuildArchiveDetail(Transform root, int id)
        {
            bool isHybrid = id >= 6;
            if (!isHybrid && (species == null || id >= species.Length || !species[id]))
            {
                UiText("Missing", root, L("Tür bulunamadı", "Species not found"), Vector2.zero, new Vector2(800f, 80f), 40, white);
                return;
            }

            if (!isHybrid)
            {
                var sp = species[id];
                string sName = save.english ? sp.englishName : sp.turkishName;
                var dTitle = UiText("Title", root, sName + "   /   " + L("Temel Tür", "Base Species"), new Vector2(0f, 756f), new Vector2(960f, 72f), 48, gold, TextAnchor.MiddleCenter, true);
                dTitle.resizeTextForBestFit = true; dTitle.resizeTextMinSize = 32; dTitle.resizeTextMaxSize = 48;

                // Hero portrait frame
                var heroCard = UiBox("HeroFrame", root, new Vector2(0f, 480f), new Vector2(390f, 390f),
                    Color.Lerp(bioSlate, sp.accent, 0.22f), false, true);
                Sprite heroSp = visuals ? visuals.GetTowerTier(id, 3) : (cells != null && id < cells.Length ? cells[id] : null);
                if (heroSp)
                {
                    var img = UiBox("HeroSprite", heroCard.transform, Vector2.zero, new Vector2(300f, 300f), Color.white, false, false);
                    img.sprite = heroSp;
                    img.preserveAspect = true;
                }

                // Lv1 - Lv5 tier preview strip
                UiText("TierHeader", root, L("Evrim aşamaları  (Lv1 – Lv5)", "Tier progression  (Lv1 – Lv5)"),
                    new Vector2(0f, 224f), new Vector2(960f, 42f), 28, mint, TextAnchor.MiddleCenter, false);
                for (int lv = 1; lv <= 5; lv++)
                {
                    float x = (lv - 3) * 194f;
                    var tile = UiBox("Tier_" + lv, root, new Vector2(x, 100f), new Vector2(174f, 176f),
                        lv == 5 ? new Color(0.42f, 0.30f, 0.12f, 0.96f) : bioSlate, false, true);
                    Sprite tsp = visuals ? visuals.GetTowerTier(id, lv) : heroSp;
                    if (tsp)
                    {
                        float s = 92f + lv * 8f;
                        var ti = UiBox("Sprite", tile.transform, new Vector2(0f, 14f), new Vector2(s, s), Color.white, false, false);
                        ti.sprite = tsp;
                        ti.preserveAspect = true;
                    }
                    UiText("Lv", tile.transform, "Lv " + lv, new Vector2(0f, -64f), new Vector2(150f, 32f), 22, lv == 5 ? gold : white, TextAnchor.MiddleCenter, lv == 5);
                }

                // Stats card
                var statsCard = UiBox("Stats", root, new Vector2(0f, -198f), new Vector2(940f, 290f), bioSlate, false, true);
                var sh = UiText("StatHeaders", statsCard.transform,
                    L("Maliyet          Hasar          Atış/sn          Menzil", "Cost          Damage          Hits/s          Range"),
                    new Vector2(0f, 82f), new Vector2(880f, 40f), 26, mint, TextAnchor.MiddleCenter, false);
                sh.resizeTextForBestFit = true; sh.resizeTextMinSize = 17; sh.resizeTextMaxSize = 26;
                string vals = sp.cost + " DNA          " + sp.damage.ToString("0.#") + "          " + (1f / Mathf.Max(0.1f, sp.interval)).ToString("0.00") + "          " + sp.range.ToString("0.##");
                var sv = UiText("StatValues", statsCard.transform, vals, new Vector2(0f, 22f), new Vector2(880f, 52f), 34, white, TextAnchor.MiddleCenter, false);
                sv.resizeTextForBestFit = true; sv.resizeTextMinSize = 22; sv.resizeTextMaxSize = 34;

                string trait = SpeciesTraitLine(id, sp);
                var trTxt = UiText("Trait", statsCard.transform, trait, new Vector2(0f, -54f), new Vector2(860f, 76f), 26, gold, TextAnchor.MiddleCenter, false);
                trTxt.resizeTextForBestFit = true; trTxt.resizeTextMinSize = 18; trTxt.resizeTextMaxSize = 26;

                // Matching hybrid recipes
                string hybHint = BuildMatchingHybridLine(id);
                UiText("HybHeader", root, L("Oluşturabileceğin melezler", "Hybrids you can create"),
                    new Vector2(0f, -432f), new Vector2(920f, 40f), 26, mint, TextAnchor.MiddleCenter, false);
                var hlTxt = UiText("HybList", root, hybHint, new Vector2(0f, -514f), new Vector2(940f, 96f), 26, white, TextAnchor.MiddleCenter, false);
                hlTxt.resizeTextForBestFit = true; hlTxt.resizeTextMinSize = 18; hlTxt.resizeTextMaxSize = 26;
            }
            else
            {
                int h = Mathf.Clamp(id - 6, 0, 5);
                bool unlocked = (save.hybrids & (1 << h)) != 0;

                var hdTitle = UiText("Title", root, (unlocked ? HybridName(h) : "???") + "   /   " + L("Melez", "Hybrid"),
                    new Vector2(0f, 756f), new Vector2(960f, 72f), 48, gold, TextAnchor.MiddleCenter, true);
                hdTitle.resizeTextForBestFit = true; hdTitle.resizeTextMinSize = 32; hdTitle.resizeTextMaxSize = 48;

                var heroCard = UiBox("HeroFrame", root, new Vector2(0f, 406f), new Vector2(460f, 460f),
                    unlocked ? bioTeal : bioLocked, false, true);
                Sprite hSp = visuals ? visuals.GetHybrid(h) : (h < 3 ? MixedArt(h) : null);
                if (!unlocked)
                    UiBox("Pod", heroCard.transform, Vector2.zero, new Vector2(390f, 390f), new Color(0.015f, 0.038f, 0.062f, 0.92f), false, true);
                if (hSp)
                {
                    var img = UiBox("HybridSprite", heroCard.transform, Vector2.zero, new Vector2(348f, 348f),
                        unlocked ? Color.white : new Color(0.02f, 0.05f, 0.08f, 0.96f), false, false);
                    img.sprite = hSp;
                    img.preserveAspect = true;
                }
                if (!unlocked)
                {
                    var lockBadge = UiBox("LockBadge", heroCard.transform, Vector2.zero, new Vector2(118f, 118f), new Color(0.03f, 0.08f, 0.12f, 0.92f), false, true);
                    UiIconImg("Lock", lockBadge.transform, 13, Vector2.zero, 68f, gold);
                }

                var infoCard = UiBox("InfoCard", root, new Vector2(0f, -72f), new Vector2(940f, 340f), bioSlate, false, true);
                UiText("Status", infoCard.transform, unlocked ? L("KEŞFEDİLDİ", "DISCOVERED") : L("KİLİTLİ", "LOCKED"),
                    new Vector2(0f, 114f), new Vector2(860f, 42f), 28, unlocked ? mint : gold, TextAnchor.MiddleCenter, true);
                var noteTxt = UiText("Note", infoCard.transform, unlocked ? HybridNote(h) : L("Bu melezi açmak için aşağıdaki iki canlıyı savaşta birleştir.", "Merge the two defenders below in battle to discover this hybrid."),
                    new Vector2(0f, 40f), new Vector2(860f, 84f), 30, white, TextAnchor.MiddleCenter, false);
                noteTxt.resizeTextForBestFit = true; noteTxt.resizeTextMinSize = 20; noteTxt.resizeTextMaxSize = 30;
                UiText("RecipeLbl", infoCard.transform, L("Oluşturma", "How to create"), new Vector2(0f, -44f), new Vector2(860f, 34f), 24, mint, TextAnchor.MiddleCenter, false);
                var recTxt = UiText("RecipeVal", infoCard.transform, HybridRecipe(h), new Vector2(0f, -96f), new Vector2(860f, 48f), 32, gold, TextAnchor.MiddleCenter, false);
                recTxt.resizeTextForBestFit = true; recTxt.resizeTextMinSize = 20; recTxt.resizeTextMaxSize = 32;

                var tipTxt = UiText("Tip", root, L("Eş seviyede iki uyumlu canlıyı birleştir. Hedef yuva ana gövde olur.", "Merge two equal-tier compatible units. The target niche stays as base."),
                    new Vector2(0f, -388f), new Vector2(900f, 74f), 26, new Color(0.72f, 0.90f, 0.88f), TextAnchor.MiddleCenter, false);
                tipTxt.resizeTextForBestFit = true; tipTxt.resizeTextMinSize = 18; tipTxt.resizeTextMaxSize = 26;
            }
        }

        string SpeciesTraitLine(int id, GenesisSpecies sp)
        {
            if (id == 0) return L("Tek bir düşmana hızlı elektrik atışları yapar. Kalabalık sürülerde alan hasarı veren bir destek kullan.", "Fires quick electric shots at one enemy. Pair it with a defender that can hit crowds.");
            if (id == 1) return L("Sporları hedefin çevresindeki düşmanlara da vurur ve zırhı deler. Zırhlılar ve kümelenen düşmanlar için uygundur.", "Spores hit enemies near the target and pierce armor. Useful against armored enemies and clusters.");
            if (id == 2) return L("Hedefleri yavaşlatır ve hızlı düşmanlara %35 daha fazla hasar verir. Savunmana daha çok atış için zaman kazandırır.", "Slows enemies and deals 35% extra damage to Swift enemies, giving your defenders more time to fire.");
            if (id == 3)
            {
                int hvPct = sp && sp.bonusVsHeavy > 1f ? Mathf.RoundToInt((sp.bonusVsHeavy - 1f) * 100f) : 0;
                return L($"Zehri isabetten sonra da hasar verir. Zırhlı, ağır ve boss türlerine %{hvPct} ek hasar verir.", $"Poison keeps damaging enemies after impact. Deals {hvPct}% extra damage to armored, heavy and boss enemies.");
            }
            if (id == 4)
            {
                int swPct = sp && sp.bonusVsSwarm > 1f ? Mathf.RoundToInt((sp.bonusVsSwarm - 1f) * 100f) : 0;
                return L($"Patlama hedefin çevresine yayılır ve sürülere %{swPct} ek hasar verir.", $"The blast hits nearby enemies and deals {swPct}% extra damage to Swarms.");
            }
            if (id == 5)
            {
                int sh = sp ? sp.waveShield : 1;
                int auraPct = sp ? Mathf.RoundToInt(sp.allyDamageAura * 100f) : 0;
                return L($"Dalga sonunda çekirdeğe +{sh} kalkan verir. Yakınındaki savunmacılar %{auraPct} daha fazla hasar verir.", $"Adds {sh} core shield at wave end. Nearby defenders deal {auraPct}% more damage.");
            }
            return sp.slow > 0 ? L("Yavaşlatma etkisi", "Slow effect") : sp.splash > 0 ? L("Alan etkisi", "Splash effect") : L("Dengeli savunma", "Balanced defender");
        }

        string BuildMatchingHybridLine(int speciesId)
        {
            string acc = "";
            for (int a = 0; a < 6; a++)
            {
                if (a == speciesId) continue;
                int h = ResolveHybrid(speciesId, a);
                if (h >= 0)
                {
                    if (acc.Length > 0) acc += "\n";
                    bool known = (save.hybrids & (1 << h)) != 0;
                    acc += (known ? HybridName(h) : "???") + "  ·  " + HybridRecipe(h);
                }
            }
            return acc.Length > 0 ? acc : L("Henüz melez tarifi yok", "No hybrid recipes yet");
        }

        // ---- Main Menu Polish (Non-destructive overlay around binding.nodes) ----

        // Optional per-frame lightweight polish hook (call from TickHud or Update)
        public void TickUIUpgrade()
        {
            // Pulse recycle button smoothly while awaiting 2nd-tap confirmation
            if (phase == Phase.Battle && recycleBtnGo && recycleBtnGo.activeSelf && recycleBtnBg && selected >= 0 && recycleConfirmSlot == selected)
            {
                float p = Mathf.PingPong(visualTime * 3.8f, 1f);
                recycleBtnBg.color = HudTint(recycleBtnBg, Color.Lerp(bioAmber, bioAmberBright, p));
            }
        }
    }
}
