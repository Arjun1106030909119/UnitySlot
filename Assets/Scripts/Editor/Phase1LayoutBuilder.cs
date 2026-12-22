using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace UnitySlot.Editor
{
    /// <summary>
    /// Phase 1 Editor utility: builds the responsive 1920x1080 Slot Machine scene layout
    /// using the provided artwork in Assets/Slot Machine/Slot Machine/.
    /// </summary>
    public static class Phase1LayoutBuilder
    {
        private const string ArtFolder = "Assets/Slot Machine/Slot Machine/";
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";

        [MenuItem("Slot Machine/Phase 1 - Build Scene Layout", false, 10)]
        public static void BuildPhase1Layout()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.031f, 0.149f, 1f);
            camObj.AddComponent<AudioListener>();

            // 2. EventSystem (Input System compatible)
            GameObject eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. Main Canvas (1920x1080 responsive)
            GameObject canvasObj = new GameObject("MainCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Load sprites
            Sprite bgSprite = LoadSingleSprite("bg_gradient.png");
            Sprite cabinetFrame = LoadSingleSprite("slot-machine4.png");
            Sprite[] reelBackdrops = LoadMultipleSprites("slot-machine5.png");
            Sprite leverUp = LoadSingleSprite("slot-machine2.png");
            Sprite middleBox = LoadSingleSprite("slot_machine_Middle_box.png");
            Sprite popupSprite = LoadSingleSprite("popup.png");
            Sprite[] closeBtnSprites = LoadMultipleSprites("slot_machine_buttons-02.png");
            Sprite[] rightBtnSprites = LoadMultipleSprites("slot_machine_buttons-03.png");
            Sprite[] leftBtnSprites = LoadMultipleSprites("slot_machine_buttons-04.png");
            Sprite[] yesNoSprites = LoadMultipleSprites("Yes_No_Btn.png");

            Sprite sym7 = LoadSingleSprite("slot-symbol1.png");
            Sprite symCherry = LoadSingleSprite("slot-symbol2.png");
            Sprite symBell = LoadSingleSprite("slot-symbol3.png");
            Sprite[] symBarAll = LoadMultipleSprites("slot-symbol4.png");
            Sprite symBar = symBarAll.Length > 0 ? symBarAll[0] : null;

            // 4. Fullscreen Background
            Image bgImg = CreateImage("Background", canvasObj.transform, bgSprite);
            StretchFull(bgImg.rectTransform);

            // 5. Top Bar (Title + Utility Buttons)
            RectTransform topBar = CreateRect("TopBar", canvasObj.transform, new Vector2(0f, 470f), new Vector2(1760f, 100f));
            CreateTitleBadge(topBar, middleBox, uiFont);
            CreateTopUtilityButtons(topBar, middleBox, uiFont);

            // 6. Centerpiece Slot Machine Cabinet (816x624 scaled 1.18x -> ~963x736)
            RectTransform cabinetRoot = CreateRect("SlotMachineCabinet", canvasObj.transform, new Vector2(0f, 45f), new Vector2(816f, 624f));
            cabinetRoot.localScale = new Vector3(1.18f, 1.18f, 1f);

            // 6a. Reel window backdrops (exact coordinates from slot-machine5.png)
            Vector2[] reelOffsets =
            {
                new Vector2(-125f, -39f),
                new Vector2(5f, -39f),
                new Vector2(135f, -39f)
            };

            Transform backdropsParent = CreateRect("ReelBackdrops", cabinetRoot, Vector2.zero, new Vector2(816f, 624f));
            for (int i = 0; i < 3; i++)
            {
                Sprite bd = i < reelBackdrops.Length ? reelBackdrops[i] : null;
                Image bdImg = CreateImage($"ReelBackdrop_{i}", backdropsParent, bd);
                bdImg.rectTransform.anchoredPosition = reelOffsets[i];
                bdImg.rectTransform.sizeDelta = new Vector2(110f, 212f);
            }

            // 6b. Masked Reel Windows (3 reels x 3 visible rows)
            Transform reelsParent = CreateRect("ReelsContainer", cabinetRoot, Vector2.zero, new Vector2(816f, 624f));
            Sprite[] previewSymbols = { sym7, symCherry, symBell, symBar };
            for (int i = 0; i < 3; i++)
            {
                RectTransform reelMask = CreateRect($"Reel_{i}", reelsParent, reelOffsets[i], new Vector2(110f, 212f));
                reelMask.gameObject.AddComponent<RectMask2D>();

                // Preview symbols for Phase 1 layout verification (3 visible rows)
                for (int row = -1; row <= 1; row++)
                {
                    Sprite s = previewSymbols[(i + row + 4) % previewSymbols.Length];
                    Image symImg = CreateImage($"PreviewSymbol_{row + 1}", reelMask, s);
                    symImg.preserveAspect = true;
                    symImg.rectTransform.anchoredPosition = new Vector2(0f, row * 70f);
                    symImg.rectTransform.sizeDelta = new Vector2(68f, 68f);
                }
            }

            // 6c. Center Payline Highlight Bar
            Image paylineImg = CreateImage("PaylineIndicator", cabinetRoot, null);
            paylineImg.color = new Color(1f, 0.84f, 0.2f, 0.22f);
            paylineImg.raycastTarget = false;
            paylineImg.rectTransform.anchoredPosition = new Vector2(5f, -39f);
            paylineImg.rectTransform.sizeDelta = new Vector2(400f, 68f);

            // 6d. Cabinet Frame (transparent reel windows)
            Image frameImg = CreateImage("CabinetFrame", cabinetRoot, cabinetFrame);
            frameImg.rectTransform.anchoredPosition = Vector2.zero;
            frameImg.rectTransform.sizeDelta = new Vector2(816f, 624f);
            frameImg.raycastTarget = false;

            // 6e. Interactive Lever (clickable to spin)
            Image leverImg = CreateImage("LeverButton", cabinetRoot, leverUp);
            leverImg.rectTransform.anchoredPosition = Vector2.zero;
            leverImg.rectTransform.sizeDelta = new Vector2(816f, 624f);
            // Only raycast on the right side? Button on a smaller hit area is cleaner:
            leverImg.raycastTarget = false;
            RectTransform leverHitArea = CreateRect("LeverHitArea", cabinetRoot, new Vector2(360f, -60f), new Vector2(110f, 240f));
            Image leverHitImg = leverHitArea.gameObject.AddComponent<Image>();
            leverHitImg.color = new Color(1f, 1f, 1f, 0f);
            leverHitArea.gameObject.AddComponent<Button>();

            // 6f. Lower Cabinet Status Banner
            Image statusBanner = CreateImage("StatusBanner", cabinetRoot, middleBox);
            statusBanner.rectTransform.anchoredPosition = new Vector2(5f, -252f);
            statusBanner.rectTransform.sizeDelta = new Vector2(420f, 88f);
            Text statusText = CreateText("StatusText", statusBanner.transform, "PRESS SPIN TO PLAY!", uiFont, 26, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.72f));
            StretchFull(statusText.rectTransform, 16f);

            // 7. Bottom Control Deck
            RectTransform controlDeck = CreateRect("ControlDeck", canvasObj.transform, new Vector2(0f, -430f), new Vector2(1600f, 140f));

            // Balance Box
            CreateStatBox("BalancePanel", controlDeck, new Vector2(-520f, 0f), new Vector2(320f, 118f), middleBox, uiFont, "BALANCE", "$1,000", new Color(0.45f, 1f, 0.65f));

            // Bet Selector
            RectTransform betGroup = CreateRect("BetSelector", controlDeck, new Vector2(-140f, 0f), new Vector2(390f, 118f));
            CreateSpriteSwapButton("BetDecreaseButton", betGroup, new Vector2(-145f, 0f), new Vector2(78f, 92f), leftBtnSprites);
            CreateStatBox("BetDisplayBox", betGroup, Vector2.zero, new Vector2(210f, 118f), middleBox, uiFont, "BET", "$10", Color.white);
            CreateSpriteSwapButton("BetIncreaseButton", betGroup, new Vector2(145f, 0f), new Vector2(78f, 92f), rightBtnSprites);

            // Spin Button
            Button spinBtn = CreateLabeledBoxButton("SpinButton", controlDeck, new Vector2(230f, 0f), new Vector2(290f, 126f), middleBox, uiFont, "SPIN", 40, new Color(1f, 0.85f, 0.25f));
            spinBtn.image.color = new Color(1f, 0.92f, 0.7f, 1f);

            // Last Win Box
            CreateStatBox("WinPanel", controlDeck, new Vector2(570f, 0f), new Vector2(320f, 118f), middleBox, uiFont, "LAST WIN", "$0", new Color(1f, 0.84f, 0.25f));

            // 8. Paytable Popup (hidden by default)
            CreatePaytablePopup(canvasObj.transform, popupSprite, closeBtnSprites, uiFont, sym7, symBell, symBar, symCherry);

            // 9. Refill / Reset Popup (hidden by default)
            CreateConfirmPopup(canvasObj.transform, popupSprite, yesNoSprites, uiFont);

            // Save Scene & Register in Build Settings
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);

            Debug.Log("[Phase 1] SlotMachine scene layout created at " + ScenePath);
        }

        private static void CreateTitleBadge(Transform parent, Sprite boxSprite, Font font)
        {
            Image badge = CreateImage("TitleBadge", parent, boxSprite);
            badge.rectTransform.anchoredPosition = new Vector2(-560f, 0f);
            badge.rectTransform.sizeDelta = new Vector2(460f, 92f);
            Text title = CreateText("TitleText", badge.transform, "LUCKY 777 SLOTS", font, 32, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
            StretchFull(title.rectTransform, 14f);
        }

        private static void CreateTopUtilityButtons(Transform parent, Sprite boxSprite, Font font)
        {
            CreateLabeledBoxButton("PaytableButton", parent, new Vector2(360f, 0f), new Vector2(210f, 82f), boxSprite, font, "PAYTABLE", 24, Color.white);
            CreateLabeledBoxButton("SoundToggleButton", parent, new Vector2(590f, 0f), new Vector2(210f, 82f), boxSprite, font, "SOUND: ON", 24, new Color(0.55f, 1f, 0.7f));
            CreateLabeledBoxButton("ResetButton", parent, new Vector2(800f, 0f), new Vector2(180f, 82f), boxSprite, font, "RESET", 24, new Color(1f, 0.7f, 0.5f));
        }

        private static void CreatePaytablePopup(
            Transform parent,
            Sprite popupSprite,
            Sprite[] closeBtnSprites,
            Font font,
            Sprite sym7,
            Sprite symBell,
            Sprite symBar,
            Sprite symCherry)
        {
            GameObject overlay = new GameObject("PaytablePopup");
            overlay.transform.SetParent(parent, false);
            Image dim = overlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            StretchFull(dim.rectTransform);

            Image panel = CreateImage("PopupPanel", overlay.transform, popupSprite);
            panel.rectTransform.sizeDelta = new Vector2(960f, 560f);

            Text header = CreateText("Header", panel.transform, "PAYTABLE & RULES", font, 38, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
            header.rectTransform.anchoredPosition = new Vector2(0f, 200f);
            header.rectTransform.sizeDelta = new Vector2(700f, 70f);

            (Sprite sprite, string label)[] rows =
            {
                (sym7, "3 x RED 7  =  20x BET  (JACKPOT!)"),
                (symBell, "3 x GOLD BELL  =  10x BET"),
                (symBar, "3 x BAR  =  6x BET"),
                (symCherry, "3 x CHERRY  =  4x BET   |   2 x CHERRY  =  2x BET")
            };

            for (int i = 0; i < rows.Length; i++)
            {
                float y = 90f - i * 82f;
                Image icon = CreateImage($"RowIcon_{i}", panel.transform, rows[i].sprite);
                icon.preserveAspect = true;
                icon.rectTransform.anchoredPosition = new Vector2(-310f, y);
                icon.rectTransform.sizeDelta = new Vector2(64f, 64f);

                Text desc = CreateText($"RowText_{i}", panel.transform, rows[i].label, font, 26, TextAnchor.MiddleLeft, Color.white);
                desc.rectTransform.anchoredPosition = new Vector2(55f, y);
                desc.rectTransform.sizeDelta = new Vector2(640f, 64f);
            }

            Text note = CreateText("FooterNote", panel.transform, "Match symbols on the center payline to win!", font, 22, TextAnchor.MiddleCenter, new Color(0.8f, 0.85f, 1f));
            note.rectTransform.anchoredPosition = new Vector2(0f, -210f);
            note.rectTransform.sizeDelta = new Vector2(760f, 50f);

            CreateSpriteSwapButton("ClosePaytableButton", panel.transform, new Vector2(420f, 220f), new Vector2(76f, 76f), closeBtnSprites);

            overlay.SetActive(false);
        }

        private static void CreateConfirmPopup(Transform parent, Sprite popupSprite, Sprite[] yesNoSprites, Font font)
        {
            GameObject overlay = new GameObject("ConfirmResetPopup");
            overlay.transform.SetParent(parent, false);
            Image dim = overlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            StretchFull(dim.rectTransform);

            Image panel = CreateImage("PopupPanel", overlay.transform, popupSprite);
            panel.rectTransform.sizeDelta = new Vector2(760f, 400f);

            Text msg = CreateText("MessageText", panel.transform, "REFILL BALANCE TO $1,000?", font, 34, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.7f));
            msg.rectTransform.anchoredPosition = new Vector2(0f, 65f);
            msg.rectTransform.sizeDelta = new Vector2(660f, 120f);

            // YES sprites: _0 normal, _2 highlighted, _4 pressed
            Sprite[] yesSet = yesNoSprites.Length >= 5 ? new[] { yesNoSprites[0], yesNoSprites[2], yesNoSprites[4] } : System.Array.Empty<Sprite>();
            // NO sprites: _1 normal, _3 highlighted, _5 pressed
            Sprite[] noSet = yesNoSprites.Length >= 6 ? new[] { yesNoSprites[1], yesNoSprites[3], yesNoSprites[5] } : System.Array.Empty<Sprite>();

            CreateSpriteSwapButton("YesButton", panel.transform, new Vector2(-145f, -85f), new Vector2(220f, 86f), yesSet);
            CreateSpriteSwapButton("NoButton", panel.transform, new Vector2(145f, -85f), new Vector2(220f, 86f), noSet);

            overlay.SetActive(false);
        }

        private static void CreateStatBox(string name, Transform parent, Vector2 pos, Vector2 size, Sprite boxSprite, Font font, string label, string value, Color valueColor)
        {
            Image box = CreateImage(name, parent, boxSprite);
            box.rectTransform.anchoredPosition = pos;
            box.rectTransform.sizeDelta = size;

            Text labelText = CreateText("Label", box.transform, label, font, 20, TextAnchor.UpperCenter, new Color(0.95f, 0.85f, 0.6f));
            labelText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            labelText.rectTransform.sizeDelta = new Vector2(size.x - 24f, 34f);
            labelText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            labelText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            labelText.rectTransform.pivot = new Vector2(0.5f, 1f);

            Text valText = CreateText("Value", box.transform, value, font, 34, TextAnchor.LowerCenter, valueColor);
            valText.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            valText.rectTransform.sizeDelta = new Vector2(size.x - 24f, 52f);
            valText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            valText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            valText.rectTransform.pivot = new Vector2(0.5f, 0f);
        }

        private static Button CreateLabeledBoxButton(string name, Transform parent, Vector2 pos, Vector2 size, Sprite boxSprite, Font font, string label, int fontSize, Color textColor)
        {
            Image img = CreateImage(name, parent, boxSprite);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            Text txt = CreateText("Label", img.transform, label, font, fontSize, TextAnchor.MiddleCenter, textColor);
            StretchFull(txt.rectTransform, 12f);
            return btn;
        }

        private static Button CreateSpriteSwapButton(string name, Transform parent, Vector2 pos, Vector2 size, Sprite[] states)
        {
            Sprite normal = states.Length > 0 ? states[0] : null;
            Image img = CreateImage(name, parent, normal);
            img.preserveAspect = true;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (states.Length >= 3)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = new SpriteState
                {
                    highlightedSprite = states[1],
                    pressedSprite = states[2],
                    disabledSprite = states.Length >= 4 ? states[3] : states[0]
                };
                btn.spriteState = ss;
            }
            return btn;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            return img;
        }

        private static Text CreateText(string name, Transform parent, string content, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alignment;
            txt.color = color;
            txt.raycastTarget = false;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static Sprite LoadSingleSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + fileName);
        }

        private static Sprite[] LoadMultipleSprites(string fileName)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(ArtFolder + fileName);
            List<Sprite> sprites = new List<Sprite>();
            foreach (Object obj in all)
            {
                if (obj is Sprite s)
                {
                    sprites.Add(s);
                }
            }
            return sprites.ToArray();
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (s.path == scenePath)
                {
                    s.enabled = true;
                    found = true;
                }
            }
            if (!found)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
