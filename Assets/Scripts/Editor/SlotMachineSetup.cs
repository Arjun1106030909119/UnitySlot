using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnitySlot.Audio;
using UnitySlot.Core;
using UnitySlot.Data;
using UnitySlot.Slot;
using UnitySlot.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace UnitySlot.Editor
{
    /// <summary>
    /// Builds SymbolData assets, Reel prefab, and the complete playable SlotMachine.unity scene
    /// with pixel-accurate cabinet/lever/reel alignment and all Inspector references wired.
    /// </summary>
    [InitializeOnLoad]
    public static class SlotMachineSetup
    {
        private const string ArtFolder = "Assets/Slot Machine/Slot Machine/";
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";
        private const string ScriptableObjectsFolder = "Assets/ScriptableObjects/";
        private const string PrefabsFolder = "Assets/Prefabs/";

        static SlotMachineSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PrefabsFolder + "Reel.prefab") && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    BuildCompleteGame();
                }
            };
        }

        [MenuItem("Slot Machine/Build Complete Slot Machine Game", false, 1)]
        public static void BuildCompleteGame()
        {
            Directory.CreateDirectory(ScriptableObjectsFolder);
            Directory.CreateDirectory(PrefabsFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            // 1. Load all provided sprites
            Sprite bgSprite = LoadSingleSprite("bg_gradient.png");
            Sprite cabinetFrame = LoadSingleSprite("slot-machine4.png");
            Sprite[] reelBackdrops = LoadMultipleSprites("slot-machine5.png");
            Sprite leverUp = LoadSingleSprite("slot-machine2.png");
            Sprite leverDown = LoadSingleSprite("slot-machine3.png");
            Sprite middleBox = LoadSingleSprite("slot_machine_Middle_box.png");
            Sprite popupSprite = LoadSingleSprite("popup.png");
            Sprite[] closeBtnSprites = LoadMultipleSprites("slot_machine_buttons-02.png");
            Sprite[] rightBtnSprites = LoadMultipleSprites("slot_machine_buttons-03.png");
            Sprite[] leftBtnSprites = LoadMultipleSprites("slot_machine_buttons-04.png");
            Sprite[] yesNoSprites = LoadMultipleSprites("Yes_No_Btn.png");

            Sprite sym7Sprite = LoadSingleSprite("slot-symbol1.png");
            Sprite symCherrySprite = LoadSingleSprite("slot-symbol2.png");
            Sprite symBellSprite = LoadSingleSprite("slot-symbol3.png");
            Sprite[] symBarAll = LoadMultipleSprites("slot-symbol4.png");
            Sprite symBarSprite = symBarAll.Length > 0 ? symBarAll[0] : null;

            // 2. Create / update SymbolData ScriptableObjects
            SymbolData sym7 = CreateOrUpdateSymbol("Symbol_7", "7", "Red 7", sym7Sprite, 2, 20, 0, new Color(1f, 0.35f, 0.25f));
            SymbolData symBell = CreateOrUpdateSymbol("Symbol_Bell", "bell", "Gold Bell", symBellSprite, 4, 10, 0, new Color(1f, 0.85f, 0.25f));
            SymbolData symBar = CreateOrUpdateSymbol("Symbol_Bar", "bar", "BAR", symBarSprite, 6, 6, 0, new Color(0.65f, 0.9f, 1f));
            SymbolData symCherry = CreateOrUpdateSymbol("Symbol_Cherry", "cherry", "Cherry", symCherrySprite, 8, 4, 2, new Color(1f, 0.45f, 0.55f));
            SymbolData[] symbolPool = { sym7, symBell, symBar, symCherry };

            // 3. Create Reel Prefab
            GameObject reelPrefab = CreateReelPrefab(symCherrySprite);

            // 4. Create Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.031f, 0.149f, 1f);
            camObj.AddComponent<AudioListener>();

            // EventSystem
            GameObject eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<StandaloneInputModule>();
#endif

            // Main Canvas (1920x1080)
            GameObject canvasObj = new GameObject("MainCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasObj.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Background
            Image bgImg = CreateImage("Background", canvasObj.transform, bgSprite);
            StretchFull(bgImg.rectTransform);
            bgImg.raycastTarget = false;

            // Top Bar (anchored to Top-Center so it never clips on 16:10 / 960x600 WebGL)
            RectTransform topBar = CreateRect("TopBar", canvasObj.transform, new Vector2(0f, -18f), new Vector2(1760f, 92f));
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            Image titleBadge = CreateImage("TitleBadge", topBar, middleBox);
            titleBadge.rectTransform.anchoredPosition = new Vector2(-560f, 0f);
            titleBadge.rectTransform.sizeDelta = new Vector2(460f, 84f);
            Text titleTxt = CreateText("TitleText", titleBadge.transform, "LUCKY 777 SLOTS", uiFont, 32, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f));
            StretchFull(titleTxt.rectTransform, 14f);

            Button paytableBtn = CreateLabeledBoxButton("PaytableButton", topBar, new Vector2(360f, 0f), new Vector2(210f, 78f), middleBox, uiFont, "PAYTABLE", 24, Color.white, out _);
            Button soundBtn = CreateLabeledBoxButton("SoundToggleButton", topBar, new Vector2(585f, 0f), new Vector2(210f, 78f), middleBox, uiFont, "SOUND: ON", 24, new Color(0.55f, 1f, 0.7f), out Text soundLabelTxt);
            Button resetBtn = CreateLabeledBoxButton("ResetButton", topBar, new Vector2(795f, 0f), new Vector2(175f, 78f), middleBox, uiFont, "RESET", 24, new Color(1f, 0.7f, 0.5f), out _);

            // Centerpiece Slot Machine Cabinet (exact slot-machine4_0 size: 617 x 624, scaled 1.08x)
            RectTransform cabinetRoot = CreateRect("SlotMachineCabinet", canvasObj.transform, new Vector2(0f, 12f), new Vector2(617f, 624f));
            cabinetRoot.localScale = new Vector3(1.08f, 1.08f, 1f);

            // Exact reel window offsets relative to slot-machine4_0 center (444.5, 312)
            Vector2[] reelOffsets =
            {
                new Vector2(-161.5f, -39f),
                new Vector2(-31.5f, -39f),
                new Vector2(98.5f, -39f)
            };

            // Reel Backdrops
            RectTransform backdropsParent = CreateRect("ReelBackdrops", cabinetRoot, Vector2.zero, new Vector2(617f, 624f));
            for (int i = 0; i < 3; i++)
            {
                Sprite bd = i < reelBackdrops.Length ? reelBackdrops[i] : null;
                Image bdImg = CreateImage($"ReelBackdrop_{i}", backdropsParent, bd);
                bdImg.rectTransform.anchoredPosition = reelOffsets[i];
                bdImg.rectTransform.sizeDelta = new Vector2(110f, 212f);
                bdImg.raycastTarget = false;
            }

            // Reels Container + 3 ReelController instances
            RectTransform reelsParent = CreateRect("ReelsContainer", cabinetRoot, Vector2.zero, new Vector2(617f, 624f));
            ReelController[] reelControllers = new ReelController[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject reelGo = (GameObject)PrefabUtility.InstantiatePrefab(reelPrefab, reelsParent);
                reelGo.name = $"Reel_{i}";
                RectTransform reelRt = reelGo.GetComponent<RectTransform>();
                reelRt.anchoredPosition = reelOffsets[i];
                reelControllers[i] = reelGo.GetComponent<ReelController>();
            }

            // Center Payline Highlight Band
            Image paylineBand = CreateImage("PaylineIndicator", cabinetRoot, null);
            paylineBand.color = new Color(1f, 0.85f, 0.2f, 0.18f);
            paylineBand.raycastTarget = false;
            paylineBand.rectTransform.anchoredPosition = new Vector2(-31.5f, -39f);
            paylineBand.rectTransform.sizeDelta = new Vector2(382f, 70f);

            // Cabinet Frame (transparent reel windows)
            Image frameImg = CreateImage("CabinetFrame", cabinetRoot, cabinetFrame);
            frameImg.rectTransform.anchoredPosition = Vector2.zero;
            frameImg.rectTransform.sizeDelta = new Vector2(617f, 624f);
            frameImg.raycastTarget = false;

            // Interactive Lever (exact slot-machine2_0 position & size: 94 x 272 at +274.5, -119)
            Image leverImg = CreateImage("LeverButton", cabinetRoot, leverUp);
            leverImg.rectTransform.anchoredPosition = new Vector2(274.5f, -119f);
            leverImg.rectTransform.sizeDelta = new Vector2(94f, 272f);
            Button leverBtn = leverImg.gameObject.AddComponent<Button>();
            leverBtn.targetGraphic = leverImg;
            leverBtn.transition = Selectable.Transition.ColorTint;

            // Lower Cabinet Status Banner
            Image statusBanner = CreateImage("StatusBanner", cabinetRoot, middleBox);
            statusBanner.rectTransform.anchoredPosition = new Vector2(-31.5f, -242f);
            statusBanner.rectTransform.sizeDelta = new Vector2(390f, 76f);
            statusBanner.raycastTarget = false;
            Text statusText = CreateText("StatusText", statusBanner.transform, "PRESS SPIN OR PULL LEVER!", uiFont, 22, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.72f));
            StretchFull(statusText.rectTransform, 14f);

            // Bottom Control Deck (anchored to Bottom-Center so it never clips on any aspect ratio)
            RectTransform controlDeck = CreateRect("ControlDeck", canvasObj.transform, new Vector2(0f, 22f), new Vector2(1600f, 132f));
            controlDeck.anchorMin = new Vector2(0.5f, 0f);
            controlDeck.anchorMax = new Vector2(0.5f, 0f);
            controlDeck.pivot = new Vector2(0.5f, 0f);

            Text balanceValTxt = CreateStatBox("BalancePanel", controlDeck, new Vector2(-520f, 0f), new Vector2(320f, 116f), middleBox, uiFont, "BALANCE", "$1,000", new Color(0.45f, 1f, 0.65f));

            RectTransform betGroup = CreateRect("BetSelector", controlDeck, new Vector2(-140f, 0f), new Vector2(390f, 116f));
            Button betDecBtn = CreateSpriteSwapButton("BetDecreaseButton", betGroup, new Vector2(-145f, 0f), new Vector2(78f, 90f), leftBtnSprites);
            Text betValTxt = CreateStatBox("BetDisplayBox", betGroup, Vector2.zero, new Vector2(210f, 116f), middleBox, uiFont, "BET", "$10", Color.white);
            Button betIncBtn = CreateSpriteSwapButton("BetIncreaseButton", betGroup, new Vector2(145f, 0f), new Vector2(78f, 90f), rightBtnSprites);

            Button spinBtn = CreateLabeledBoxButton("SpinButton", controlDeck, new Vector2(230f, 0f), new Vector2(290f, 124f), middleBox, uiFont, "SPIN", 40, new Color(1f, 0.85f, 0.25f), out _);
            spinBtn.image.color = new Color(1f, 0.92f, 0.72f, 1f);

            Text winValTxt = CreateStatBox("WinPanel", controlDeck, new Vector2(570f, 0f), new Vector2(320f, 116f), middleBox, uiFont, "LAST WIN", "$0", new Color(1f, 0.84f, 0.25f));

            // Popups
            GameObject paytablePopup = CreatePaytablePopup(canvasObj.transform, popupSprite, closeBtnSprites, uiFont, sym7Sprite, symBellSprite, symBarSprite, symCherrySprite, out Button closePaytableBtn);
            GameObject confirmPopup = CreateConfirmPopup(canvasObj.transform, popupSprite, yesNoSprites, uiFont, out Button yesBtn, out Button noBtn);

            // 5. Managers GameObject & Wiring
            GameObject managersGo = new GameObject("GameManagers");
            GameManager gameManager = managersGo.AddComponent<GameManager>();
            SlotMachineController slotController = managersGo.AddComponent<SlotMachineController>();
            PayoutManager payoutManager = managersGo.AddComponent<PayoutManager>();
            UIManager uiManager = managersGo.AddComponent<UIManager>();
            AudioManager audioManager = managersGo.AddComponent<AudioManager>();

            // Wire SlotMachineController
            SerializedObject slotSo = new SerializedObject(slotController);
            SetObjectArray(slotSo.FindProperty("reels"), reelControllers);
            SetObjectArray(slotSo.FindProperty("symbolPool"), symbolPool);
            slotSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire UIManager
            SerializedObject uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("balanceText").objectReferenceValue = balanceValTxt;
            uiSo.FindProperty("betText").objectReferenceValue = betValTxt;
            uiSo.FindProperty("winText").objectReferenceValue = winValTxt;
            uiSo.FindProperty("statusText").objectReferenceValue = statusText;
            uiSo.FindProperty("soundLabelText").objectReferenceValue = soundLabelTxt;
            uiSo.FindProperty("spinButton").objectReferenceValue = spinBtn;
            uiSo.FindProperty("leverButton").objectReferenceValue = leverBtn;
            uiSo.FindProperty("betDecreaseButton").objectReferenceValue = betDecBtn;
            uiSo.FindProperty("betIncreaseButton").objectReferenceValue = betIncBtn;
            uiSo.FindProperty("paytableButton").objectReferenceValue = paytableBtn;
            uiSo.FindProperty("soundToggleButton").objectReferenceValue = soundBtn;
            uiSo.FindProperty("resetButton").objectReferenceValue = resetBtn;
            uiSo.FindProperty("paytablePopup").objectReferenceValue = paytablePopup;
            uiSo.FindProperty("closePaytableButton").objectReferenceValue = closePaytableBtn;
            uiSo.FindProperty("confirmResetPopup").objectReferenceValue = confirmPopup;
            uiSo.FindProperty("confirmYesButton").objectReferenceValue = yesBtn;
            uiSo.FindProperty("confirmNoButton").objectReferenceValue = noBtn;
            uiSo.FindProperty("leverImage").objectReferenceValue = leverImg;
            uiSo.FindProperty("leverUpSprite").objectReferenceValue = leverUp;
            uiSo.FindProperty("leverDownSprite").objectReferenceValue = leverDown;
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire GameManager
            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("slotMachine").objectReferenceValue = slotController;
            gmSo.FindProperty("payoutManager").objectReferenceValue = payoutManager;
            gmSo.FindProperty("uiManager").objectReferenceValue = uiManager;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // Save Scene & Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SlotMachineSetup] Complete playable SlotMachine scene built at " + ScenePath);
        }

        private static SymbolData CreateOrUpdateSymbol(
            string assetName,
            string id,
            string displayName,
            Sprite sprite,
            int weight,
            int threeMult,
            int twoMult,
            Color glowColor)
        {
            string path = ScriptableObjectsFolder + assetName + ".asset";
            SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SymbolData>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.Configure(id, displayName, sprite, weight, threeMult, twoMult, glowColor);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateReelPrefab(Sprite defaultSprite)
        {
            GameObject root = new GameObject("Reel");
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(110f, 212f);
            root.AddComponent<RectMask2D>();
            ReelController controller = root.AddComponent<ReelController>();

            const int slotCount = 5;
            RectTransform[] slotRts = new RectTransform[slotCount];
            Image[] slotImgs = new Image[slotCount];

            for (int i = 0; i < slotCount; i++)
            {
                GameObject slotGo = new GameObject($"SymbolSlot_{i}");
                slotGo.transform.SetParent(root.transform, false);
                Image img = slotGo.AddComponent<Image>();
                img.sprite = defaultSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;

                RectTransform rt = img.rectTransform;
                rt.sizeDelta = new Vector2(68f, 68f);
                rt.anchoredPosition = new Vector2(0f, (2 - i) * 70f);

                slotRts[i] = rt;
                slotImgs[i] = img;
            }

            SerializedObject so = new SerializedObject(controller);
            SetObjectArray(so.FindProperty("symbolSlots"), slotRts);
            SetObjectArray(so.FindProperty("symbolImages"), slotImgs);
            so.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsFolder + "Reel.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static GameObject CreatePaytablePopup(
            Transform parent,
            Sprite popupSprite,
            Sprite[] closeBtnSprites,
            Font font,
            Sprite sym7,
            Sprite symBell,
            Sprite symBar,
            Sprite symCherry,
            out Button closeBtn)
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

            Text note = CreateText("FooterNote", panel.transform, "Match symbols on the center payline to win! Press SPACE to Spin.", font, 22, TextAnchor.MiddleCenter, new Color(0.8f, 0.85f, 1f));
            note.rectTransform.anchoredPosition = new Vector2(0f, -210f);
            note.rectTransform.sizeDelta = new Vector2(780f, 50f);

            closeBtn = CreateSpriteSwapButton("ClosePaytableButton", panel.transform, new Vector2(420f, 220f), new Vector2(76f, 76f), closeBtnSprites);
            overlay.SetActive(false);
            return overlay;
        }

        private static GameObject CreateConfirmPopup(
            Transform parent,
            Sprite popupSprite,
            Sprite[] yesNoSprites,
            Font font,
            out Button yesBtn,
            out Button noBtn)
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

            Sprite[] yesSet = yesNoSprites.Length >= 5 ? new[] { yesNoSprites[0], yesNoSprites[2], yesNoSprites[4] } : System.Array.Empty<Sprite>();
            Sprite[] noSet = yesNoSprites.Length >= 6 ? new[] { yesNoSprites[1], yesNoSprites[3], yesNoSprites[5] } : System.Array.Empty<Sprite>();

            yesBtn = CreateSpriteSwapButton("YesButton", panel.transform, new Vector2(-145f, -85f), new Vector2(220f, 86f), yesSet);
            noBtn = CreateSpriteSwapButton("NoButton", panel.transform, new Vector2(145f, -85f), new Vector2(220f, 86f), noSet);

            overlay.SetActive(false);
            return overlay;
        }

        private static Text CreateStatBox(string name, Transform parent, Vector2 pos, Vector2 size, Sprite boxSprite, Font font, string label, string value, Color valueColor)
        {
            Image box = CreateImage(name, parent, boxSprite);
            box.rectTransform.anchoredPosition = pos;
            box.rectTransform.sizeDelta = size;
            box.raycastTarget = false;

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
            return valText;
        }

        private static Button CreateLabeledBoxButton(string name, Transform parent, Vector2 pos, Vector2 size, Sprite boxSprite, Font font, string label, int fontSize, Color textColor, out Text labelTxt)
        {
            Image img = CreateImage(name, parent, boxSprite);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            labelTxt = CreateText("Label", img.transform, label, font, fontSize, TextAnchor.MiddleCenter, textColor);
            StretchFull(labelTxt.rectTransform, 12f);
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
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = states[1],
                    pressedSprite = states[2],
                    disabledSprite = states.Length >= 4 ? states[3] : states[0]
                };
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

        private static void SetObjectArray<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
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
