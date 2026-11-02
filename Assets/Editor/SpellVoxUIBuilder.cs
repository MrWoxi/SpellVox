using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class SpellVoxUIBuilder
{
    private const string MenuPath = "Assets/Scenes/Menu.unity";
    private const string LoadingPath = "Assets/Scenes/Loading.unity";
    private const string GamePath = "Assets/Scenes/SampleScene.unity";
    private const string FontPath = "Assets/UI/Fonts/SpellVoxDynamic.asset";
    private const string MenuBackgroundPath = "Assets/UI/Art/SpellVox_Menu_Background.png";

    private static readonly Color Ink = Hex("0B0909");
    private static readonly Color DeepInk = Hex("090607");
    private static readonly Color Panel = Hex("151214", 0.97f);
    private static readonly Color Gold = Hex("D7B56D");
    private static readonly Color GoldMuted = Hex("9A7847");
    private static readonly Color Paper = Hex("F1E7D2");
    private static readonly Color Muted = Hex("A79B8D");
    private static readonly Color Danger = Hex("C87867");

    private static TMP_FontAsset font;
    private static Sprite uiSprite;
    private static Sprite knobSprite;
    private static Sprite menuBackground;

    [MenuItem("Tools/SpellVox/Build Sprint UI")]
    public static void BuildAll()
    {
        PrepareAssets();
        BuildMenuScene();
        BuildLoadingScene();
        BuildPauseMenu();
        ConfigureBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SpellVox UI build complete: Menu, Loading and Pause UI are ready.");
    }

    public static void CapturePreviews()
    {
        PrepareAssets();
        CaptureScene(MenuPath, "/tmp/SpellVox_Menu.png", null);
        CaptureScene(MenuPath, "/tmp/SpellVox_Settings.png", "Settings Panel");
        CaptureScene(LoadingPath, "/tmp/SpellVox_Loading.png", null);
        CaptureScene(GamePath, "/tmp/SpellVox_Pause.png", "Pause Panel");
        Debug.Log("SpellVox previews captured to /tmp.");
    }

    public static void BuildMacPreview()
    {
        const string outputDirectory = "/tmp/SpellVoxPreview";
        const string outputPath = outputDirectory + "/SpellVox.app";
        Directory.CreateDirectory(outputDirectory);

        var enabledScenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                enabledScenes.Add(scene.path);
        }

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = enabledScenes.ToArray(),
            locationPathName = outputPath,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.Development
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"SpellVox preview build failed: {report.summary.result}");

        Debug.Log($"SpellVox macOS preview built: {outputPath}");
    }

    private static void CaptureScene(string scenePath, string outputPath, string panelToActivate)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (!string.IsNullOrEmpty(panelToActivate))
        {
            if (panelToActivate.Contains("Settings"))
            {
                GameObject mainActions = FindSceneObject("Main Actions");
                GameObject pausePanel = FindSceneObject("Pause Panel");
                if (mainActions != null)
                    mainActions.SetActive(false);
                if (pausePanel != null)
                    pausePanel.SetActive(false);
            }

            GameObject panel = FindSceneObject(panelToActivate);
            if (panel != null)
                panel.SetActive(true);
        }

        Camera camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
        bool temporaryCamera = camera == null;
        if (temporaryCamera)
        {
            GameObject cameraObject = new("Preview Camera", typeof(Camera));
            camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DeepInk;
        }

        const int width = 1440;
        const int height = 810;
        RenderTexture target = new(width, height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;

        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        var originalModes = new List<(Canvas canvas, RenderMode mode, Camera worldCamera)>();
        foreach (Canvas canvas in canvases)
        {
            originalModes.Add((canvas, canvas.renderMode, canvas.worldCamera));
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
        }

        Canvas.ForceUpdateCanvases();
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D image = new(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        File.WriteAllBytes(outputPath, image.EncodeToPNG());
        RenderTexture.active = previous;

        foreach (var state in originalModes)
        {
            state.canvas.renderMode = state.mode;
            state.canvas.worldCamera = state.worldCamera;
        }

        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(target);
        if (temporaryCamera)
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
    }

    private static void PrepareAssets()
    {
        EnsureFolder("Assets/UI");
        EnsureFolder("Assets/UI/Fonts");
        EnsureFolder("Assets/UI/Art");
        EnsureFolder("Assets/Editor");

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            font.name = "SpellVox Dynamic";
            AssetDatabase.CreateAsset(font, FontPath);

            if (font.material != null)
            {
                font.material.name = "SpellVox Dynamic Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }

            foreach (Texture2D atlas in font.atlasTextures)
            {
                if (atlas == null || AssetDatabase.Contains(atlas))
                    continue;
                atlas.name = "SpellVox Dynamic Atlas";
                AssetDatabase.AddObjectToAsset(atlas, font);
            }

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
        }

        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        AssetDatabase.ImportAsset(MenuBackgroundPath, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(MenuBackgroundPath) is TextureImporter backgroundImporter)
        {
            bool needsImport = backgroundImporter.textureType != TextureImporterType.Sprite ||
                               backgroundImporter.spriteImportMode != SpriteImportMode.Single ||
                               backgroundImporter.mipmapEnabled;
            if (needsImport)
            {
                backgroundImporter.textureType = TextureImporterType.Sprite;
                backgroundImporter.spriteImportMode = SpriteImportMode.Single;
                backgroundImporter.mipmapEnabled = false;
                backgroundImporter.textureCompression = TextureImporterCompression.CompressedHQ;
                backgroundImporter.SaveAndReimport();
            }
        }
        menuBackground = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBackgroundPath);
    }

    private static void BuildMenuScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        DeleteNamed("SpellVox UI");
        DeleteNamed("EventSystem");

        Camera camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DeepInk;
        }

        GameObject canvasObject = CreateCanvas("SpellVox UI", 0);
        RectTransform canvas = canvasObject.GetComponent<RectTransform>();
        CreateBackdrop(canvas);
        CreateEventSystem();

        GameObject controllerObject = new("Main Menu Controller");
        controllerObject.transform.SetParent(canvas, false);
        MainMenuController controller = controllerObject.AddComponent<MainMenuController>();

        GameObject brand = CreateUIObject("Brand", canvas);
        SetRect(brand.GetComponent<RectTransform>(), new Vector2(0.055f, 0.56f), new Vector2(0.46f, 0.89f), Vector2.zero, Vector2.zero);
        CreateText("Eyebrow", brand.transform, "МАГИЯ ИЗ ОСКОЛКОВ", 16, FontStyles.Bold, Gold, TextAlignmentOptions.Left,
            new Vector2(0f, 0.84f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero).characterSpacing = 5f;
        TMP_Text title = CreateText("Title", brand.transform, "SPELLVOX", 92, FontStyles.Bold, Paper, TextAlignmentOptions.Left,
            new Vector2(0f, 0.34f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);
        title.characterSpacing = 1.5f;
        CreateImage("Title Rule", brand.transform, GoldMuted, new Vector2(0f, 0.32f), new Vector2(0.72f, 0.327f)).raycastTarget = false;
        CreateText("Subtitle", brand.transform, "ARCANE  /  VOXEL  /  ROGUELIKE", 14, FontStyles.Bold, Muted, TextAlignmentOptions.TopLeft,
            new Vector2(0f, 0.12f), new Vector2(0.78f, 0.27f), Vector2.zero, Vector2.zero).characterSpacing = 3f;

        GameObject mainPanel = CreateUIObject("Main Actions", canvas);
        SetRect(mainPanel.GetComponent<RectTransform>(), new Vector2(0.055f, 0.20f), new Vector2(0.39f, 0.55f), Vector2.zero, Vector2.zero);
        mainPanel.AddComponent<CanvasGroup>();
        mainPanel.AddComponent<UIFadeIn>();

        VerticalLayoutGroup layout = mainPanel.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.padding = new RectOffset(0, 0, 8, 0);

        CreateText("Section", mainPanel.transform, "ГЛАВНОЕ МЕНЮ", 13, FontStyles.Bold, Muted, TextAlignmentOptions.Left,
            Vector2.zero, Vector2.one, new Vector2(22, 0), new Vector2(0, 30)).gameObject.AddComponent<LayoutElement>().preferredHeight = 30;

        Button start = CreateMenuButton("Start", mainPanel.transform, "НАЧАТЬ ИГРУ", true);
        Button settings = CreateMenuButton("Settings", mainPanel.transform, "НАСТРОЙКИ", false);
        Button quit = CreateMenuButton("Quit", mainPanel.transform, "ВЫХОД", false, true);
        UnityEventTools.AddPersistentListener(start.onClick, controller.StartGame);
        UnityEventTools.AddPersistentListener(settings.onClick, controller.OpenSettings);
        UnityEventTools.AddPersistentListener(quit.onClick, controller.QuitGame);

        SettingsUI settingsUI = CreateSettingsPanel(canvas, "Settings Panel");
        UnityEventTools.AddPersistentListener(settingsUI.Back.onClick, settingsUI.Controller.Discard);
        UnityEventTools.AddPersistentListener(settingsUI.Back.onClick, controller.CloseSettings);
        settingsUI.Root.SetActive(false);

        SetObjectReference(controller, "mainPanel", mainPanel);
        SetObjectReference(controller, "settingsPanel", settingsUI.Root);

        CreateText("Version", canvas, "PRE-ALPHA  /  SPRINT 01", 12, FontStyles.Normal, Hex("817365"), TextAlignmentOptions.BottomLeft,
            new Vector2(0.055f, 0.035f), new Vector2(0.45f, 0.09f), Vector2.zero, Vector2.zero).characterSpacing = 2f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildLoadingScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject canvasObject = CreateCanvas("Loading UI", 0);
        RectTransform canvas = canvasObject.GetComponent<RectTransform>();
        CreateBackdrop(canvas, false);

        GameObject controllerObject = new("Loading Controller");
        controllerObject.transform.SetParent(canvas, false);
        LoadingSceneController controller = controllerObject.AddComponent<LoadingSceneController>();

        TMP_Text logo = CreateText("Logo", canvas, "SPELLVOX", 54, FontStyles.Bold, Paper, TextAlignmentOptions.Center,
            new Vector2(0.25f, 0.58f), new Vector2(0.75f, 0.73f), Vector2.zero, Vector2.zero);
        logo.characterSpacing = 7f;
        TMP_Text destination = CreateText("Destination", canvas, "СОЗДАЁМ МИР", 17, FontStyles.Bold, Gold, TextAlignmentOptions.Center,
            new Vector2(0.3f, 0.49f), new Vector2(0.7f, 0.57f), Vector2.zero, Vector2.zero);

        Slider progress = CreateProgressSlider(canvas, new Vector2(0.31f, 0.43f), new Vector2(0.69f, 0.445f));
        TMP_Text percent = CreateText("Progress", canvas, "00%", 15, FontStyles.Bold, Muted, TextAlignmentOptions.Center,
            new Vector2(0.45f, 0.36f), new Vector2(0.55f, 0.42f), Vector2.zero, Vector2.zero);
        CreateText("Hint", canvas, "Мир собирается блок за блоком", 13, FontStyles.Normal, Hex("647181"), TextAlignmentOptions.Bottom,
            new Vector2(0.25f, 0.05f), new Vector2(0.75f, 0.12f), Vector2.zero, Vector2.zero);

        SetObjectReference(controller, "progressBar", progress);
        SetObjectReference(controller, "progressText", percent);
        SetObjectReference(controller, "destinationText", destination);

        EditorSceneManager.SaveScene(scene, LoadingPath);
    }

    private static void BuildPauseMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        DeleteNamed("SpellVox Pause UI");

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            CreateEventSystem();

        GameObject canvasObject = CreateCanvas("SpellVox Pause UI", 500);
        RectTransform canvas = canvasObject.GetComponent<RectTransform>();
        PauseMenuController controller = canvasObject.AddComponent<PauseMenuController>();

        GameObject pausePanel = CreatePanelOverlay("Pause Panel", canvas);
        GameObject pauseContent = CreateUIObject("Pause Content", pausePanel.transform);
        SetRect(pauseContent.GetComponent<RectTransform>(), new Vector2(0.08f, 0.18f), new Vector2(0.39f, 0.82f), Vector2.zero, Vector2.zero);
        pauseContent.AddComponent<CanvasGroup>();
        pauseContent.AddComponent<UIFadeIn>();
        CreateText("Eyebrow", pauseContent.transform, "ИГРА ПРИОСТАНОВЛЕНА", 16, FontStyles.Bold, Gold, TextAlignmentOptions.Left,
            new Vector2(0f, 0.84f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        CreateText("Title", pauseContent.transform, "ПАУЗА", 72, FontStyles.Bold, Paper, TextAlignmentOptions.Left,
            new Vector2(0f, 0.63f), new Vector2(1f, 0.86f), Vector2.zero, Vector2.zero);

        GameObject actions = CreateUIObject("Actions", pauseContent.transform);
        SetRect(actions.GetComponent<RectTransform>(), new Vector2(0f, 0.03f), new Vector2(1f, 0.58f), Vector2.zero, Vector2.zero);
        VerticalLayoutGroup layout = actions.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;

        Button resume = CreateMenuButton("Resume", actions.transform, "ПРОДОЛЖИТЬ", true);
        Button settings = CreateMenuButton("Settings", actions.transform, "НАСТРОЙКИ", false);
        Button menu = CreateMenuButton("Main Menu", actions.transform, "В ГЛАВНОЕ МЕНЮ", false, true);
        UnityEventTools.AddPersistentListener(resume.onClick, controller.Resume);
        UnityEventTools.AddPersistentListener(settings.onClick, controller.OpenSettings);
        UnityEventTools.AddPersistentListener(menu.onClick, controller.ReturnToMenu);

        SettingsUI settingsUI = CreateSettingsPanel(canvas, "Pause Settings Panel");
        UnityEventTools.AddPersistentListener(settingsUI.Back.onClick, settingsUI.Controller.Discard);
        UnityEventTools.AddPersistentListener(settingsUI.Back.onClick, controller.CloseSettings);

        SetObjectReference(controller, "pausePanel", pausePanel);
        SetObjectReference(controller, "settingsPanel", settingsUI.Root);
        pausePanel.SetActive(false);
        settingsUI.Root.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static SettingsUI CreateSettingsPanel(RectTransform canvas, string name)
    {
        GameObject root = CreatePanelOverlay(name, canvas);
        SettingsController controller = root.AddComponent<SettingsController>();

        GameObject sheet = CreateUIObject("Settings Sheet", root.transform);
        SetRect(sheet.GetComponent<RectTransform>(), new Vector2(0.2f, 0.08f), new Vector2(0.8f, 0.92f), Vector2.zero, Vector2.zero);
        Image sheetImage = sheet.AddComponent<Image>();
        sheetImage.sprite = uiSprite;
        sheetImage.type = Image.Type.Sliced;
        sheetImage.color = Panel;
        sheet.AddComponent<CanvasGroup>();
        sheet.AddComponent<UIFadeIn>();

        CreateText("Eyebrow", sheet.transform, "SPELLVOX  /  ПАРАМЕТРЫ", 14, FontStyles.Bold, Gold, TextAlignmentOptions.Left,
            new Vector2(0.075f, 0.88f), new Vector2(0.72f, 0.95f), Vector2.zero, Vector2.zero);
        CreateText("Title", sheet.transform, "НАСТРОЙКИ", 43, FontStyles.Bold, Paper, TextAlignmentOptions.Left,
            new Vector2(0.075f, 0.77f), new Vector2(0.72f, 0.89f), Vector2.zero, Vector2.zero);
        CreateText("Hint", sheet.transform, "Изменения сохраняются после нажатия «Применить»", 15, FontStyles.Normal, Muted, TextAlignmentOptions.Left,
            new Vector2(0.075f, 0.71f), new Vector2(0.86f, 0.78f), Vector2.zero, Vector2.zero);

        Transform rows = CreateUIObject("Rows", sheet.transform).transform;
        SetRect((RectTransform)rows, new Vector2(0.075f, 0.25f), new Vector2(0.925f, 0.69f), Vector2.zero, Vector2.zero);

        Slider volume = CreateSliderRow(rows, "ГРОМКОСТЬ", 0f, 1f, out TMP_Text volumeValue, 0.8f, 0);
        Slider sensitivity = CreateSliderRow(rows, "ЧУВСТВИТЕЛЬНОСТЬ", 0.05f, 1f, out TMP_Text sensitivityValue, 0.2f, 1);
        Toggle fullscreen = CreateToggleRow(rows, "ПОЛНОЭКРАННЫЙ РЕЖИМ", 2);
        TMP_Text quality = CreateCycleRow(rows, "КАЧЕСТВО", out Button qualityPrev, out Button qualityNext, 3);
        TMP_Text resolution = CreateCycleRow(rows, "РАЗРЕШЕНИЕ", out Button resolutionPrev, out Button resolutionNext, 4);

        UnityEventTools.AddPersistentListener(volume.onValueChanged, controller.PreviewVolume);
        UnityEventTools.AddPersistentListener(sensitivity.onValueChanged, controller.PreviewSensitivity);
        UnityEventTools.AddPersistentListener(qualityPrev.onClick, controller.PreviousQuality);
        UnityEventTools.AddPersistentListener(qualityNext.onClick, controller.NextQuality);
        UnityEventTools.AddPersistentListener(resolutionPrev.onClick, controller.PreviousResolution);
        UnityEventTools.AddPersistentListener(resolutionNext.onClick, controller.NextResolution);

        Button back = CreateSmallButton("Back", sheet.transform, "НАЗАД", new Vector2(0.075f, 0.08f), new Vector2(0.27f, 0.19f), false);
        Button defaults = CreateSmallButton("Defaults", sheet.transform, "ПО УМОЛЧАНИЮ", new Vector2(0.30f, 0.08f), new Vector2(0.56f, 0.19f), false);
        Button apply = CreateSmallButton("Apply", sheet.transform, "ПРИМЕНИТЬ", new Vector2(0.68f, 0.08f), new Vector2(0.925f, 0.19f), true);
        UnityEventTools.AddPersistentListener(defaults.onClick, controller.RestoreDefaults);
        UnityEventTools.AddPersistentListener(apply.onClick, controller.Apply);

        SetObjectReference(controller, "volumeSlider", volume);
        SetObjectReference(controller, "volumeValue", volumeValue);
        SetObjectReference(controller, "sensitivitySlider", sensitivity);
        SetObjectReference(controller, "sensitivityValue", sensitivityValue);
        SetObjectReference(controller, "fullscreenToggle", fullscreen);
        SetObjectReference(controller, "qualityValue", quality);
        SetObjectReference(controller, "resolutionValue", resolution);

        return new SettingsUI(root, controller, back);
    }

    private static void CreateBackdrop(RectTransform canvas, bool elaborate = true)
    {
        Image background = CreateImage("Background", canvas, DeepInk, Vector2.zero, Vector2.one);
        background.sprite = menuBackground;
        background.color = menuBackground == null ? DeepInk : Color.white;
        background.raycastTarget = false;

        if (!elaborate)
        {
            CreateImage("Loading Veil", canvas, Hex("090607", 0.76f), Vector2.zero, Vector2.one).raycastTarget = false;
            return;
        }

        CreateImage("Left Veil", canvas, Hex("090607", 0.24f), Vector2.zero, new Vector2(0.49f, 1f)).raycastTarget = false;
        CreateImage("Bottom Shade", canvas, Hex("090607", 0.34f), Vector2.zero, new Vector2(1f, 0.19f)).raycastTarget = false;
        CreateImage("Top Rule", canvas, Hex("D7B56D", 0.28f), new Vector2(0.055f, 0.93f), new Vector2(0.45f, 0.932f)).raycastTarget = false;
    }

    private static GameObject CreatePanelOverlay(string name, Transform parent)
    {
        GameObject root = CreateUIObject(name, parent);
        SetRect(root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image dim = root.AddComponent<Image>();
        dim.color = Hex("090607", 0.86f);
        return root;
    }

    private static Button CreateMenuButton(string name, Transform parent, string label, bool primary, bool danger = false)
    {
        GameObject go = CreateUIObject(name, parent);
        LayoutElement element = go.AddComponent<LayoutElement>();
        element.preferredHeight = 64f;
        Image image = go.AddComponent<Image>();
        image.sprite = uiSprite;
        image.type = Image.Type.Sliced;
        image.color = primary ? Hex("1D1A16", 0.98f) : Hex("121315", 0.96f);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = ButtonColors(primary, danger);
        go.AddComponent<UIButtonMotion>();
        Image rail = CreateImage("Gold Rail", go.transform, danger ? Danger : Gold, Vector2.zero, new Vector2(0.008f, 1f));
        rail.raycastTarget = false;
        CreateImage("Bottom Edge", go.transform, Hex("D7B56D", 0.17f), Vector2.zero, new Vector2(1f, 0.025f)).raycastTarget = false;
        TMP_Text text = CreateText("Label", go.transform, label, 17, FontStyles.Bold,
            danger ? Danger : Gold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
        text.characterSpacing = 4f;
        text.raycastTarget = false;
        return button;
    }

    private static Button CreateSmallButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, bool primary)
    {
        GameObject go = CreateUIObject(name, parent);
        SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image image = go.AddComponent<Image>();
        image.sprite = uiSprite;
        image.type = Image.Type.Sliced;
        image.color = primary ? Gold : Hex("211C1A");
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = primary ? FilledGoldButtonColors() : ButtonColors(false, false);
        go.AddComponent<UIButtonMotion>();
        CreateText("Label", go.transform, label, 14, FontStyles.Bold, primary ? Ink : Gold, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
        return button;
    }

    private static Slider CreateSliderRow(Transform parent, string label, float min, float max, out TMP_Text valueText, float initial, int row)
    {
        RectTransform rowRoot = CreateRow(parent, label, row);
        valueText = CreateText("Value", rowRoot, "", 15, FontStyles.Bold, Paper, TextAlignmentOptions.Right,
            new Vector2(0.84f, 0.15f), new Vector2(1f, 0.85f), Vector2.zero, Vector2.zero);

        GameObject sliderObject = CreateUIObject("Slider", rowRoot);
        SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0.45f, 0.32f), new Vector2(0.81f, 0.68f), Vector2.zero, Vector2.zero);
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = initial;

        Image background = CreateImage("Background", sliderObject.transform, Hex("332923"), new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));
        RectTransform fillArea = CreateUIObject("Fill Area", sliderObject.transform).GetComponent<RectTransform>();
        SetRect(fillArea, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(0, 0), new Vector2(-12, 0));
        Image fill = CreateImage("Fill", fillArea, Gold, Vector2.zero, Vector2.one);
        RectTransform handleArea = CreateUIObject("Handle Slide Area", sliderObject.transform).GetComponent<RectTransform>();
        SetRect(handleArea, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
        Image handle = CreateImage("Handle", handleArea, Paper, new Vector2(0f, 0.2f), new Vector2(0f, 0.8f));
        handle.sprite = knobSprite;
        handle.rectTransform.sizeDelta = new Vector2(18, 18);

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        background.raycastTarget = false;
        fill.raycastTarget = false;
        return slider;
    }

    private static Toggle CreateToggleRow(Transform parent, string label, int row)
    {
        RectTransform rowRoot = CreateRow(parent, label, row);
        GameObject toggleObject = CreateUIObject("Toggle", rowRoot);
        SetRect(toggleObject.GetComponent<RectTransform>(), new Vector2(0.91f, 0.18f), new Vector2(1f, 0.82f), Vector2.zero, Vector2.zero);
        Image background = toggleObject.AddComponent<Image>();
        background.sprite = uiSprite;
        background.type = Image.Type.Sliced;
        background.color = Hex("332923");
        Toggle toggle = toggleObject.AddComponent<Toggle>();
        Image check = CreateImage("Checkmark", toggleObject.transform, Gold, new Vector2(0.18f, 0.2f), new Vector2(0.82f, 0.8f));
        check.sprite = uiSprite;
        check.type = Image.Type.Sliced;
        toggle.targetGraphic = background;
        toggle.graphic = check;
        toggle.isOn = true;
        return toggle;
    }

    private static TMP_Text CreateCycleRow(Transform parent, string label, out Button previous, out Button next, int row)
    {
        RectTransform rowRoot = CreateRow(parent, label, row);
        previous = CreateArrowButton("Previous", rowRoot, "<", new Vector2(0.46f, 0.18f), new Vector2(0.54f, 0.82f));
        TMP_Text value = CreateText("Value", rowRoot, "—", 15, FontStyles.Bold, Paper, TextAlignmentOptions.Center,
            new Vector2(0.55f, 0.18f), new Vector2(0.90f, 0.82f), Vector2.zero, Vector2.zero);
        next = CreateArrowButton("Next", rowRoot, ">", new Vector2(0.91f, 0.18f), new Vector2(1f, 0.82f));
        return value;
    }

    private static RectTransform CreateRow(Transform parent, string label, int row)
    {
        float top = 1f - row * 0.2f;
        GameObject rowObject = CreateUIObject(label, parent);
        RectTransform rect = rowObject.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0f, top - 0.19f), new Vector2(1f, top), Vector2.zero, Vector2.zero);
        CreateImage("Rule", rect, Hex("FFFFFF", 0.08f), new Vector2(0f, 0f), new Vector2(1f, 0.018f)).raycastTarget = false;
        CreateText("Label", rect, label, 14, FontStyles.Bold, Muted, TextAlignmentOptions.Left,
            new Vector2(0f, 0.15f), new Vector2(0.42f, 0.85f), Vector2.zero, Vector2.zero);
        return rect;
    }

    private static Button CreateArrowButton(string name, Transform parent, string label, Vector2 min, Vector2 max)
    {
        GameObject go = CreateUIObject(name, parent);
        SetRect(go.GetComponent<RectTransform>(), min, max, Vector2.zero, Vector2.zero);
        Image image = go.AddComponent<Image>();
        image.sprite = uiSprite;
        image.type = Image.Type.Sliced;
        image.color = Hex("211C1A");
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = ButtonColors(false, false);
        go.AddComponent<UIButtonMotion>();
        CreateText("Label", go.transform, label, 18, FontStyles.Bold, Paper, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
        return button;
    }

    private static Slider CreateProgressSlider(Transform parent, Vector2 min, Vector2 max)
    {
        GameObject sliderObject = CreateUIObject("Loading Progress", parent);
        SetRect(sliderObject.GetComponent<RectTransform>(), min, max, Vector2.zero, Vector2.zero);
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        Image background = CreateImage("Track", sliderObject.transform, Hex("332923"), Vector2.zero, Vector2.one);
        Image fill = CreateImage("Fill", sliderObject.transform, Gold, Vector2.zero, Vector2.one);
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = background;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private static GameObject CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return go;
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, FontStyles style, Color color,
        TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = CreateUIObject(name, parent);
        SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = CreateUIObject(name, parent);
        SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }

    private static ColorBlock ButtonColors(bool primary, bool danger)
    {
        Color baseColor = primary ? Hex("1D1A16") : danger ? Hex("211516") : Hex("121315");
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = baseColor;
        colors.highlightedColor = primary ? Hex("3A3022") : danger ? Hex("3A2220") : Hex("2D2822");
        colors.pressedColor = primary ? Hex("241E17") : danger ? Hex("1B1112") : Hex("0D0E10");
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = Hex("211D1A", 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        return colors;
    }

    private static ColorBlock FilledGoldButtonColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Gold;
        colors.highlightedColor = Hex("E7CC91");
        colors.pressedColor = GoldMuted;
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = Hex("6B5937", 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        return colors;
    }

    private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(LoadingPath, true),
            new EditorBuildSettingsScene(GamePath, true)
        };
    }

    private static void DeleteNamed(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);
    }

    private static GameObject FindSceneObject(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in transforms)
            {
                if (child.name == name)
                    return child.gameObject;
            }
        }
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, folder);
    }

    private static Color Hex(string value, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        color.a = alpha;
        return color;
    }

    private readonly struct SettingsUI
    {
        public readonly GameObject Root;
        public readonly SettingsController Controller;
        public readonly Button Back;

        public SettingsUI(GameObject root, SettingsController controller, Button back)
        {
            Root = root;
            Controller = controller;
            Back = back;
        }
    }
}
