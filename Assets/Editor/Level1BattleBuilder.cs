using System.IO;
using System.Linq;
using Orasyon.Battle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Orasyon.EditorTools
{
    /// <summary>
    /// Builds the Bookworm-style battle layout in Level1:
    /// top bar (names, hearts, chapter) · battle stage (parallax background, characters, word preview)
    /// · bottom: buffs (left), letter grid + Attack (center), enemy info (right).
    /// Re-running replaces the BattleCanvas object (manual edits inside it are lost).
    /// </summary>
    public static class Level1BattleBuilder
    {
        private const string TilePrefabPath = "Assets/Resources/TilePrefab.prefab";
        private const string DataFolder     = "Assets/Data/Characters/";
        private const string StoryFolder    = "Assets/Data/Story/";
        private const string TreasureFolder = "Assets/Resources/Treasures/";
        private const string HeartSprite    = "Assets/Sprites/Icons/Hearts/PNG/basic/heart.png";

        /// <summary>Everything that differs between chapters.</summary>
        private sealed class ChapterSpec
        {
            public string   scenePath;
            public string   chapterTitle;
            public string   backgroundPack;
            public int      chapter;          // enemies come from Characters-New/Chapter N (folder order, last = boss)
            public bool     tutorial;
            public string   firstBoard;       // fixed first board (tutorial) or "" for random
            public string   nextStoryAsset;   // dialogue after the boss, or null
            public string   victoryMessage;
            public string   rewardAsset;      // treasure the boss drops (Resources/Treasures)
        }

        private static readonly ChapterSpec Chapter1 = new ChapterSpec
        {
            scenePath      = "Assets/Levels/Level1.unity",
            chapterTitle   = "Chapter 1: The Backyard Mound",
            backgroundPack = "Assets/Sprites/Terrains/1",
            chapter        = 1,
            tutorial       = true,
            firstBoard     = "WORDATESLINGBUKA",
            nextStoryAsset = "Interlude_Chapter1",
            rewardAsset    = "KalasagNgPunso",
            victoryMessage = "The Duwende King retreats into his mound.\nThe backyard is quiet again.",
        };

        private static readonly ChapterSpec Chapter2 = new ChapterSpec
        {
            scenePath      = "Assets/Levels/Level2.unity",
            chapterTitle   = "Chapter 2: The Old Balete",
            backgroundPack = "Assets/Sprites/Terrains/6",
            chapter        = 2,
            tutorial       = false,
            firstBoard     = "",
            nextStoryAsset = "Interlude_Chapter2",
            rewardAsset    = "PanaNgBalete",
            victoryMessage = "The Kapre's smoke drifts away from the old balete.\nHe nods, impressed, and lets you pass.",
        };

        // Chapters 3 to 5. Backgrounds are the closest Terrains packs; swap backgroundPack to change them.
        private static readonly ChapterSpec Chapter3 = new ChapterSpec
        {
            scenePath      = "Assets/Levels/Level3.unity",
            chapterTitle   = "Chapter 3: The Deep Forest",
            backgroundPack = "Assets/Sprites/Terrains/5",   // moonlit blue forest
            chapter        = 3,
            tutorial       = false,
            firstBoard     = "",
            nextStoryAsset = "Interlude_Chapter3",
            rewardAsset    = "KampanaNgGubat",
            victoryMessage = "The Tiyanak's cry fades between the trees.\nThe forest path is quiet at last.",
        };

        private static readonly ChapterSpec Chapter4 = new ChapterSpec
        {
            scenePath      = "Assets/Levels/Level4.unity",
            chapterTitle   = "Chapter 4: The Village Rooftops",
            backgroundPack = "Assets/Sprites/Terrains/2",   // dusk silhouette sky
            chapter        = 4,
            tutorial       = false,
            firstBoard     = "",
            nextStoryAsset = "Interlude_Chapter4",
            rewardAsset    = "AgimatNgBubong",
            victoryMessage = "The Manananggal shrieks and vanishes before the dawn.\nThe rooftops are safe again.",
        };

        private static readonly ChapterSpec Chapter5 = new ChapterSpec
        {
            scenePath      = "Assets/Levels/Level5.unity",
            chapterTitle   = "Chapter 5: The Cosmic Ocean",
            backgroundPack = "Assets/Sprites/Terrains/7",   // water along the shore
            chapter        = 5,
            tutorial       = false,
            firstBoard     = "",
            nextStoryAsset = "Epilogue",
            rewardAsset    = "MataNgBuwan",
            victoryMessage = "The Bakunawa spits out the moon and sinks into the deep.\nLight returns to the whole archipelago.",
        };

        private static readonly Color Wood      = new Color(0.16f, 0.10f, 0.06f, 1f);
        private static readonly Color WoodLight = new Color(0.25f, 0.15f, 0.09f, 1f);
        private static readonly Color WoodDark  = new Color(0.10f, 0.06f, 0.04f, 0.95f);
        private static readonly Color Gold      = new Color(0.88f, 0.68f, 0.30f, 1f);
        private static readonly Color Cream     = new Color(0.97f, 0.91f, 0.76f, 1f);
        private static readonly Color Parchment = new Color(0.96f, 0.89f, 0.70f, 1f);
        private static readonly Color Ink       = new Color(0.28f, 0.16f, 0.07f, 1f);

        private static Sprite roundedSprite, panelSprite, circleSprite;

        [MenuItem("Tools/Orasyon/Rebuild Level 1 Battle UI")]
        public static void Build() => BuildChapter(Chapter1);

        [MenuItem("Tools/Orasyon/Rebuild Level 2 Battle UI")]
        public static void BuildLevel2() => BuildChapter(Chapter2);

        [MenuItem("Tools/Orasyon/Rebuild Level 3 Battle UI")]
        public static void BuildLevel3() => BuildChapter(Chapter3);

        [MenuItem("Tools/Orasyon/Rebuild Level 4 Battle UI")]
        public static void BuildLevel4() => BuildChapter(Chapter4);

        [MenuItem("Tools/Orasyon/Rebuild Level 5 Battle UI")]
        public static void BuildLevel5() => BuildChapter(Chapter5);

        [MenuItem("Tools/Orasyon/Rebuild All Battle Levels (1-5)")]
        public static void BuildAll()
        {
            foreach (var c in new[] { Chapter1, Chapter2, Chapter3, Chapter4, Chapter5 }) BuildChapter(c);
        }

        /// <summary>New chapter scenes start as a copy of Level 2 (camera and event system), then the canvas is rebuilt.</summary>
        private static void EnsureScene(ChapterSpec spec)
        {
            if (File.Exists(spec.scenePath)) return;
            if (!AssetDatabase.CopyAsset("Assets/Levels/Level2.unity", spec.scenePath))
                Debug.LogError($"[Orasyon] Could not create {spec.scenePath}");
            AssetDatabase.Refresh();
        }

        private static void BuildChapter(ChapterSpec spec)
        {
            roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            panelSprite   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            circleSprite  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            MoveIconAssets.Ensure();
            CharacterAssets.EnsureAll();
            TreasureAssets.Ensure();
            SetPointFilter(spec.backgroundPack);
            var tilePrefab = BuildTilePrefab();

            EnsureScene(spec);
            var scene = EditorSceneManager.OpenScene(spec.scenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "BattleCanvas") Object.DestroyImmediate(root);
            EnsureEventSystem(scene);

            // ── Canvas ───────────────────────────────────────────────────────
            var canvasGo = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var canvas = canvasGo.transform;

            var albularyo = Load<CharacterDefinition>(DataFolder + "Albularyo.asset");
            var foes = CharacterAssets.EnemyAssetNames(spec.chapter).Select(n => Load<CharacterDefinition>(DataFolder + n + ".asset")).ToArray();
            var bat = foes[0];   // first foe: shown in the scene before play starts

            // ── Stage (top 560px) ────────────────────────────────────────────
            var stage = Node("Stage", canvas);
            Anchor(stage, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 560));
            stage.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);  // Transparent - show background through
            stage.gameObject.AddComponent<RectMask2D>();

            var parallax = BuildBackground(stage, spec.backgroundPack);

            // Darkens the background as the Bakunawa's eclipse grows (invisible in every other fight)
            var veil = Panel("EclipseVeil", stage, new Color(0.02f, 0.01f, 0.06f, 0f));
            Stretch(veil.rectTransform);
            veil.raycastTarget = false;

            var characters = Node("Characters", stage);
            Stretch(characters);

            var playerAnim = Character("Player", characters, albularyo, -560f);
            var enemyAnim  = Character("Enemy",  characters, bat,       560f);

            var popup = Text("DamagePopupTemplate", characters, "-10", 46, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(popup.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(320, 64));
            var dropIcon = Panel("TreasureDropTemplate", characters, Color.white);
            dropIcon.type = Image.Type.Simple; dropIcon.preserveAspect = true; dropIcon.raycastTarget = false;
            Anchor(dropIcon.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            dropIcon.gameObject.SetActive(false);   // template: copies are made when a boss drops its treasure
            popup.outlineWidth = 0.2f;
            popup.outlineColor = new Color32(40, 20, 10, 255);
            popup.gameObject.SetActive(false);   // template: copies are made for each popup

            // Enemy intent: the next move floats above the enemy's head
            var intentBg = Panel("EnemyIntent", characters, new Color(0.08f, 0.05f, 0.04f, 0.88f), roundedSprite);
            intentBg.raycastTarget = false;
            Anchor(intentBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(560, 300), new Vector2(300, 48));
            AddOutline(intentBg.gameObject, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 1);
            var intentLabel = Text("Label", intentBg.transform, "", 24, Cream, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var intentLayout = intentBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            intentLayout.padding = new RectOffset(8, 14, 4, 4);
            intentLayout.spacing = 9;
            intentLayout.childAlignment = TextAnchor.MiddleCenter;
            intentLayout.childControlWidth = intentLayout.childControlHeight = true;
            intentLayout.childForceExpandWidth = intentLayout.childForceExpandHeight = false;
            var intentFit = intentBg.gameObject.AddComponent<ContentSizeFitter>();
            intentFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            intentFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            intentBg.gameObject.AddComponent<CanvasGroup>();
            var intentUi = intentBg.gameObject.AddComponent<EnemyIntentUI>();
            var intentSo = new SerializedObject(intentUi);
            intentSo.FindProperty("target").objectReferenceValue = enemyAnim.transform;
            intentSo.FindProperty("background").objectReferenceValue = intentBg;
            intentSo.FindProperty("label").objectReferenceValue = intentLabel;
            intentSo.ApplyModifiedPropertiesWithoutUndo();

            // Speech bubble (enemy dialogue)
            var speechRoot = Node("SpeechBubble", stage);
            Anchor(speechRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 120));
            speechRoot.gameObject.SetActive(false);
            var speechBg = Panel("Background", speechRoot, new Color(1f, 1f, 0.95f, 0.95f), roundedSprite);
            Stretch(speechBg.rectTransform);
            AddOutline(speechBg.gameObject, new Color(0.1f, 0.1f, 0.1f), 3);
            var speechPad = Node("Padding", speechRoot);
            Anchor(speechPad, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            speechPad.offsetMin = new Vector2(16, 12);
            speechPad.offsetMax = new Vector2(-16, -12);
            var speechLabel = Text("Text", speechPad, "", 28, new Color(0.1f, 0.08f, 0.05f), TextAlignmentOptions.Center);
            Stretch(speechLabel.rectTransform);
            speechLabel.enableWordWrapping = true;
            var speechUi = speechRoot.gameObject.AddComponent<SpeechBubble>();
            var speechSo = new SerializedObject(speechUi);
            speechSo.FindProperty("root").objectReferenceValue = speechRoot;
            speechSo.FindProperty("background").objectReferenceValue = speechBg;
            speechSo.FindProperty("label").objectReferenceValue = speechLabel;
            speechSo.ApplyModifiedPropertiesWithoutUndo();

            // Turn banner (bottom centre of the stage)
            var turnBg = Panel("TurnBanner", stage, new Color(0.20f, 0.46f, 0.22f, 0.92f), roundedSprite);
            turnBg.raycastTarget = false;
            Anchor(turnBg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 46));
            AddOutline(turnBg.gameObject, new Color(0.10f, 0.06f, 0.03f, 0.9f), 2);
            var turnLabel = Text("Label", turnBg.transform, "YOUR TURN", 26, Cream, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(turnLabel.rectTransform);
            turnLabel.characterSpacing = 6;
            turnBg.gameObject.AddComponent<CanvasGroup>();
            var turnUi = turnBg.gameObject.AddComponent<TurnIndicator>();
            var turnSo = new SerializedObject(turnUi);
            turnSo.FindProperty("background").objectReferenceValue = turnBg;
            turnSo.FindProperty("label").objectReferenceValue = turnLabel;
            turnSo.ApplyModifiedPropertiesWithoutUndo();

            // Word preview (current word as tiles), hint, feedback
            var previewRow = Node("WordPreview", stage);
            Anchor(previewRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1000, 80));
            var hlg = previewRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6; hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = hlg.childControlHeight = false;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
            var letterTemplate = Panel("LetterTemplate", previewRow, Parchment, roundedSprite);
            letterTemplate.rectTransform.sizeDelta = new Vector2(72, 72);
            AddShadow(letterTemplate.gameObject);
            var templateLetter = Text("Letter", letterTemplate.transform, "A", 44, Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(templateLetter.rectTransform);
            letterTemplate.gameObject.SetActive(false);   // template for the word preview tiles

            var hint = Text("WordHint", stage, "", 22, Cream, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
            Anchor(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -184), new Vector2(700, 32));
            hint.outlineWidth = 0.25f;
            hint.outlineColor = new Color32(20, 10, 5, 255);
            var feedback = Text("Feedback", stage, "", 28, Cream, TextAlignmentOptions.Top, FontStyles.Bold);
            Anchor(feedback.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -218), new Vector2(900, 96));
            feedback.outlineWidth = 0.2f;
            feedback.outlineColor = new Color32(20, 10, 5, 255);

            var status = Text("PlayerStatus", stage, "", 20, Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            Anchor(status.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -94), new Vector2(700, 30));
            var enemyStatus = Text("EnemyStatus", stage, "", 20, Cream, TextAlignmentOptions.Right, FontStyles.Bold);
            Anchor(enemyStatus.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 12), new Vector2(820, 30));   // bottom right: clear of the move banner above tall enemies
            enemyStatus.outlineWidth = 0.25f;
            enemyStatus.outlineColor = new Color32(20, 10, 5, 255);
            status.outlineWidth = 0.25f;
            status.outlineColor = new Color32(20, 10, 5, 255);

            // ── Top bar ──────────────────────────────────────────────────────
            var topBar = Panel("TopBar", canvas, new Color(0.06f, 0.04f, 0.03f, 0.80f));
            Anchor(topBar.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 88));

            var playerName = Text("PlayerName", topBar.transform, "Albularyo", 28, new Color(0.60f, 0.93f, 0.62f), TextAlignmentOptions.Left, FontStyles.Bold);
            Anchor(playerName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -6), new Vector2(560, 40));
            var playerHearts = Hearts("PlayerHearts", topBar.transform, mirrored: false);
            Anchor((RectTransform)playerHearts.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -48), new Vector2(440, 32));


            var enemyName = Text("EnemyName", topBar.transform, bat.displayName, 28, Gold, TextAlignmentOptions.Right, FontStyles.Bold);
            Anchor(enemyName.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -6), new Vector2(560, 40));
            var enemyHearts = Hearts("EnemyHearts", topBar.transform, mirrored: true);
            Anchor((RectTransform)enemyHearts.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -48), new Vector2(440, 32));

            var plaque = Panel("ChapterPlaque", topBar.transform, Wood, panelSprite);
            Anchor(plaque.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(640, 76));
            AddOutline(plaque.gameObject, Gold, 2);
            var chapter = Text("ChapterTitle", plaque.transform, spec.chapterTitle, 28, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(chapter.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(620, 38));
            var encounter = Text("Encounter", plaque.transform, $"Encounter 1 of {foes.Length}", 18, Cream, TextAlignmentOptions.Center);
            Anchor(encounter.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(620, 26));

            // ── Bottom (520px) ───────────────────────────────────────────────
            var bottom = Panel("Bottom", canvas, Wood);
            Anchor(bottom.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 520));
            var bottomGroup = bottom.gameObject.AddComponent<CanvasGroup>();
            
            // Add themed background texture
            AddThemedBackground(bottom.transform, spec);
            
            var trim = Panel("TopTrim", bottom.transform, Gold);
            Anchor(trim.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 6));

            // Left: potion shelf (top) + item slots reserved for boss drops (bottom, empty for now)
            var left = Panel("InventoryPanel", bottom.transform, WoodLight, panelSprite);
            Anchor(left.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(16, 100), new Vector2(580, 404));
            AddOutline(left.gameObject, Gold, 2);
            var buffInventory = left.gameObject.AddComponent<BuffInventory>();
            var cards = new[]
            {
                PotionSlot(left.transform, 0, "Healing", "+1 heart",          "5-letter word", PotionSprite("potion_red")),
                PotionSlot(left.transform, 1, "Warding", "Cures + blocks a hit", "6-letter word", PotionSprite("potion_green")),
                PotionSlot(left.transform, 2, "Power",   "Next word x2",       "7+ letters",    PotionSprite("potion_blue")),
            };
            var shelf = Panel("Shelf", left.transform, new Color(0.36f, 0.22f, 0.12f, 1f));
            Anchor(shelf.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(-24, 12));
            AddOutline(shelf.gameObject, new Color(0.10f, 0.06f, 0.03f, 1f), 2);
            // Treasure shelf: 5 slots, one per final boss. Empty until a boss drops its treasure.
            var itemArea = Node("TreasureSlots", left.transform);
            Anchor(itemArea, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-24, 180));
            var treasureShelf = itemArea.gameObject.AddComponent<TreasureShelf>();
            var tso = new SerializedObject(treasureShelf);
            var tslots = tso.FindProperty("slots");
            tslots.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                var slotBg = Panel("Slot_" + (i + 1), itemArea, new Color(0.10f, 0.06f, 0.04f, 0.85f), panelSprite);
                Anchor(slotBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4 + i * 111, 0), new Vector2(104, 170));
                AddOutline(slotBg.gameObject, new Color(Gold.r, Gold.g, Gold.b, 0.35f), 1);
                var slotBtn = slotBg.gameObject.AddComponent<Button>();
                slotBtn.targetGraphic = slotBg;
                var slotColors = slotBtn.colors;
                slotColors.disabledColor = Color.white;   // empty slots keep their look
                slotBtn.colors = slotColors;
                var slotIcon = Panel("Icon", slotBg.transform, Color.white);
                slotIcon.type = Image.Type.Simple; slotIcon.preserveAspect = true; slotIcon.raycastTarget = false;
                slotIcon.enabled = false;   // shown once a treasure is owned
                Anchor(slotIcon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(84, 84));
                var slotLabel = Text("Name", slotBg.transform, "", 15, Gold, TextAlignmentOptions.Top, FontStyles.Bold);
                Anchor(slotLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(98, 62));
                var e = tslots.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("icon").objectReferenceValue = slotIcon;
                e.FindPropertyRelative("label").objectReferenceValue = slotLabel;
                e.FindPropertyRelative("button").objectReferenceValue = slotBtn;
            }
            tso.ApplyModifiedPropertiesWithoutUndo();
            var scramble = MakeButton("ScrambleButton", bottom.transform, "SCRAMBLE", new Color(0.66f, 0.32f, 0.12f), Cream, 28);
            Anchor((RectTransform)scramble.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(16, 20), new Vector2(580, 64));

            // Center: grid + attack/clear
            var gridFrame = Panel("GridFrame", bottom.transform, WoodDark, panelSprite);
            Anchor(gridFrame.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(440, 404));
            AddOutline(gridFrame.gameObject, Gold, 2);
            var gridRt = Node("LetterGrid", gridFrame.transform);
            Anchor(gridRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 400));
            gridRt.gameObject.AddComponent<RectMask2D>();
            var gridGroup = gridRt.gameObject.AddComponent<CanvasGroup>();
            var grid = gridRt.gameObject.AddComponent<LetterGrid>();
            var gso = new SerializedObject(grid);
            gso.FindProperty("tilePrefab").objectReferenceValue = tilePrefab;
            gso.FindProperty("cellSize").floatValue = 92f;
            gso.FindProperty("spacing").floatValue = 8f;
            gso.ApplyModifiedPropertiesWithoutUndo();

            var attack = MakeButton("AttackButton", bottom.transform, "ATTACK", new Color(0.32f, 0.62f, 0.28f), Cream, 34);
            Anchor((RectTransform)attack.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-5, 20), new Vector2(290, 64));
            var clear = MakeButton("ClearButton", bottom.transform, "CLEAR", new Color(0.40f, 0.24f, 0.32f), Cream, 22);
            Anchor((RectTransform)clear.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(222, 20), new Vector2(130, 64));
            var hintBtn = MakeButton("HintButton", bottom.transform, "HINT (2)", new Color(0.20f, 0.42f, 0.55f), Cream, 22);
            Anchor((RectTransform)hintBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-232, 20), new Vector2(150, 64));

            // Between the grid and the enemy panel: the Orasyon meter (the book's prayer)
            var oraPanel = Panel("OrasyonPanel", bottom.transform, WoodDark, panelSprite);
            Anchor(oraPanel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(292, 100), new Vector2(124, 404));
            AddOutline(oraPanel.gameObject, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 2);
            var oraButton = MakeButton("OrasyonButton", oraPanel.transform, "ORASYON", new Color(0.30f, 0.24f, 0.18f), Ink, 17);
            Anchor((RectTransform)oraButton.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(108, 64));
            var oraCount = Text("Count", oraPanel.transform, "0/30", 22, Cream, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(oraCount.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(110, 30));
            var oraBar = Panel("Bar", oraPanel.transform, new Color(0.04f, 0.03f, 0.02f, 1f), roundedSprite);
            Anchor(oraBar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(48, 232));
            AddOutline(oraBar.gameObject, new Color(Gold.r, Gold.g, Gold.b, 0.5f), 1);
            var oraFill = Panel("Fill", oraBar.transform, new Color(0.98f, 0.78f, 0.30f, 1f), roundedSprite);
            oraFill.raycastTarget = false;
            Stretch(oraFill.rectTransform);
            var oraCaption = Text("Caption", oraPanel.transform, "THE BOOK", 15, new Color(Cream.r, Cream.g, Cream.b, 0.8f), TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(oraCaption.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(110, 24));
            var oraMeter = oraPanel.gameObject.AddComponent<OrasyonMeter>();
            var oraSo = new SerializedObject(oraMeter);
            oraSo.FindProperty("button").objectReferenceValue = oraButton;
            oraSo.FindProperty("fill").objectReferenceValue = oraFill.rectTransform;
            oraSo.FindProperty("countLabel").objectReferenceValue = oraCount;
            oraSo.FindProperty("buttonFace").objectReferenceValue = oraButton.targetGraphic;
            oraSo.FindProperty("buttonLabel").objectReferenceValue = oraButton.GetComponentInChildren<TextMeshProUGUI>();
            oraSo.ApplyModifiedPropertiesWithoutUndo();

            // Right: enemy info
            var right = Panel("EnemyInfoPanel", bottom.transform, WoodLight, panelSprite);
            Anchor(right.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 100), new Vector2(580, 404));
            AddOutline(right.gameObject, Gold, 2);
            var portraitBg = Panel("PortraitFrame", right.transform, WoodDark, panelSprite);
            Anchor(portraitBg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(100, 100));
            var portraitGo = Node("Portrait", portraitBg.transform);
            Stretch(portraitGo, 4);
            var portrait = portraitGo.gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;
            var infoName = Text("Name", right.transform, bat.displayName, 28, Gold, TextAlignmentOptions.Left, FontStyles.Bold);
            Anchor(infoName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(126, -14), new Vector2(438, 38));
            var infoWeak = Text("Weakness", right.transform, "", 18, new Color(0.62f, 0.95f, 0.58f), TextAlignmentOptions.TopLeft);
            Anchor(infoWeak.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(126, -52), new Vector2(438, 64));
            var attacksBox = Panel("AttacksBox", right.transform, WoodDark, panelSprite);
            Anchor(attacksBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -122), new Vector2(552, 172));
            // One icon row per move; EnemyInfoPanel fills this at runtime
            var attackList = Node("AttackList", attacksBox.transform);
            Stretch(attackList, 6);
            var attackLayout = attackList.gameObject.AddComponent<VerticalLayoutGroup>();
            attackLayout.spacing = 3;
            attackLayout.childAlignment = TextAnchor.UpperLeft;
            attackLayout.childControlWidth = attackLayout.childControlHeight = true;
            attackLayout.childForceExpandWidth = true;
            attackLayout.childForceExpandHeight = false;
            var descBox = Panel("DescriptionBox", right.transform, WoodDark, panelSprite);
            Anchor(descBox.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -300), new Vector2(552, 96));
            var infoDesc = Text("Description", descBox.transform, "", 19, new Color(1f, 0.97f, 0.88f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            Stretch(infoDesc.rectTransform, 10);
            infoDesc.enableAutoSizing = true;      // long lore shrinks a little instead of overflowing
            infoDesc.fontSizeMin = 14f;
            infoDesc.fontSizeMax = 19f;
            var info = right.gameObject.AddComponent<EnemyInfoPanel>();
            var iso = new SerializedObject(info);
            iso.FindProperty("portrait").objectReferenceValue = portrait;
            iso.FindProperty("nameLabel").objectReferenceValue = infoName;
            iso.FindProperty("attackList").objectReferenceValue = attackList;
            iso.FindProperty("weaknessLabel").objectReferenceValue = infoWeak;
            iso.FindProperty("descriptionLabel").objectReferenceValue = infoDesc;
            iso.ApplyModifiedPropertiesWithoutUndo();
            info.Show(bat);

            var menu = MakeButton("MenuButton", bottom.transform, "MENU", new Color(0.62f, 0.46f, 0.12f), Cream, 28);
            Anchor((RectTransform)menu.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 20), new Vector2(580, 64));

            // ── Tutorial popup ───────────────────────────────────────────────
            var tutPanel = Panel("TutorialPanel", canvas, new Color(0.07f, 0.05f, 0.12f, 0.92f), panelSprite);
            Anchor(tutPanel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(780, 450));
            AddOutline(tutPanel.gameObject, Gold, 2);
            var tutTitle = Text("Title", tutPanel.transform, "Tutorial", 32, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(tutTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(720, 44));
            var tutBody = Text("Body", tutPanel.transform, "", 22, Cream, TextAlignmentOptions.TopLeft);
            Anchor(tutBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(720, 290));
            tutBody.enableAutoSizing = true;       // long steps shrink to fit above the button instead of running under it
            tutBody.fontSizeMin = 15f;
            tutBody.fontSizeMax = 22f;
            var tutNext = MakeButton("NextButton", tutPanel.transform, "Got it!", Gold, Ink, 24);
            Anchor((RectTransform)tutNext.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(220, 54));

            // ── Result popup ─────────────────────────────────────────────────
            var result = Panel("ResultPanel", canvas, new Color(0, 0, 0, 0.75f));
            Stretch(result.rectTransform);
            var resultBox = Panel("Box", result.transform, Wood, panelSprite);
            Anchor(resultBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 610));
            AddOutline(resultBox.gameObject, Gold, 3);
            var resultTitle = Text("Title", resultBox.transform, "Chapter Complete!", 48, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(resultTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(640, 64));
            // Stars (earned on a win)
            var starsRow = Node("Stars", resultBox.transform);
            Anchor(starsRow, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(300, 84));
            var starSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/MoveIcons/star.png").OfType<Sprite>().FirstOrDefault();
            var starImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var star = Panel("Star_" + (i + 1), starsRow, new Color(0.22f, 0.15f, 0.08f), starSprite);
                star.type = Image.Type.Simple; star.preserveAspect = true; star.raycastTarget = false;
                Anchor(star.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 100, 0), new Vector2(84, 84));
                starImages[i] = star;
            }
            var resultBody = Text("Body", resultBox.transform, "", 22, Cream, TextAlignmentOptions.Center);
            Anchor(resultBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -186), new Vector2(640, 90));
            var resultStats = Text("Stats", resultBox.transform, "", 19, new Color(0.62f, 0.95f, 0.58f), TextAlignmentOptions.Center, FontStyles.Normal);
            Anchor(resultStats.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -282), new Vector2(660, 56));
            // Reward row: the boss's treasure (hidden on defeat)
            var rewardRow = Panel("Reward", resultBox.transform, WoodDark, panelSprite);
            Anchor(rewardRow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -352), new Vector2(620, 112));
            AddOutline(rewardRow.gameObject, new Color(Gold.r, Gold.g, Gold.b, 0.6f), 1);
            var rewardIcon = Panel("Icon", rewardRow.transform, Color.white);
            rewardIcon.type = Image.Type.Simple; rewardIcon.preserveAspect = true;
            Anchor(rewardIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(96, 96));
            var rewardName = Text("Name", rewardRow.transform, "", 26, Gold, TextAlignmentOptions.Left);
            Anchor(rewardName.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(132, 18), new Vector2(450, 40));
            var rewardEffect = Text("Effect", rewardRow.transform, "", 22, new Color(0.62f, 0.95f, 0.58f), TextAlignmentOptions.Left, FontStyles.Bold);
            Anchor(rewardEffect.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(132, -22), new Vector2(450, 34));

            var retry = MakeButton("RetryButton", resultBox.transform, "PLAY AGAIN", new Color(0.32f, 0.62f, 0.28f), Cream, 24);
            Anchor((RectTransform)retry.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 28), new Vector2(260, 60));
            var resultMenu = MakeButton("MainMenuButton", resultBox.transform, "MAIN MENU", new Color(0.62f, 0.46f, 0.12f), Cream, 24);
            Anchor((RectTransform)resultMenu.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 28), new Vector2(260, 60));

            // ── Word preview component ───────────────────────────────────────
            var preview = previewRow.gameObject.AddComponent<WordPreview>();
            var pso = new SerializedObject(preview);
            pso.FindProperty("grid").objectReferenceValue = grid;
            pso.FindProperty("row").objectReferenceValue = previewRow;
            pso.FindProperty("letterTemplate").objectReferenceValue = letterTemplate.gameObject;
            pso.FindProperty("hintLabel").objectReferenceValue = hint;
            pso.ApplyModifiedPropertiesWithoutUndo();

            // ── Buff slots ───────────────────────────────────────────────────
            var bso = new SerializedObject(buffInventory);
            var slots = bso.FindProperty("slots");
            slots.arraySize = 3;
            int[] minLengths = { 5, 6, 7 };
            string[] names = { "Healing Potion", "Warding Potion", "Power Potion" };
            for (int i = 0; i < 3; i++)
            {
                var s = slots.GetArrayElementAtIndex(i);
                s.FindPropertyRelative("type").enumValueIndex = i;
                s.FindPropertyRelative("displayName").stringValue = names[i];
                s.FindPropertyRelative("minWordLength").intValue = minLengths[i];
                s.FindPropertyRelative("button").objectReferenceValue = cards[i].button;
                s.FindPropertyRelative("countLabel").objectReferenceValue = cards[i].count;
                s.FindPropertyRelative("group").objectReferenceValue = cards[i].group;
            }
            bso.ApplyModifiedPropertiesWithoutUndo();

            // ── Battle manager ───────────────────────────────────────────────
            var managers = Node("Managers", canvas);
            var battle = managers.gameObject.AddComponent<BattleManager>();
            var m = new SerializedObject(battle);
            Set(m, "chapterLabel", chapter);
            Set(m, "encounterLabel", encounter);
            Set(m, "player", albularyo);
            Set(m, "playerAnimator", playerAnim);
            Set(m, "playerNameLabel", playerName);
            Set(m, "playerHearts", playerHearts);
            Set(m, "playerStatusLabel", status);
            Set(m, "enemyStatusLabel", enemyStatus);
            Set(m, "shakeTarget", stage);

            // Sprite-sheet effects
            var vfxPlayer = managers.gameObject.AddComponent<VfxPlayer>();
            var vso = new SerializedObject(vfxPlayer);
            vso.FindProperty("layer").objectReferenceValue = characters;
            vso.ApplyModifiedPropertiesWithoutUndo();
            Set(m, "vfxPlayer", vfxPlayer);
            Set(m, "heroImpactVfx", VfxAssets.Load("hero_impact"));
            Set(m, "heroBoltVfx",   VfxAssets.Load("hero_bolt"));
            Set(m, "heroKidlatVfx", VfxAssets.Load("hero_kidlat_bolt"));
            Set(m, "healVfx",       VfxAssets.Load("lola_heal"));
            Set(m, "eclipseVeil",   veil);

            Set(m, "orasyonMeter", oraMeter);
            Set(m, "flurryHitVfx", VfxAssets.Load("hero_flurry_hit"));

            // Turn feedback and balance
            Set(m, "turnIndicator", turnUi);
            Set(m, "intentUI", intentUi);
            Set(m, "speechBubble", speechUi);

            m.FindProperty("hintsPerChapter").intValue = 2;
            m.FindProperty("maxHintLength").intValue = 5;          // regular enemies
            m.FindProperty("maxHintLengthBoss").intValue = 0;      // bosses: no limit, long hints
            m.FindProperty("scramblesPerEnemy").intValue = 3;
            m.FindProperty("maxPowerPotionsPerEnemy").intValue = 2;
            Set(m, "fxSprite", AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/UI/soft_glow.png").OfType<Sprite>().FirstOrDefault() ?? circleSprite);
            var enemies = m.FindProperty("enemies");
            enemies.arraySize = foes.Length;
            for (int i = 0; i < foes.Length; i++) enemies.GetArrayElementAtIndex(i).objectReferenceValue = foes[i];
            m.FindProperty("chapterTitle").stringValue = spec.chapterTitle;
            m.FindProperty("chapterNumber").intValue = spec.chapter;
            m.FindProperty("firstBoard").stringValue = spec.firstBoard;
            m.FindProperty("victoryMessage").stringValue = spec.victoryMessage;
            if (!string.IsNullOrEmpty(spec.nextStoryAsset))
                Set(m, "nextStory", Load<Orasyon.Story.StoryScript>(StoryFolder + spec.nextStoryAsset + ".asset"));
            Set(m, "enemyAnimator", enemyAnim);
            Set(m, "enemyNameLabel", enemyName);
            Set(m, "enemyHearts", enemyHearts);
            Set(m, "enemyInfo", info);
            Set(m, "background", parallax);
            Set(m, "letterGrid", grid);
            Set(m, "gridGroup", gridGroup);
            Set(m, "attackButton", attack);
            Set(m, "clearButton", clear);
            Set(m, "hintButton", hintBtn);
            Set(m, "scrambleButton", scramble);
            Set(m, "menuButton", menu);
            Set(m, "buffs", buffInventory);
            Set(m, "feedbackLabel", feedback);
            Set(m, "damagePopupTemplate", popup);
            Set(m, "resultPanel", result.gameObject);
            Set(m, "resultTitle", resultTitle);
            Set(m, "resultBody", resultBody);
            Set(m, "resultStats", resultStats);
            var starProp = m.FindProperty("resultStars");
            starProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starProp.GetArrayElementAtIndex(i).objectReferenceValue = starImages[i];
            Set(m, "retryButton", retry);
            Set(m, "resultMenuButton", resultMenu);
            Set(m, "bossReward", Load<TreasureDefinition>(TreasureFolder + spec.rewardAsset + ".asset"));
            Set(m, "treasureShelf", treasureShelf);
            Set(m, "dropIconTemplate", dropIcon);
            Set(m, "rewardGroup", rewardRow.gameObject);
            Set(m, "rewardIcon", rewardIcon);
            Set(m, "rewardName", rewardName);
            Set(m, "rewardEffect", rewardEffect);
            m.ApplyModifiedPropertiesWithoutUndo();

            // ── Tutorial manager (first chapter only) ────────────────────────
            if (spec.tutorial)
            {
                var tutorial = managers.gameObject.AddComponent<TutorialManager>();
                var t = new SerializedObject(tutorial);
                Set(t, "tutorialPanel", tutPanel.gameObject);
                Set(t, "titleText", tutTitle);
                Set(t, "bodyText", tutBody);
                Set(t, "nextButton", tutNext);
                Set(t, "nextButtonLabel", tutNext.GetComponentInChildren<TextMeshProUGUI>());
                Set(t, "battle", battle);
                Set(t, "letterGrid", grid);
                Set(t, "bottomGroup", bottomGroup);
                t.FindProperty("sampleWord").stringValue = "WORD";
                var positions = t.FindProperty("sampleWordPositions");
                positions.arraySize = 4;
                for (int i = 0; i < 4; i++) positions.GetArrayElementAtIndex(i).vector2IntValue = new Vector2Int(0, i);
                t.ApplyModifiedPropertiesWithoutUndo();
                tutPanel.transform.SetAsLastSibling();
            }
            else
            {
                Object.DestroyImmediate(tutPanel.gameObject);
            }

            result.gameObject.SetActive(false);
            result.transform.SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Orasyon] {spec.chapterTitle} battle UI rebuilt in {spec.scenePath}.");
        }

        // ── Pieces ───────────────────────────────────────────────────────────
        private static GameObject BuildTilePrefab()
        {
            var root = new GameObject("LetterTile", typeof(RectTransform), typeof(Image), typeof(Button));
            ((RectTransform)root.transform).sizeDelta = new Vector2(92, 92);
            var bg = root.GetComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced; bg.color = Parchment;
            AddShadow(root);
            var btn = root.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bg;

            var ring = Panel("HighlightRing", root.transform, new Color(0.4f, 1f, 0.4f, 0.35f), roundedSprite);
            Stretch(ring.rectTransform, -6);
            ring.raycastTarget = false;
            ring.enabled = false;

            var letter = Text("Letter", root.transform, "A", 52, Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(letter.rectTransform);

            // Special / bad tiles: a short word in the corner (colour is never the only cue) and a turn timer
            var badge = Text("Badge", root.transform, "", 15, Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            Anchor(badge.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(80, 20));
            badge.gameObject.SetActive(false);
            var turnsText = Text("Turns", root.transform, "", 20, Ink, TextAlignmentOptions.BottomRight, FontStyles.Bold);
            Anchor(turnsText.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-7, 3), new Vector2(34, 24));
            turnsText.gameObject.SetActive(false);

            var tile = root.AddComponent<LetterTile>();
            var so = new SerializedObject(tile);
            so.FindProperty("background").objectReferenceValue = bg;
            so.FindProperty("highlightRing").objectReferenceValue = ring;
            so.FindProperty("letterLabel").objectReferenceValue = letter;
            so.FindProperty("badgeLabel").objectReferenceValue = badge;
            so.FindProperty("turnsLabel").objectReferenceValue = turnsText;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void SetPointFilter(string folder)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (ti.filterMode == FilterMode.Point) continue;
                ti.filterMode = FilterMode.Point;
                ti.SaveAndReimport();
            }
        }

        private static ParallaxBackground BuildBackground(RectTransform stage, string backgroundPack)
        {
            var bgRoot = Node("Background", stage);
            Anchor(bgRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(1920, 1080));
            var parallax = bgRoot.gameObject.AddComponent<ParallaxBackground>();

            var layerPaths = Directory.GetFiles(backgroundPack, "*.png")
                .Select(p => p.Replace('\\', '/'))
                .Where(p => int.TryParse(Path.GetFileNameWithoutExtension(p), out _))
                .OrderBy(p => int.Parse(Path.GetFileNameWithoutExtension(p)))
                .ToArray();

            var so = new SerializedObject(parallax);
            var layers = so.FindProperty("layers");
            layers.arraySize = layerPaths.Length;
            for (int i = 0; i < layerPaths.Length; i++)
            {
                var tex = Load<Texture2D>(layerPaths[i]);
                var layer = Node("Layer_" + (i + 1), bgRoot);
                Stretch(layer);
                RectTransform Copy(string n, float x)
                {
                    var rt = Node(n, layer);
                    Anchor(rt, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(x, 0), new Vector2(1920, 1080));
                    var raw = rt.gameObject.AddComponent<RawImage>();
                    raw.texture = tex;
                    raw.raycastTarget = false;
                    return rt;
                }
                var e = layers.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("first").objectReferenceValue = Copy("A", 0);
                e.FindPropertyRelative("second").objectReferenceValue = Copy("B", 1920);
                e.FindPropertyRelative("speed").floatValue = layerPaths.Length == 1 ? 1f : Mathf.Lerp(0.1f, 1f, i / (float)(layerPaths.Length - 1));
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return parallax;
        }

        private static UIFrameAnimator Character(string name, RectTransform parent, CharacterDefinition def, float x)
        {
            var rt = Node(name, parent);
            Anchor(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 30f + def.hoverHeight), Vector2.one * def.spriteSize);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            def.idle.Apply(raw, 0);
            return rt.gameObject.AddComponent<UIFrameAnimator>();
        }

        private static HeartBar Hearts(string name, Transform parent, bool mirrored)
        {
            var rt = Node(name, parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 3;
            layout.childAlignment = mirrored ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            layout.reverseArrangement = mirrored;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var bar = rt.gameObject.AddComponent<HeartBar>();
            var so = new SerializedObject(bar);
            so.FindProperty("heartSprite").objectReferenceValue = AssetDatabase.LoadAllAssetsAtPath(HeartSprite).OfType<Sprite>().FirstOrDefault();
            so.FindProperty("mirrored").boolValue = mirrored;
            so.FindProperty("maxHeartsShown").intValue = mirrored ? 12 : 0;   // bosses have big HP pools: fewer, bigger hearts
            so.ApplyModifiedPropertiesWithoutUndo();
            return bar;
        }

        private struct Card { public Button button; public TextMeshProUGUI count; public CanvasGroup group; }

        /// <summary>One potion on the shelf: flask icon with a count badge, name, effect and how to earn it.</summary>
        private static Card PotionSlot(Transform parent, int index, string title, string effect, string requirement, Sprite potion)
        {
            var slot = Panel("Potion_" + title, parent, new Color(0, 0, 0, 0));   // invisible hit area
            Anchor(slot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14 + index * 188, -10), new Vector2(176, 180));
            var group = slot.gameObject.AddComponent<CanvasGroup>();

            var icon = Panel("Icon", slot.transform, Color.white);
            icon.sprite = potion;
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            Anchor(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(104, 104));

            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            var colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            button.colors = colors;

            var count = Text("Count", slot.transform, "x0", 24, Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            Anchor(count.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(38, -72), new Vector2(60, 32));
            count.outlineWidth = 0.25f;
            count.outlineColor = new Color32(20, 10, 5, 255);

            var n = Text("Name", slot.transform, title, 20, Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            Anchor(n.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(172, 26));
            var eff = Text("Effect", slot.transform, effect, 15, Cream, TextAlignmentOptions.Center);
            Anchor(eff.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -134), new Vector2(172, 22));
            var req = Text("Requirement", slot.transform, requirement, 13, new Color(0.80f, 0.74f, 0.62f), TextAlignmentOptions.Center, FontStyles.Italic);
            Anchor(req.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -156), new Vector2(172, 20));

            return new Card { button = button, count = count, group = group };
        }

        private static Sprite PotionSprite(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath($"Assets/Sprites/Icons/Potions/{name}.png").OfType<Sprite>().FirstOrDefault();
        }

        // ── Generic helpers ──────────────────────────────────────────────────
        private static void EnsureEventSystem(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<EventSystem>(true) != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static void Set(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"[Orasyon] Missing property '{prop}' on {so.targetObject.GetType().Name}"); return; }
            p.objectReferenceValue = value;
        }

        private static string Glyph(string preferred, string fallback)
        {
            var font = TMP_Settings.defaultFontAsset;
            return font != null && font.HasCharacters(preferred) ? preferred : fallback;
        }

        private static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Image Panel(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            return img;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
                                            TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, string label, Color color, Color labelColor, float fontSize)
        {
            var img = Panel(name, parent, color, roundedSprite);
            AddOutline(img.gameObject, new Color(0.10f, 0.06f, 0.03f, 0.9f), 2);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor      = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor     = new Color(0.70f, 0.70f, 0.70f, 1f);
            colors.selectedColor    = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.disabledColor    = new Color(0.40f, 0.40f, 0.40f, 0.75f);
            colors.fadeDuration     = 0.08f;
            btn.colors = colors;
            var t = Text("Label", img.transform, label, fontSize, labelColor, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(t.rectTransform);
            return btn;
        }

        private static void AddOutline(GameObject go, Color color, float width)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(width, -width);
        }

        private static void AddShadow(GameObject go)
        {
            var s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.45f);
            s.effectDistance = new Vector2(0f, -4f);
        }

        /// <summary>Adds a themed background texture to the bottom panel based on the chapter theme.</summary>
        private static void AddThemedBackground(Transform parent, ChapterSpec spec)
        {
            // Load the themed texture
            string textureName = spec.chapter switch
            {
                1 => "Ground",
                2 => "Bark",
                3 => "Stone",
                4 => "Tiles",
                5 => "Water",
                _ => "Ground"
            };
            
            string texturePath = $"Assets/Sprites/UIBackgrounds/Chapter{spec.chapter}_{textureName}.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            
            if (texture == null)
            {
                Debug.LogWarning($"[Level1BattleBuilder] Could not load themed texture: {texturePath}");
                return;
            }
            
            // Create background node - this goes FIRST so it renders behind everything
            var bgNode = new GameObject("ThemedBackground", typeof(RectTransform));
            bgNode.transform.SetParent(parent, false);
            bgNode.transform.SetAsFirstSibling(); // Render behind everything
            
            var bgRect = bgNode.GetComponent<RectTransform>();
            Stretch(bgRect);
            
            // Add RawImage with the texture
            var rawImage = bgNode.AddComponent<RawImage>();
            rawImage.texture = texture;
            rawImage.color = new Color(1f, 1f, 1f, 0.35f); // 35% opacity for visible but subtle effect
            rawImage.raycastTarget = false;
            
            // Tile the texture using UV coordinates
            rawImage.uvRect = new Rect(0, 0, 3, 1.5f); // Tile 3x horizontally, 1.5x vertically
        }
    }
}
