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
        LineRenderer rangeGlowRing;

        RectTransform menuShimmer;
        RectTransform menuShimmerHost;
        float shimmerSeed;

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
            return r;
        }

        Image UiBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color, bool raycast = true, bool sliced = false)
        {
            var r = UiRect(name, parent, pos, size);
            var img = r.gameObject.AddComponent<Image>();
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
            ApplyBioTextStyle(t, glowAccent);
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

            var bg = UiBox("DeckSwitcher", barParent, new Vector2(394f, -598f), new Vector2(252f, 62f), bioTeal, true, true);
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

            deckSwitchIcon = UiIconImg("Icon", bg.transform, 12, new Vector2(-88f, 0f), 34f, mint);
            deckSwitchLabel = UiText("Label", bg.transform, "", new Vector2(18f, 0f), new Vector2(186f, 52f), 25, white, TextAnchor.MiddleCenter, false);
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
                        deckSwitchLabel.text = pageText;
                        deckSwitchLabel.color = deckPage == 0 ? white : gold;
                    }
                    if (deckSwitchBg)
                        deckSwitchBg.color = deckPage == 0 ? new Color(0.14f, 0.42f, 0.47f, 0.96f) : new Color(0.46f, 0.34f, 0.14f, 0.96f);
                    if (deckSwitchIcon)
                        deckSwitchIcon.color = deckPage == 0 ? mint : gold;
                }
            }

            if (hintLine)
            {
                var hr = hintLine.rectTransform;
                if (showSwitcher)
                {
                    hr.anchoredPosition = new Vector2(-128f, -598f);
                    hr.sizeDelta = new Vector2(746f, 48f);
                    hintLine.alignment = TextAnchor.MiddleLeft;
                }
                else
                {
                    hr.anchoredPosition = new Vector2(0f, u != null ? -592f : -602f);
                    hr.sizeDelta = new Vector2(1020f, 48f);
                    hintLine.alignment = TextAnchor.MiddleCenter;
                }
                ApplyBioTextStyle(hintLine, false);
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
                    if (showCard)
                        cards[j].color = buying == specIdx ? Color.white : new Color(0.56f, 0.74f, 0.88f);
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
                        costs[j].color = dna >= sp.cost ? gold : new Color(1f, 0.54f, 0.5f);
                        ApplyBioTextStyle(costs[j], false);
                    }
                }
                if (j < portraits.Length && portraits[j] && showCard)
                {
                    Sprite art = visuals ? visuals.GetTowerTier(specIdx, 1) : (cells != null && specIdx < cells.Length ? cells[specIdx] : null);
                    if (art) portraits[j].sprite = art;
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

        void SyncSelectedActionBar(Unit u)
        {
            if (u == null)
            {
                if (recycleBtnGo) recycleBtnGo.SetActive(false);
                if (mergeButton)
                {
                    mergeButton.rectTransform.anchoredPosition = new Vector2(-238f, -730f);
                    mergeButton.rectTransform.sizeDelta = new Vector2(447f, 141f);
                }
                if (evolveButton)
                {
                    evolveButton.rectTransform.anchoredPosition = new Vector2(238f, -730f);
                    evolveButton.rectTransform.sizeDelta = new Vector2(447f, 141f);
                }
                SyncDeckCards();
                UpdateEnhancedRange(null);
                return;
            }

            if (deckSwitchGo) deckSwitchGo.SetActive(false);

            if (hintLine)
            {
                hintLine.rectTransform.anchoredPosition = new Vector2(0f, -592f);
                hintLine.rectTransform.sizeDelta = new Vector2(1020f, 48f);
                hintLine.alignment = TextAnchor.MiddleCenter;
                ApplyBioTextStyle(hintLine, false);
            }

            if (mergeButton)
            {
                var mr = mergeButton.rectTransform;
                mr.anchoredPosition = new Vector2(-238f, -686f);
                mr.sizeDelta = new Vector2(447f, 110f);
                var ml = mergeButton.GetComponentInChildren<Text>(true);
                if (ml) ApplyBioTextStyle(ml, false);
            }
            if (evolveButton)
            {
                var er = evolveButton.rectTransform;
                er.anchoredPosition = new Vector2(238f, -686f);
                er.sizeDelta = new Vector2(447f, 110f);
                var el = evolveButton.GetComponentInChildren<Text>(true);
                if (el) ApplyBioTextStyle(el, true);
            }

            if (recycleBtnGo)
            {
                recycleBtnGo.SetActive(true);
                int refund = RecycleRefund(u);
                bool armed = recycleConfirmSlot == selected;
                if (armed)
                {
                    float pulseT = Mathf.PingPong(visualTime * 3.8f, 1f);
                    recycleBtnBg.color = Color.Lerp(bioAmber, bioAmberBright, pulseT);
                    if (recycleBtnIcon) recycleBtnIcon.color = Color.white;
                    if (recycleBtnText)
                    {
                        recycleBtnText.text = L("Onayla?  +", "Confirm?  +") + refund + " DNA";
                        recycleBtnText.color = Color.white;
                    }
                }
                else
                {
                    recycleBtnBg.color = new Color(0.16f, 0.36f, 0.42f, 0.96f);
                    if (recycleBtnIcon) recycleBtnIcon.color = mint;
                    if (recycleBtnText)
                    {
                        recycleBtnText.text = L("Geri Dönüştür  +", "Recycle  +") + refund + " DNA";
                        recycleBtnText.color = white;
                    }
                }
            }

            UpdateEnhancedRange(u);
        }

        // ---- Enhanced Targeting Range Disc + Glow Rim ----

        public void PrepareEnhancedRange()
        {
            if (!reach) return;

            reach.startWidth = reach.endWidth = 0.032f;
            reach.startColor = reach.endColor = new Color(0.45f, 1f, 0.86f, 0.90f);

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
                        float body = 0.075f + 0.03f * r * r;
                        float innerRim = Mathf.Clamp01((r - 0.88f) / 0.10f) * 0.18f;
                        float edgeFade = 1f - Mathf.Clamp01((r - 0.975f) / 0.025f);
                        float a = Mathf.Clamp01((body + innerRim) * edgeFade);
                        px[y * sz + x] = new Color32(108, 252, 224, (byte)Mathf.RoundToInt(a * 255f));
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

            var existingGlow = reach.transform.Find("RangeGlowRim");
            if (!existingGlow)
            {
                var glowGo = new GameObject("RangeGlowRim");
                glowGo.transform.SetParent(reach.transform, false);
                rangeGlowRing = glowGo.AddComponent<LineRenderer>();
                ConfigureLine(rangeGlowRing, 0.095f, new Color(0.28f, 0.96f, 0.82f, 0.24f), -6);
                rangeGlowRing.useWorldSpace = false;
                rangeGlowRing.loop = true;
                rangeGlowRing.positionCount = 80;
                for (int i = 0; i < 80; i++)
                {
                    float a = i * Mathf.PI / 40f;
                    rangeGlowRing.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
                }
            }
            else
            {
                rangeGlowRing = existingGlow.GetComponent<LineRenderer>();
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
            reach.startColor = reach.endColor = new Color(blended.r, blended.g, blended.b, 0.92f);
            if (rangeGlowRing)
                rangeGlowRing.startColor = rangeGlowRing.endColor = new Color(blended.r, blended.g, blended.b, 0.24f);
            if (rangeDisc)
                rangeDisc.color = new Color(blended.r, blended.g, blended.b, 1f);
        }

        // ---- Modern Settings Panel (Icons 4, 8, 9, 10, 11) ----

        public void BuildModernSettings()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicSettings");

            var root = UiRect("DynamicSettings", content, Vector2.zero, new Vector2(1080f, 1920f));
            UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.01f, 0.042f, 0.075f, 1f), true, false);

            UiText("Title", root, L("A Y A R L A R", "S E T T I N G S"), new Vector2(0f, 690f), new Vector2(960f, 92f), 58, white, TextAnchor.MiddleCenter, true);
            UiText("Subtitle", root, L("Ses, dil ve geri bildirim", "Audio, language and feedback"), new Vector2(0f, 616f), new Vector2(900f, 44f), 28, mint, TextAnchor.MiddleCenter, false);
            UiBox("Divider", root, new Vector2(0f, 566f), new Vector2(780f, 3f), new Color(0.37f, 0.95f, 0.82f, 0.45f), false, false);

            BuildSettingRow(root, 4, L("Dil", "Language"), save.english ? "English" : "Türkçe", true, 360f, () =>
            {
                save.english = !save.english;
                Persist();
                uiDirty = true;
            }, "TR / EN");

            BuildSettingRow(root, 8, L("Müzik", "Music"), L("Ortam melodisi", "Ambient melody"), !save.muteMusic, 155f, () =>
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

            BuildSettingRow(root, 9, L("Efektler", "Effects"), L("Savaş ve arayüz sesleri", "Combat and UI audio"), save.sound, -50f, () =>
            {
                save.sound = !save.sound;
                Persist();
                uiDirty = true;
            });

            BuildSettingRow(root, 10, L("Titreşim", "Vibration"), L("Dalga ve hasar bildirimi", "Wave and impact haptics"), save.haptic, -255f, () =>
            {
                save.haptic = !save.haptic;
                Persist();
                uiDirty = true;
            });

            UiText("Footer", root, L("Çevrim dışı  ·  Android öncelikli  ·  GENESIS", "Offline  ·  Android-first  ·  GENESIS"),
                new Vector2(0f, -540f), new Vector2(920f, 44f), 24, new Color(0.65f, 0.82f, 0.85f, 0.72f), TextAnchor.MiddleCenter, false);

            BuildBackPill(root, -790f, () => { panel = ""; branch = -1; uiDirty = true; });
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

            UiText("Title", card.transform, title, new Vector2(-10f, 20f), new Vector2(440f, 48f), 36, white, TextAnchor.MiddleLeft, false);
            UiText("Sub", card.transform, subtitle, new Vector2(-10f, -26f), new Vector2(440f, 38f), 24, on ? mint : new Color(0.62f, 0.74f, 0.78f), TextAnchor.MiddleLeft, false);

            var pill = UiBox("TogglePill", card.transform, new Vector2(290f, 0f), new Vector2(182f, 70f),
                on ? new Color(0.18f, 0.62f, 0.56f, 0.98f) : bioOff, false, true);
            string badgeLabel = customBadge ?? (on ? L("Açık", "On") : L("Kapalı", "Off"));
            UiText("Badge", pill.transform, badgeLabel, Vector2.zero, new Vector2(168f, 58f), 26, on ? Color.white : new Color(0.75f, 0.82f, 0.86f), TextAnchor.MiddleCenter, false);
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
            UiBox("Backdrop", root, Vector2.zero, new Vector2(1080f, 1920f), new Color(0.008f, 0.038f, 0.070f, 1f), true, false);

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

            UiText("Title", root, L("B İ Y O A R Ş İ V", "B I O A R C H I V E"), new Vector2(0f, 816f), new Vector2(960f, 80f), 54, white, TextAnchor.MiddleCenter, true);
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
                UiText("Name", card.transform, name, new Vector2(0f, -64f), new Vector2(286f, 42f), 27, white, TextAnchor.MiddleCenter, false);
                string sub = exists ? species[i].cost + " DNA" : L("Yakında", "Soon");
                UiText("Cost", card.transform, sub, new Vector2(0f, -100f), new Vector2(286f, 32f), 22, gold, TextAnchor.MiddleCenter, false);
            }

            // Bottom 3x2: 6 Hybrids
            UiText("HybridHeader", root, L("Melezler  ·  Keşfetmek için birleştir", "Hybrids  ·  Merge to discover"),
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
                UiText("Name", card.transform, hName, new Vector2(0f, -60f), new Vector2(286f, 38f), 27, unlocked ? white : new Color(0.68f, 0.76f, 0.80f), TextAnchor.MiddleCenter, unlocked);
                string recipe = HybridRecipe(h);
                var rText = UiText("Recipe", card.transform, recipe, new Vector2(0f, -98f), new Vector2(292f, 34f), 19, unlocked ? mint : gold, TextAnchor.MiddleCenter, false);
                rText.resizeTextForBestFit = true;
                rText.resizeTextMinSize = 15;
                rText.resizeTextMaxSize = 21;
            }

            UiText("Hint", root, L("Detay, istatistik ve Lv1–Lv5 görünüm için bir karta dokun", "Tap any card for stats, recipe and Lv1–Lv5 preview"),
                new Vector2(0f, -634f), new Vector2(960f, 40f), 24, new Color(0.66f, 0.88f, 0.86f, 0.88f), TextAnchor.MiddleCenter, false);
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
                UiText("Title", root, sName + "   /   " + L("Temel Tür", "Base Species"), new Vector2(0f, 756f), new Vector2(960f, 72f), 48, gold, TextAnchor.MiddleCenter, true);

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
                UiText("StatHeaders", statsCard.transform,
                    L("Maliyet          Hasar          Atış/sn          Menzil", "Cost          Damage          Hits/s          Range"),
                    new Vector2(0f, 82f), new Vector2(880f, 40f), 26, mint, TextAnchor.MiddleCenter, false);
                string vals = sp.cost + " DNA          " + sp.damage.ToString("0.#") + "          " + (1f / Mathf.Max(0.1f, sp.interval)).ToString("0.00") + "          " + sp.range.ToString("0.##");
                UiText("StatValues", statsCard.transform, vals, new Vector2(0f, 22f), new Vector2(880f, 52f), 34, white, TextAnchor.MiddleCenter, false);

                string trait = SpeciesTraitLine(id, sp);
                UiText("Trait", statsCard.transform, trait, new Vector2(0f, -54f), new Vector2(860f, 76f), 26, gold, TextAnchor.MiddleCenter, false);

                // Matching hybrid recipes
                string hybHint = BuildMatchingHybridLine(id);
                UiText("HybHeader", root, L("İlgili melez tarifleri", "Hybrid recipes using this species"),
                    new Vector2(0f, -432f), new Vector2(920f, 40f), 26, mint, TextAnchor.MiddleCenter, false);
                UiText("HybList", root, hybHint, new Vector2(0f, -514f), new Vector2(940f, 96f), 26, white, TextAnchor.MiddleCenter, false);
            }
            else
            {
                int h = Mathf.Clamp(id - 6, 0, 5);
                bool unlocked = (save.hybrids & (1 << h)) != 0;

                UiText("Title", root, (unlocked ? HybridName(h) : "???") + "   /   " + L("Melez", "Hybrid"),
                    new Vector2(0f, 756f), new Vector2(960f, 72f), 48, gold, TextAnchor.MiddleCenter, true);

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
                UiText("Note", infoCard.transform, unlocked ? HybridNote(h) : L("Bu melezi görmek için aşağıdaki tarifi birleştir.", "Merge the recipe below to unlock this hybrid."),
                    new Vector2(0f, 40f), new Vector2(860f, 84f), 30, white, TextAnchor.MiddleCenter, false);
                UiText("RecipeLbl", infoCard.transform, L("Tarif", "Recipe"), new Vector2(0f, -44f), new Vector2(860f, 34f), 24, mint, TextAnchor.MiddleCenter, false);
                UiText("RecipeVal", infoCard.transform, HybridRecipe(h), new Vector2(0f, -96f), new Vector2(860f, 48f), 32, gold, TextAnchor.MiddleCenter, false);

                UiText("Tip", root, L("Eş seviyede iki uyumlu canlıyı birleştir. Hedef yuva ana gövde olur.", "Merge two equal-tier compatible units. The target niche stays as base."),
                    new Vector2(0f, -388f), new Vector2(900f, 74f), 26, new Color(0.72f, 0.90f, 0.88f), TextAnchor.MiddleCenter, false);
            }
        }

        string SpeciesTraitLine(int id, GenesisSpecies sp)
        {
            if (id == 0) return L("Hızlı tek hedef biyoelektrik atışı.", "Rapid single-target bioelectric pulses.");
            if (id == 1) return L("Zırh delen alan hasarlı spor saldırısı.", "Armor-piercing splash spore bursts.");
            if (id == 2) return L("Hedefleri yavaşlatır, hızlılara +%35 hasar verir.", "Slows targets and deals +35% damage vs Swift.");
            if (id == 3) return L("Zehir DoT ve zırhlı/boss düşmanlara +%45 hasar.", "Venom DoT and +45% bonus damage vs Armored/Boss.");
            if (id == 4) return L("Geniş patlayıcı alan ve sürülere +%55 hasar.", "Wide explosive splash and +55% bonus vs Swarm.");
            if (id == 5) return L("Dalga başına +1 kalkan ve yakındaki dostlara +%18 hasar.", "+1 capped shield per wave and +18% nearby ally aura.");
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

        public void BuildMenuPolish()
        {
            if (!content) return;
            ClearDynamicChild(content, "DynamicMenuPolish");

            var overlay = UiRect("DynamicMenuPolish", content, Vector2.zero, new Vector2(1080f, 1920f));
            menuShimmer = null;
            menuShimmerHost = null;

            var buttons = content.GetComponentsInChildren<Button>(true);
            float bestWidth = 0f;
            foreach (var b in buttons)
            {
                if (!b || b.transform.IsChildOf(overlay)) continue;
                var rt = b.GetComponent<RectTransform>();
                if (!rt || rt.parent != content) continue;

                // Subtle organic bioluminescent frame border hugging each button without shifting it
                var frame = UiBox("MenuFrame_" + b.name, overlay, rt.anchoredPosition, rt.sizeDelta + new Vector2(14f, 14f),
                    new Color(0.37f, 0.95f, 0.82f, 0.22f), false, true);
                frame.transform.SetAsFirstSibling();

                // Track the largest primary button (Play / Select Biome) for gentle shimmer accent
                if (rt.sizeDelta.x > bestWidth)
                {
                    bestWidth = rt.sizeDelta.x;
                    menuShimmerHost = rt;
                }
            }

            // Skip rectangular PlayShimmer bar so primary button text stays crisp and legible.
            menuShimmer = null;
            menuShimmerHost = null;

            // Crisp bio shadow/outline polish on existing menu texts
            foreach (var t in content.GetComponentsInChildren<Text>(true))
            {
                if (!t || t.transform.IsChildOf(overlay)) continue;
                ApplyBioTextStyle(t, t.fontSize >= 40);
            }
        }

        // Optional per-frame lightweight polish hook (call from TickHud or Update)
        public void TickUIUpgrade()
        {
            // Pulse recycle button smoothly while awaiting 2nd-tap confirmation
            if (phase == Phase.Battle && recycleBtnGo && recycleBtnGo.activeSelf && recycleBtnBg && selected >= 0 && recycleConfirmSlot == selected)
            {
                float p = Mathf.PingPong(visualTime * 3.8f, 1f);
                recycleBtnBg.color = Color.Lerp(bioAmber, bioAmberBright, p);
            }

            // Gentle organic shimmer glide across MainMenu primary button
            if (phase == Phase.Menu && panel == "" && menuShimmer && menuShimmerHost)
            {
                float cycle = Mathf.Repeat((visualTime - shimmerSeed) * 0.38f, 1.4f);
                bool show = cycle <= 1f;
                if (menuShimmer.gameObject.activeSelf != show)
                    menuShimmer.gameObject.SetActive(show);
                if (show)
                {
                    float halfW = menuShimmerHost.sizeDelta.x * 0.44f;
                    float x = Mathf.Lerp(-halfW, halfW, cycle);
                    menuShimmer.anchoredPosition = menuShimmerHost.anchoredPosition + new Vector2(x, 0f);
                    float a = Mathf.Sin(cycle * Mathf.PI) * 0.16f;
                    var img = menuShimmer.GetComponent<Image>();
                    if (img) img.color = new Color(0.82f, 1f, 0.96f, a);
                }
            }
        }
    }
}
