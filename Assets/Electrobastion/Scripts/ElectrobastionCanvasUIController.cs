using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum ElectrobastionPerkSource
{
    Inventory,
    Hud,
    Craft
}

public enum ElectrobastionMenuButtonVisualStyle
{
    Default,
    Danger,
    Back,
    Framed
}

public sealed class ElectrobastionCanvasUIController : MonoBehaviour
{
    private const int PreviewPerkInstanceId = 0;
    private const float CraftSlideDuration = 0.35f;
    private const float CraftSlideHiddenRotationOffset = -13f;
    private static readonly Vector2 CraftSlideHiddenOffset = new(-171.44f, -968f);

    [Header("Screens")]
    public GameObject mainMenuScreen;
    public GameObject gameScreen;
    public GameObject pauseScreen;
    public GameObject settingsScreen;
    public GameObject craftScreen;
    public GameObject nextWaveScreen;
    public GameObject endGameScreen;
    public GameObject exitConfirmScreen;

    [Header("Settings Backdrop")]
    public RawImage mainMenuBackgroundImage;
    public RawImage gameBackgroundImage;
    public RawImage settingsBackgroundImage;
    public Image settingsDimImage;
    public Material settingsBackdropBlurMaterial;
    [Range(0f, 0.02f)]
    public float settingsBackdropBlurSize = 0.0045f;
    public Color settingsBackdropTint = new(0.55f, 0.55f, 0.62f, 1f);

    [Header("Buttons")]
    public Button newGameButton;
    public Button continueButton;
    public Button settingsButton;
    public Button exitButton;
    public Button pauseButton;
    public Button resumeButton;
    public Button pauseSettingsButton;
    public Button pauseMainMenuButton;
    public Button pauseExitButton;
    public Button settingsBackButton;
    public Button craftButton;
    public Button craftBackButton;
    public Button createCraftButton;
    public Button energyButton;
    public Button completeWaveButton;
    public Button damageTowerButton;
    public Button startNextWaveButton;
    public Button nextWaveMainMenuButton;
    public Button restartButton;
    public Button endMainMenuButton;
    public Button confirmExitButton;
    public Button cancelExitButton;

    [Header("Menu Button Sprites")]
    public Sprite menuBackButtonSprite;
    public Sprite menuBackButtonHoverSprite;
    public Sprite menuSelectionBolt;
    public Sprite craftHintArrow;

    [Header("Craft Button Sprites")]
    public Sprite craftButtonInactiveSprite;
    public Sprite craftButtonOpenSprite;
    public Sprite craftButtonOpenHoverSprite;
    public Sprite craftButtonCloseSprite;
    public Sprite craftButtonCloseHoverSprite;
    public Sprite craftButtonCraftSprite;
    public Sprite craftButtonCraftHoverSprite;

    [Header("HUD")]
    public Text waveLabel;
    public Text energyLabel;
    public RectTransform towerDurabilityFill;
    public Image towerDurabilityFillImage;
    public Text towerDurabilityLabel;
    [Range(0f, 100f)]
    public float towerCriticalDurabilityThreshold = 25f;
    public Color towerDurabilityFillColor = new(1f, 0.35f, 0.06f, 0.95f);
    public Color towerDurabilityCriticalFillColor = new(1f, 0.05f, 0.02f, 0.98f);
    public Text craftEnergyLabel;
    public Text craftStatusLabel;
    public Text endStatsLabel;
    public Text toastLabel;
    public Text perkTooltip;

    [Header("Perk Views")]
    public RectTransform inventoryContent;
    public RectTransform[] hudSlots = new RectTransform[2];

    [Header("Craft Table")]
    public RectTransform[] craftSlots = new RectTransform[2];
    public RectTransform craftEnergySlot;
    public RectTransform craftResultSlot;

    [Header("Sprites and Textures")]
    public Texture2D perk1Texture;
    public Texture2D perk2Texture;

    [Header("World Perk Drop")]
    public Camera worldCamera;
    public GameObject perk1WorldPrefab;
    public GameObject perk2WorldPrefab;
    public RectTransform perk1DragTemplate;
    public RectTransform perk2DragTemplate;
    public float perkSpawnHeightAboveGround = 0.324f;
    public float fallbackPerkSpawnDistance = 8f;

    [Header("Prototype")]
    public bool showPrototypeActions = true;
    public float startingTowerDurability = 100f;
    public int startingEnergy = 1;

    [Header("Wave Flow")]
    public int nextWaveCountdownSeconds = 5;
    public float roundOverMessageDelay = 2.5f;

    [Header("Energy Pickup")]
    public RectTransform energyDropTarget;
    public RectTransform energyDragTemplate;
    public GameObject energyBadgeIconObject;
    public int energyBottleValue = 5;

    [Header("Craft Dim")]
    public CanvasGroup craftDimGroup;
    public float craftDimFadeDuration = 0.25f;

    [Header("Gameplay Feedback")]
    public Image damageFlashImage;

    private enum ScreenState
    {
        MainMenu,
        Settings,
        Game,
        Pause,
        Craft,
        NextWave,
        EndGame,
        ExitConfirm
    }

    private enum CraftButtonVisualState
    {
        Inactive,
        Open,
        Close,
        Craft
    }

    private sealed class PerkItem
    {
        public PerkItem(int instanceId, string id, string name, int tier = 1)
        {
            InstanceId = instanceId;
            Id = id;
            Name = name;
            Tier = Mathf.Max(1, tier);
        }

        public int InstanceId { get; }
        public string Id { get; }
        public string Name { get; }
        public int Tier { get; }
        public string DisplayName => Name;
    }

    private readonly List<PerkItem> _inventory = new();
    private readonly PerkItem[] _hudPerks = new PerkItem[2];
    private readonly PerkItem[] _craftInputs = new PerkItem[2];
    private readonly Dictionary<int, PerkItem> _itemsById = new();
    private readonly HashSet<int> _itemsPendingAppearAnimation = new();

    private Canvas _canvas;
    private Font _font;
    private RawImage _mainMenuLeftGradient;
    private Sprite _dialogPanelSprite;
    private Sprite _sliderKnobSprite;
    private ScreenState _currentScreen = ScreenState.MainMenu;
    private ScreenState _settingsReturnScreen = ScreenState.MainMenu;
    private ScreenState _exitReturnScreen = ScreenState.MainMenu;
    private int _nextPerkInstanceId = 1;
    private int _wave = 1;
    private int _energy;
    private float _towerDurability;
    private ElectrobastionCameraShake _cameraShake;
    private Camera _menuSuppressedCamera;
    private UniversalAdditionalCameraData _menuSuppressedCameraData;
    private int _menuSavedCullingMask;
    private bool _menuSavedShadows, _menuSavedPost;
    private CameraOverrideOption _menuSavedDepth, _menuSavedColor;
    private bool _hasStartedSession;
    private static bool _startGameAfterSceneReload;
    private float _toastHideAt;

    private GameObject _energyDragObject;
    private RectTransform _energyDragRect;
    private CanvasGroup _energyDragCanvasGroup;
    private ElectrobastionEnergyPickup _energyDragSource;
    private int _energyDragAmount;
    private int _energyDragPointerId = -1;
    private Vector2 _energyDragOffset;
    private bool _energyDragFollowingPointer;
    private Coroutine _energyPickupAnimationRoutine;
    private Coroutine _energyBadgePulseRoutine;
    private Coroutine _energyBadgePickupRoutine;
    private Vector3 _energyBadgeBaseScale = Vector3.one;
    private bool _hasEnergyBadgeBaseScale;
    private bool _towerDurabilityLabelCreatedAtRuntime;

    private bool _craftEnergyPlaced;
    private int _currentCraftCost;
    private Transform _craftButtonOriginalParent;
    private int _craftButtonOriginalSiblingIndex = -1;
    private bool _craftButtonPromoted;
    private Image _craftButtonImage;
    private Selectable.Transition _craftButtonDefaultTransition;
    private SpriteState _craftButtonDefaultSpriteState;
    private Sprite _craftButtonDefaultSprite;
    private Color _craftButtonDefaultColor;
    private bool _craftButtonDefaultsCached;
    private readonly List<BackdropVisualCache> _settingsBackdropVisualCache = new();
    private Material _settingsBackdropRuntimeMaterial;
    private Texture2D _settingsGameBackdropTexture;
    private bool _settingsBackdropReferencesResolved;
    private bool _isCraftButtonHovering;
    private RectTransform _craftButtonHintPanel;
    private RectTransform _craftButtonHintArrow;
    private Text _craftButtonHintText;
    private RectTransform _waveWordRect;
    private int? _hudWave, _hudEnergy, _hudDurability;
    private float _hudWaveLayoutWidth = float.NaN;
    private Font _hudWaveLayoutFont;
    private GameObject _hudEnergyBadge;
    private bool _hudEnergyBadgeHasEnergy;
    private ElectrobastionMenuButtonVisual[] _mainMenuChoices;
    private RectTransform _perkTooltipPanel;
    private RawImage _perkTooltipIcon;
    private Text _perkTooltipDescription;
    private ElectrobastionPerkPickup _worldPerkTooltipOwner;
    private RectTransform _craftPanel;
    private Vector2 _craftPanelOpenAnchoredPosition;
    private float _craftPanelOpenRotationZ;
    private bool _craftPanelOpenPoseCached;
    private float _damageFlashAlpha;

    private Coroutine _nextWaveCountdownCoroutine;
    private Coroutine _craftSlideRoutine;
    private Coroutine _craftDimRoutine;

    private int _activeDragBlockers;

    private readonly struct BackdropVisualCache
    {
        public BackdropVisualCache(RawImage image, Material material, Color color, Texture texture)
        {
            Image = image;
            Material = material;
            Color = color;
            Texture = texture;
        }

        public RawImage Image { get; }
        public Material Material { get; }
        public Color Color { get; }
        public Texture Texture { get; }
    }

    public bool AllowsBastionShooting =>
        _hasStartedSession && (_currentScreen == ScreenState.Game || _currentScreen == ScreenState.Craft);

    internal bool IsBenchmarkMenu => _currentScreen == ScreenState.MainMenu && !_hasStartedSession;
    internal bool IsBenchmarkWaveOne => _currentScreen == ScreenState.Game && _hasStartedSession && _wave == 1;
    internal int BenchmarkEnergy => _energy;
    internal float BenchmarkDurability => _towerDurability;

    private void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null)
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        ResolveEnergyPickupReferences();
        ResolveSettingsBackdropReferences();
        ResolveTowerDurabilityReferences();
        EnsureCraftEnergyDragSource();
        EnsureCraftStatusLabel();
        ConfigureTextOverflowSafety();
        HideEnergyDragTemplate();
        UpdateEnergyBadgeIcon();
        BindButtons();
        ResetSession();

        if (_startGameAfterSceneReload)
        {
            _startGameAfterSceneReload = false;
            _hasStartedSession = true;
            ShowGame();
            ShowToast("Новая игра началась.");
        }
        else
        {
            ShowMainMenu();
        }

        SetPrototypeActionsVisible(showPrototypeActions);
        UpdateCraftButtonState();
    }

    private void Start()
    {
        ResolveEnergyPickupReferences();
        ResolveSettingsBackdropReferences();
        ResolveTowerDurabilityReferences();
        EnsureCraftEnergyDragSource();
        EnsureCraftStatusLabel();
        ConfigureTextOverflowSafety();
        HideEnergyDragTemplate();
        UpdateEnergyBadgeIcon();
        BindButtons();
        UpdateCraftButtonState();

        if (_hasStartedSession)
        {
            // Start the first wave only after every Awake/Start has finished, so the round controller is registered.
            ElectrobastionRoundController.StartActiveRoundForWave(_wave);
        }
    }

    private void Update()
    {
        if (_toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
        {
            SetTextVisible(toastLabel, false);
            _toastHideAt = 0f;
        }

        UpdateEnergyBottleDrag();
        UpdateGameplayFeedback();
        UpdateMainMenuSelection();

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            HandleBackAction();
        }
#endif
    }

    private static void EnableTextBestFit(Text label, int minSize, int maxSize, bool singleLine = false)
    {
        if (label == null)
        {
            return;
        }

        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = Mathf.Max(8, minSize);
        label.resizeTextMaxSize = Mathf.Max(label.resizeTextMinSize, maxSize);
        label.fontSize = label.resizeTextMaxSize;
        label.horizontalOverflow = singleLine ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.lineSpacing = 1f;
    }

    private void ConfigureTextOverflowSafety()
    {
        // Toast lives at the bottom center, clear of the wave/HP HUD and the pause button.
        if (toastLabel != null)
        {
            RectTransform toastPanel = toastLabel.transform.parent as RectTransform;
            if (toastPanel != null)
            {
                toastPanel.anchorMin = new Vector2(0.5f, 0f);
                toastPanel.anchorMax = new Vector2(0.5f, 0f);
                toastPanel.pivot = new Vector2(0.5f, 0f);
                toastPanel.anchoredPosition = new Vector2(0f, 40f);
                toastPanel.sizeDelta = new Vector2(520f, 88f);
                Image toastBackground = toastPanel.GetComponent<Image>();
                if (toastBackground != null)
                {
                    toastBackground.color = new Color(0.039f, 0.063f, 0.141f, 0.94f);
                }
            }

            RectTransform toastRect = toastLabel.rectTransform;
            toastRect.anchorMin = Vector2.zero;
            toastRect.anchorMax = Vector2.one;
            toastRect.pivot = new Vector2(0.5f, 0.5f);
            toastRect.offsetMin = new Vector2(20f, 12f);
            toastRect.offsetMax = new Vector2(-20f, -12f);
            toastLabel.alignment = TextAnchor.MiddleCenter;
            toastLabel.color = new Color(0.945f, 0.965f, 1f, 1f);
            EnableTextBestFit(toastLabel, 18, 24);
        }

        if (waveLabel != null)
        {
            RectTransform waveRect = waveLabel.rectTransform;
            waveRect.anchoredPosition = new Vector2(-40f, -31f);
            waveRect.sizeDelta = new Vector2(114f, 66f);
            waveLabel.alignment = TextAnchor.MiddleRight;
            EnableTextBestFit(waveLabel, 36, 52, true);

            Transform waveWord = waveLabel.transform.parent != null ? waveLabel.transform.parent.Find("Wave Word") : null;
            _waveWordRect = waveWord as RectTransform;
            if (_waveWordRect != null)
            {
                _waveWordRect.sizeDelta = new Vector2(120f, 44f);
                Text waveWordText = _waveWordRect.GetComponent<Text>();
                if (waveWordText != null)
                {
                    waveWordText.alignment = TextAnchor.MiddleRight;
                    waveWordText.color = Color.white;
                    EnableTextBestFit(waveWordText, 22, 29, true);
                }
            }

            _hudWaveLayoutWidth = float.NaN;
            UpdateWaveHud();
        }

        if (energyLabel != null)
        {
            RectTransform energyRect = energyLabel.rectTransform;
            energyRect.anchorMin = new Vector2(0.5f, 0f);
            energyRect.anchorMax = new Vector2(0.5f, 0f);
            energyRect.pivot = new Vector2(0.5f, 0f);
            energyRect.anchoredPosition = new Vector2(-11f, 24f);
            energyRect.sizeDelta = new Vector2(96f, 48f);
            energyLabel.alignment = TextAnchor.MiddleRight;
            EnableTextBestFit(energyLabel, 25, 44, true);
        }

        EnableTextBestFit(towerDurabilityLabel, 26, 36, true);
        EnableTextBestFit(endStatsLabel, 30, 40, true);
        ConfigureScreenLayoutTweaks();
    }

    private void ConfigureGlobalButtonTextFit()
    {
        if (_canvas == null)
        {
            return;
        }

        foreach (Button button in _canvas.GetComponentsInChildren<Button>(true))
        {
            if (button == null)
            {
                continue;
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null)
            {
                continue;
            }

            bool isMainMenuChoice = button == newGameButton || button == continueButton || button == settingsButton || button == exitButton;
            int max = Mathf.Clamp(label.fontSize > 0 ? label.fontSize : 32, 16, isMainMenuChoice ? 72 : 60);
            EnableTextBestFit(label, Mathf.Max(14, Mathf.RoundToInt(max * 0.62f)), max, true);
        }
    }

    private void ConfigureScreenLayoutTweaks()
    {
        ConfigureGlobalButtonTextFit();
        EnsureMainMenuLeftGradient();

        if (mainMenuScreen != null)
        {
            Transform showcase = mainMenuScreen.transform.Find("Turret Showcase");
            SetGameObjectActive(showcase == null ? null : showcase.gameObject, false);
        }

        // Keep the low-HP/damage vignette over the 3D world but underneath every HUD screen, tablet and modal.
        if (damageFlashImage != null && _canvas != null && damageFlashImage.transform.parent == _canvas.transform)
        {
            damageFlashImage.transform.SetSiblingIndex(0);
        }

        if (pauseScreen != null)
        {
            // The authored pause root was a centered tablet-sized rectangle. Stretch the whole
            // overlay, not only Dim, so the scrim covers the viewport at every aspect ratio.
            if (pauseScreen.transform is RectTransform overlayRect)
            {
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.pivot = new Vector2(0.5f, 0.5f);
                overlayRect.anchoredPosition = Vector2.zero;
                overlayRect.sizeDelta = Vector2.zero;
            }

            Transform dim = pauseScreen.transform.Find("Dim");
            if (dim is RectTransform dimRect)
            {
                dimRect.anchorMin = Vector2.zero;
                dimRect.anchorMax = Vector2.one;
                dimRect.anchoredPosition = Vector2.zero;
                dimRect.sizeDelta = Vector2.zero;
            }

            foreach (Button pauseButton in pauseScreen.GetComponentsInChildren<Button>(true))
            {
                RectTransform pauseRect = pauseButton.transform as RectTransform;
                if (pauseRect != null)
                {
                    pauseRect.sizeDelta = new Vector2(370f, 54f);
                }

                Text pauseLabel = pauseButton.GetComponentInChildren<Text>(true);
                if (pauseLabel != null)
                {
                    EnableTextBestFit(pauseLabel, 30, 42, true);
                }
            }
        }

        ApplySettingsLayout(false);
        ConfigureExitConfirmLayout();
        ConfigureEndGameLayout();
    }

    private void ApplySettingsLayout(bool mainMenuMode)
    {
        if (settingsScreen == null)
        {
            return;
        }

        float labelX = mainMenuMode ? -86f : -255f;
        float valueX = mainMenuMode ? 350f : 150f;
        float sliderX = mainMenuMode ? 337f : 150f;
        float resolutionY = mainMenuMode ? 303f : 133f;
        float musicY = mainMenuMode ? 207f : 53f;
        float effectsY = mainMenuMode ? 123f : -22f;
        Vector2 labelSize = new(310f, 48f);
        ConfigureLabelLayout(FindChildComponent<Text>(settingsScreen, "Resolution Label"), new Vector2(labelX, resolutionY), labelSize, TextAnchor.MiddleRight, 24, 28);
        ConfigureLabelLayout(FindChildComponent<Text>(settingsScreen, "Resolution Value"), new Vector2(valueX, resolutionY), new Vector2(240f, 38f), TextAnchor.MiddleLeft, 24, 28);
        ConfigureLabelLayout(FindChildComponent<Text>(settingsScreen, "Music Label"), new Vector2(labelX, musicY), labelSize, TextAnchor.MiddleRight, 24, 28);
        ConfigureLabelLayout(FindChildComponent<Text>(settingsScreen, "Effects Label"), new Vector2(labelX, effectsY), labelSize, TextAnchor.MiddleRight, 24, 28);

        ConfigureSettingsSlider("Music Slider", new Vector2(sliderX, musicY));
        ConfigureSettingsSlider("Effects Slider", new Vector2(sliderX, effectsY));

        SetGameObjectActive(EnsureSettingsDivider().gameObject, mainMenuMode);
        if (settingsBackButton != null)
        {
            Text backLabel = settingsBackButton.GetComponentInChildren<Text>(true);
            if (backLabel != null)
            {
                EnableTextBestFit(backLabel, 28, 40, true);
            }
        }
    }

    private void ConfigureSettingsSlider(string sliderName, Vector2 position)
    {
        RectTransform root = FindChildComponent<RectTransform>(settingsScreen, sliderName);
        if (root == null)
        {
            return;
        }

        root.anchoredPosition = position;
        root.sizeDelta = new Vector2(440f, 24f);
        if (root.TryGetComponent(out Slider slider))
        {
            EnsureSliderFigmaStyle(slider);
        }
        else
        {
            // The canvas scene also supports image-only tracks with a Knob child.
            ApplySliderGraphics(root, null);
        }
    }

    private void EnsureSliderFigmaStyle(Slider slider)
    {
        slider.transition = Selectable.Transition.None;
        ApplySliderGraphics(slider.transform, slider.handleRect);
        slider.SetValueWithoutNotify(slider.value);
    }

    private void ApplySliderGraphics(Transform root, RectTransform knob)
    {
        if (root.TryGetComponent(out Image background))
        {
            background.color = new Color(1f, 1f, 1f, 0f);
            background.raycastTarget = true;
        }

        Image line = root.Find("Track Line")?.GetComponent<Image>();
        if (line == null)
        {
            GameObject lineObject = new("Track Line", typeof(Image));
            lineObject.transform.SetParent(root, false);
            line = lineObject.GetComponent<Image>();
        }

        RectTransform rect = line.rectTransform;
        rect.SetAsFirstSibling();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 2f);
        line.color = new Color(1f, 1f, 1f, 0.9f);
        line.raycastTarget = false;

        if (knob == null)
        {
            knob = root.Find("Knob") as RectTransform;
        }

        if (knob != null && knob.TryGetComponent(out Image knobImage))
        {
            knobImage.sprite = GetSliderKnobSprite();
            knobImage.color = Color.white;
            knobImage.type = Image.Type.Simple;
            // Slider stretches the handle across the track on its perpendicular axis.
            knob.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 24f);
            knob.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 24f);
        }
    }

    private Sprite GetSliderKnobSprite()
    {
        if (_sliderKnobSprite != null)
        {
            return _sliderKnobSprite;
        }

        const int size = 32;
        const float half = size * 0.5f;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
        {
            name = "Slider Knob",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new(x + 0.5f - half, y + 0.5f - half);
                float alpha = Mathf.Clamp01(half - offset.magnitude);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply(false, true);
        _sliderKnobSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        _sliderKnobSprite.name = "Slider Knob";
        _sliderKnobSprite.hideFlags = HideFlags.HideAndDontSave;
        return _sliderKnobSprite;
    }

    private Image EnsureSettingsDivider()
    {
        Image divider = settingsScreen.transform.Find("Settings Divider")?.GetComponent<Image>();
        if (divider == null)
        {
            GameObject dividerObject = new("Settings Divider", typeof(Image));
            dividerObject.transform.SetParent(settingsScreen.transform, false);
            divider = dividerObject.GetComponent<Image>();
        }

        RectTransform rect = divider.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(2f, 548f);
        rect.anchoredPosition = new Vector2(-432f, 101f);
        divider.color = new Color(1f, 1f, 1f, 0.55f);
        divider.raycastTarget = false;
        return divider;
    }

    private void ConfigureExitConfirmLayout()
    {
        if (exitConfirmScreen == null)
        {
            return;
        }

        Transform panel = exitConfirmScreen.transform.Find("Panel");
        if (panel is RectTransform panelRect)
        {
            panelRect.sizeDelta = new Vector2(500f, 260f);
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage == null)
            {
                panelImage = panel.gameObject.AddComponent<Image>();
                panelImage.sprite = GetDialogPanelSprite();
                panelImage.type = Image.Type.Sliced;
                panelImage.color = Color.white;
                panelImage.raycastTarget = true;
                Outline outline = panel.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.32f, 0.46f, 0.95f, 0.35f);
                outline.effectDistance = new Vector2(3f, -3f);
            }
        }

        ConfigureLabelLayout(FindChildComponent<Text>(exitConfirmScreen, "Title"), new Vector2(0f, -22f), new Vector2(444f, 62f), TextAnchor.MiddleCenter, 40, 48);
        ConfigureLabelLayout(FindChildComponent<Text>(exitConfirmScreen, "Copy"), new Vector2(0f, -92f), new Vector2(440f, 60f), TextAnchor.MiddleCenter, 21, 25);

        ConfigureTopAnchoredButton(confirmExitButton, new Vector2(-95f, -174f), new Vector2(170f, 62f), 20, 28);
        ConfigureTopAnchoredButton(cancelExitButton, new Vector2(95f, -174f), new Vector2(170f, 62f), 20, 28);
    }

    private Sprite GetDialogPanelSprite()
    {
        if (_dialogPanelSprite != null)
        {
            return _dialogPanelSprite;
        }

        const int size = 64;
        const float half = size * 0.5f;
        const float radius = 16f;
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
        {
            name = "Dialog Panel",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half);
                float py = Mathf.Abs(y + 0.5f - half);
                float qx = px - (half - radius - 1f);
                float qy = py - (half - radius - 1f);
                float dist = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                if (dist > 1f)
                {
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }

                float edge = Mathf.Clamp01(1f - dist);
                bool border = dist > -2f;
                Color color = border
                    ? new Color(0.33f, 0.48f, 0.95f, 0.95f)
                    : new Color(0.035f, 0.055f, 0.13f, 0.97f);
                color.a *= edge;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply(false, true);
        _dialogPanelSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(22f, 22f, 22f, 22f));
        _dialogPanelSprite.name = "Dialog Panel";
        return _dialogPanelSprite;
    }

    private void ConfigureEndGameLayout()
    {
        if (endGameScreen == null)
        {
            return;
        }

        Transform panel = endGameScreen.transform.Find("Panel");
        RectTransform panelRect = panel as RectTransform;
        if (panelRect != null)
        {
            panelRect.sizeDelta = new Vector2(620f, 380f);
            Image panelImage = panelRect.GetComponent<Image>();
            if (panelImage == null)
            {
                panelImage = panelRect.gameObject.AddComponent<Image>();
                panelImage.sprite = GetDialogPanelSprite();
                panelImage.type = Image.Type.Sliced;
                panelImage.color = new Color(1f, 1f, 1f, 0.92f);
                panelImage.raycastTarget = false;
                Outline outline = panelRect.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.55f, 0.20f, 0.45f, 0.45f);
                outline.effectDistance = new Vector2(3f, -3f);
            }
        }

        ConfigureLabelLayout(FindChildComponent<Text>(endGameScreen, "Title"), new Vector2(0f, -20f), new Vector2(560f, 82f), TextAnchor.MiddleCenter, 48, 62);
        ConfigureLabelLayout(endStatsLabel, new Vector2(0f, -110f), new Vector2(540f, 58f), TextAnchor.MiddleCenter, 30, 40);

        ConfigureTopAnchoredButton(restartButton, new Vector2(0f, -190f), new Vector2(300f, 68f), 22, 28);
        ConfigureTopAnchoredButton(endMainMenuButton, new Vector2(0f, -272f), new Vector2(300f, 68f), 22, 28);
    }

    private static void ConfigureLabelLayout(Text label, Vector2 anchoredPosition, Vector2 size, TextAnchor alignment, int minSize, int maxSize)
    {
        if (label == null)
        {
            return;
        }

        RectTransform rect = label.rectTransform;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        label.alignment = alignment;
        EnableTextBestFit(label, minSize, maxSize, true);
    }

    private static void ConfigureTopAnchoredButton(Button button, Vector2 anchoredPosition, Vector2 size, int minSize, int maxSize)
    {
        if (button == null)
        {
            return;
        }

        RectTransform rect = button.transform as RectTransform;
        if (rect != null)
        {
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        Text label = button.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            EnableTextBestFit(label, minSize, maxSize, true);
        }
    }

    private void EnsureMainMenuLeftGradient()
    {
        if (mainMenuScreen == null || _mainMenuLeftGradient != null)
        {
            return;
        }

        RawImage gradient = mainMenuScreen.transform.Find("Navigation Gradient")?.GetComponent<RawImage>();
        if (gradient == null)
        {
            GameObject gradientObject = new("Navigation Gradient");
            gradientObject.transform.SetParent(mainMenuScreen.transform, false);
            gradientObject.transform.SetSiblingIndex(Mathf.Min(1, mainMenuScreen.transform.childCount - 1));
            gradient = gradientObject.AddComponent<RawImage>();
            RectTransform rect = gradient.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            const int width = 128;
            Texture2D texture = new(width, 1, TextureFormat.RGBA32, false)
            {
                name = "Menu Left Gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                float alpha;
                if (t < 0.34f)
                {
                    alpha = Mathf.Lerp(0.80f, 0.62f, t / 0.34f);
                }
                else if (t < 0.56f)
                {
                    alpha = Mathf.Lerp(0.62f, 0.20f, (t - 0.34f) / 0.22f);
                }
                else
                {
                    alpha = Mathf.Lerp(0.20f, 0f, Mathf.Clamp01((t - 0.56f) / 0.16f));
                }

                texture.SetPixel(x, 0, new Color(0.016f, 0.027f, 0.078f, alpha));
            }

            texture.Apply(false, true);
            gradient.texture = texture;
            gradient.raycastTarget = false;
            gradient.color = Color.white;
        }

        _mainMenuLeftGradient = gradient;
    }

    private void UpdateGameplayFeedback()
    {
        // Damage belongs to live arena play only. Pause, crafting and dialogs keep the HUD
        // underneath, so testing whether gameScreen is merely active leaked the red vignette.
        bool inArena = _hasStartedSession && _currentScreen == ScreenState.Game;
        bool lowHealth = inArena &&
                         _towerDurability > 0f &&
                         _towerDurability <= towerCriticalDurabilityThreshold;

        _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, Mathf.Max(0.01f, Time.unscaledDeltaTime) * 4f);

        if (damageFlashImage != null)
        {
            float pulse = lowHealth ? 0.035f + 0.025f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.8f)) : 0f;
            float alpha = inArena ? Mathf.Clamp01(Mathf.Max(_damageFlashAlpha, pulse)) : 0f;
            Color c = damageFlashImage.color;
            c.a = alpha;
            damageFlashImage.color = c;
            bool visible = alpha > 0.004f;
            if (damageFlashImage.enabled != visible)
            {
                damageFlashImage.enabled = visible;
            }
        }

    }

    private void OnDestroy()
    {
        RestoreWorldRendering();
        StopEnergyBadgePulse();

        if (_sliderKnobSprite != null)
        {
            Destroy(_sliderKnobSprite.texture);
            Destroy(_sliderKnobSprite);
            _sliderKnobSprite = null;
        }

        if (_settingsBackdropRuntimeMaterial != null)
        {
            Destroy(_settingsBackdropRuntimeMaterial);
            _settingsBackdropRuntimeMaterial = null;
        }

        DestroySettingsGameBackdropTexture();
    }


    private void ToggleCraft()
    {
        if (_currentScreen == ScreenState.Craft)
        {
            if (IsCraftReadyToConfirm())
            {
                CreateCraftedPerk();
            }
            else
            {
                CloseCraftTable();
            }

            return;
        }

        ShowCraft();
    }

    private void ReturnCraftInputsToHudIfNeeded()
    {
        for (int i = 0; i < _craftInputs.Length; i++)
        {
            if (_craftInputs[i] == null)
            {
                continue;
            }

            if (i < _hudPerks.Length && _hudPerks[i] == null)
            {
                _hudPerks[i] = _craftInputs[i];
            }
            else
            {
                _inventory.Add(_craftInputs[i]);
            }

            _craftInputs[i] = null;
        }
    }

    private void CloseCraftTable()
    {
        ReturnCraftInputsToHudIfNeeded();

        _craftEnergyPlaced = false;
        _currentCraftCost = 0;

        ClearChildren(craftEnergySlot);
        ClearChildren(craftResultSlot);

        RestoreCraftButtonParent();

        UpdateHud();
        RebuildPerkViews();
        UpdateCraftState();

        _currentScreen = ScreenState.Game;
        SetGameplayPaused(false);
        UpdateCraftButtonState();
        UpdateEnergyBadgePulse();

        PlayCraftCloseAnimation();
    }

    private void PlayCraftOpenAnimation(bool screenWasActive)
    {
        StopCraftSlideRoutine();

        SetGameObjectActive(craftScreen, true);

        if (!screenWasActive)
        {
            SetCraftDimImmediate(0f);
        }

        CacheCraftPanelOpenPose();
        SetCraftPanelSlideProgress(0f);
        _craftSlideRoutine = StartCoroutine(SlideCraftPanelRoutine(0f, 1f, false));
        FadeCraftDim(1f);
    }

    private void PlayCraftCloseAnimation()
    {
        StopCraftSlideRoutine();
        CacheCraftPanelOpenPose();
        FadeCraftDim(0f);

        float startProgress = GetCraftPanelSlideProgress();
        _craftSlideRoutine = StartCoroutine(SlideCraftPanelRoutine(startProgress, 0f, true));
    }

    private void StopCraftSlideRoutine()
    {
        if (_craftSlideRoutine == null)
        {
            return;
        }

        StopCoroutine(_craftSlideRoutine);
        _craftSlideRoutine = null;
    }

    private IEnumerator SlideCraftPanelRoutine(float fromProgress, float toProgress, bool hideWhenDone)
    {
        RectTransform panel = ResolveCraftPanel();
        if (panel == null)
        {
            if (hideWhenDone && _currentScreen == ScreenState.Game)
            {
                SetScreen(gameScreen);
            }

            _craftSlideRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, CraftSlideDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            SetCraftPanelSlideProgress(Mathf.Lerp(fromProgress, toProgress, eased));

            yield return null;
        }

        SetCraftPanelSlideProgress(toProgress);

        if (hideWhenDone && _currentScreen == ScreenState.Game)
        {
            SetScreen(gameScreen);
        }

        _craftSlideRoutine = null;
    }

    private RectTransform ResolveCraftPanel()
    {
        if (_craftPanel != null)
        {
            return _craftPanel;
        }

        if (craftScreen == null)
        {
            return null;
        }

        Transform craftScreenTransform = craftScreen.transform;
        Transform namedPanel = craftScreenTransform.Find("Craft Screen");
        _craftPanel = namedPanel as RectTransform;

        if (_craftPanel == null)
        {
            for (int i = 0; i < craftScreenTransform.childCount; i++)
            {
                Transform child = craftScreenTransform.GetChild(i);
                if (craftDimGroup != null && child == craftDimGroup.transform)
                {
                    continue;
                }

                if (child is RectTransform childRect)
                {
                    _craftPanel = childRect;
                    break;
                }
            }
        }

        if (_craftPanel == null)
        {
            _craftPanel = craftScreenTransform as RectTransform;
        }

        if (_craftPanel != null && _craftPanel.TryGetComponent(out Animator animator))
        {
            animator.enabled = false;
        }

        return _craftPanel;
    }

    private void CacheCraftPanelOpenPose()
    {
        if (_craftPanelOpenPoseCached)
        {
            return;
        }

        RectTransform panel = ResolveCraftPanel();
        if (panel == null)
        {
            return;
        }

        _craftPanelOpenAnchoredPosition = panel.anchoredPosition;
        _craftPanelOpenRotationZ = NormalizeEulerAngle(panel.localEulerAngles.z);
        _craftPanelOpenPoseCached = true;
    }

    private float GetCraftPanelSlideProgress()
    {
        RectTransform panel = ResolveCraftPanel();
        if (panel == null || !_craftPanelOpenPoseCached)
        {
            return 1f;
        }

        Vector2 hiddenPosition = _craftPanelOpenAnchoredPosition + CraftSlideHiddenOffset;
        Vector2 openFromHidden = -CraftSlideHiddenOffset;
        float sqrMagnitude = openFromHidden.sqrMagnitude;
        if (sqrMagnitude <= Mathf.Epsilon)
        {
            return 1f;
        }

        return Mathf.Clamp01(Vector2.Dot(panel.anchoredPosition - hiddenPosition, openFromHidden) / sqrMagnitude);
    }

    private void SetCraftPanelSlideProgress(float progress)
    {
        RectTransform panel = ResolveCraftPanel();
        if (panel == null || !_craftPanelOpenPoseCached)
        {
            return;
        }

        float clampedProgress = Mathf.Clamp01(progress);
        Vector2 hiddenPosition = _craftPanelOpenAnchoredPosition + CraftSlideHiddenOffset;
        panel.anchoredPosition = Vector2.Lerp(hiddenPosition, _craftPanelOpenAnchoredPosition, clampedProgress);

        float hiddenRotation = _craftPanelOpenRotationZ + CraftSlideHiddenRotationOffset;
        float rotationZ = Mathf.LerpAngle(hiddenRotation, _craftPanelOpenRotationZ, clampedProgress);
        panel.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
    }

    private static float NormalizeEulerAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }

    private void SetCraftDimImmediate(float alpha)
    {
        if (craftDimGroup == null)
        {
            return;
        }

        float clampedAlpha = Mathf.Clamp01(alpha);
        craftDimGroup.alpha = clampedAlpha;
        craftDimGroup.interactable = false;
        craftDimGroup.blocksRaycasts = false;
        craftDimGroup.gameObject.SetActive(clampedAlpha > 0f);
    }

    private void FadeCraftDim(float targetAlpha)
    {
        if (craftDimGroup == null)
        {
            return;
        }

        if (_craftDimRoutine != null)
        {
            StopCoroutine(_craftDimRoutine);
        }

        _craftDimRoutine = StartCoroutine(FadeCraftDimRoutine(targetAlpha));
    }

    private IEnumerator FadeCraftDimRoutine(float targetAlpha)
    {
        craftDimGroup.gameObject.SetActive(true);

        float startAlpha = craftDimGroup.alpha;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, craftDimFadeDuration);

        craftDimGroup.interactable = false;
        craftDimGroup.blocksRaycasts = false;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            craftDimGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);

            yield return null;
        }

        craftDimGroup.alpha = targetAlpha;

        if (Mathf.Approximately(targetAlpha, 0f))
        {
            craftDimGroup.blocksRaycasts = false;
            craftDimGroup.gameObject.SetActive(false);
        }

        _craftDimRoutine = null;
    }



    private void PromoteCraftButtonForCraftScreen()
    {
        if (craftButton == null)
        {
            return;
        }

        SetButtonText(craftButton, "ЗАКРЫТЬ");
        craftButton.interactable = true;

        if (_craftButtonPromoted)
        {
            craftButton.transform.SetAsLastSibling();
            return;
        }

        _craftButtonOriginalParent = craftButton.transform.parent;
        _craftButtonOriginalSiblingIndex = craftButton.transform.GetSiblingIndex();

        Transform targetParent = _canvas != null ? _canvas.transform : transform;

        craftButton.transform.SetParent(targetParent, true);
        craftButton.transform.SetAsLastSibling();

        _craftButtonPromoted = true;
    }

    private void RestoreCraftButtonParent()
    {
        if (craftButton != null && _craftButtonPromoted && _craftButtonOriginalParent != null)
        {
            craftButton.transform.SetParent(_craftButtonOriginalParent, true);
            if (_craftButtonOriginalSiblingIndex >= 0)
            {
                craftButton.transform.SetSiblingIndex(Mathf.Min(_craftButtonOriginalSiblingIndex, _craftButtonOriginalParent.childCount - 1));
            }
        }

        _craftButtonPromoted = false;
        _craftButtonOriginalParent = null;
        _craftButtonOriginalSiblingIndex = -1;
        SetButtonText(craftButton, "КРАФТ");
    }

    private void UpdateCraftButtonState()
    {
        if (craftButton == null)
        {
            return;
        }

        if (_currentScreen == ScreenState.Craft)
        {
            _isCraftButtonHovering = false;
            SetCraftButtonHintVisible(false);
            craftButton.interactable = true;
            if (IsCraftReadyToConfirm())
            {
                SetButtonText(craftButton, "СОЗДАТЬ");
                ApplyCraftButtonVisualState(CraftButtonVisualState.Craft);
            }
            else
            {
                SetButtonText(craftButton, "ЗАКРЫТЬ");
                ApplyCraftButtonVisualState(CraftButtonVisualState.Close);
            }

            return;
        }

        bool canOpenCraft = _hasStartedSession && _currentScreen == ScreenState.Game && CanOpenCraftFromHud();
        if (!_hasStartedSession || _currentScreen != ScreenState.Game)
        {
            _isCraftButtonHovering = false;
        }

        craftButton.interactable = _hasStartedSession && _currentScreen == ScreenState.Game;
        SetButtonText(craftButton, "КРАФТ");
        ApplyCraftButtonVisualState(canOpenCraft ? CraftButtonVisualState.Open : CraftButtonVisualState.Inactive);
        UpdateCraftButtonHintVisibility();
    }

    private bool IsCraftReadyToConfirm()
    {
        if (_currentScreen != ScreenState.Craft || !_craftEnergyPlaced)
        {
            return false;
        }

        if (_craftInputs[0] == null || _craftInputs[1] == null)
        {
            return false;
        }

        if (_craftInputs[0].Id != _craftInputs[1].Id)
        {
            return false;
        }

        return _energy >= GetCraftCost(_craftInputs[0], _craftInputs[1]);
    }

    private void ApplyCraftButtonVisualState(CraftButtonVisualState state)
    {
        if (craftButton == null)
        {
            return;
        }

        CacheCraftButtonDefaults();

        if (!HasCraftButtonSpriteOverrides())
        {
            RestoreCraftButtonDefaultVisuals();
            return;
        }

        if (_craftButtonImage == null)
        {
            return;
        }

        Sprite normalSprite = GetCraftButtonNormalSprite(state);
        Sprite hoverSprite = GetCraftButtonHoverSprite(state);
        if (normalSprite == null)
        {
            normalSprite = _craftButtonDefaultSprite;
        }

        if (normalSprite != null)
        {
            _craftButtonImage.sprite = normalSprite;
        }

        _craftButtonImage.color = Color.white;
        _craftButtonImage.preserveAspect = true;
        craftButton.transition = Selectable.Transition.SpriteSwap;
        craftButton.spriteState = new SpriteState
        {
            highlightedSprite = hoverSprite,
            selectedSprite = hoverSprite,
            pressedSprite = hoverSprite != null ? hoverSprite : normalSprite,
            disabledSprite = craftButtonInactiveSprite != null
                ? craftButtonInactiveSprite
                : _craftButtonDefaultSpriteState.disabledSprite
        };
    }

    private void CacheCraftButtonDefaults()
    {
        if (_craftButtonDefaultsCached)
        {
            return;
        }

        _craftButtonImage = craftButton.targetGraphic as Image;
        if (_craftButtonImage == null)
        {
            _craftButtonImage = craftButton.GetComponent<Image>();
        }

        _craftButtonDefaultTransition = craftButton.transition;
        _craftButtonDefaultSpriteState = craftButton.spriteState;
        _craftButtonDefaultSprite = _craftButtonImage == null ? null : _craftButtonImage.sprite;
        _craftButtonDefaultColor = _craftButtonImage == null ? Color.white : _craftButtonImage.color;
        _craftButtonDefaultsCached = true;
    }

    private void RestoreCraftButtonDefaultVisuals()
    {
        if (!_craftButtonDefaultsCached || craftButton == null)
        {
            return;
        }

        craftButton.transition = _craftButtonDefaultTransition;
        craftButton.spriteState = _craftButtonDefaultSpriteState;
        if (_craftButtonImage != null)
        {
            _craftButtonImage.sprite = _craftButtonDefaultSprite;
            _craftButtonImage.color = _craftButtonDefaultColor;
        }
    }

    private bool HasCraftButtonSpriteOverrides()
    {
        return craftButtonInactiveSprite != null ||
            craftButtonOpenSprite != null ||
            craftButtonOpenHoverSprite != null ||
            craftButtonCloseSprite != null ||
            craftButtonCloseHoverSprite != null ||
            craftButtonCraftSprite != null ||
            craftButtonCraftHoverSprite != null;
    }

    private Sprite GetCraftButtonNormalSprite(CraftButtonVisualState state)
    {
        return state switch
        {
            CraftButtonVisualState.Inactive => craftButtonInactiveSprite,
            CraftButtonVisualState.Open => craftButtonOpenSprite,
            CraftButtonVisualState.Close => craftButtonCloseSprite,
            CraftButtonVisualState.Craft => craftButtonCraftSprite,
            _ => null
        };
    }

    private Sprite GetCraftButtonHoverSprite(CraftButtonVisualState state)
    {
        return state switch
        {
            CraftButtonVisualState.Open => craftButtonOpenHoverSprite,
            CraftButtonVisualState.Close => craftButtonCloseHoverSprite,
            CraftButtonVisualState.Craft => craftButtonCraftHoverSprite,
            _ => null
        };
    }

    public void HandleCraftButtonPointerEnter()
    {
        _isCraftButtonHovering = true;
        UpdateCraftButtonHintVisibility();
    }

    public void HandleCraftButtonPointerExit()
    {
        _isCraftButtonHovering = false;
        SetCraftButtonHintVisible(false);
    }

    private void UpdateCraftButtonHintVisibility()
    {
        SetCraftButtonHintVisible(
            _isCraftButtonHovering &&
            _hasStartedSession &&
            _currentScreen == ScreenState.Game);
    }

    private void SetCraftButtonHintVisible(bool visible)
    {
        if (!visible)
        {
            SetGameObjectActive(_craftButtonHintPanel == null ? null : _craftButtonHintPanel.gameObject, false);
            return;
        }

        EnsureCraftButtonHintView();
        if (_craftButtonHintText == null)
        {
            return;
        }

        bool available = CanOpenCraftFromHud();
        _craftButtonHintText.text = available
            ? "Открыть меню крафта"
            : "Для крафта все слоты должны\nбыть заняты одинаковыми\nпо типу перками";
        _craftButtonHintArrow.gameObject.SetActive(!available && craftHintArrow != null);
        _craftButtonHintText.rectTransform.offsetMax = new Vector2(0f, available ? -3f : -25f);
        PositionCraftButtonHint();
        _craftButtonHintPanel.gameObject.SetActive(true);
    }

    private void EnsureCraftButtonHintView()
    {
        if (_craftButtonHintPanel != null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        GameObject panelObject = new("Craft Button Hint");
        panelObject.transform.SetParent(canvasRect, false);
        _craftButtonHintPanel = panelObject.AddComponent<RectTransform>();
        _craftButtonHintPanel.anchorMin = _craftButtonHintPanel.anchorMax = new Vector2(0.5f, 0.5f);
        _craftButtonHintPanel.pivot = new Vector2(0.5f, 1f);
        _craftButtonHintPanel.sizeDelta = new Vector2(235f, 87f);

        GameObject arrowObject = new("Arrow");
        arrowObject.transform.SetParent(_craftButtonHintPanel, false);
        Image arrow = arrowObject.AddComponent<Image>();
        RectTransform arrowRect = arrow.rectTransform;
        _craftButtonHintArrow = arrowRect;
        arrowRect.anchorMin = arrowRect.anchorMax = new Vector2(0.5f, 1f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.anchoredPosition = new Vector2(0f, -9f);
        arrowRect.sizeDelta = new Vector2(29f, 15f);
        arrow.sprite = craftHintArrow;
        arrow.raycastTarget = false;

        GameObject textObject = new("Craft Button Hint Text");
        textObject.transform.SetParent(_craftButtonHintPanel, false);
        _craftButtonHintText = textObject.AddComponent<Text>();
        RectTransform textRect = _craftButtonHintText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        _craftButtonHintText.font = energyLabel != null ? energyLabel.font : _font;
        _craftButtonHintText.alignment = TextAnchor.UpperCenter;
        _craftButtonHintText.color = new Color(0.945f, 0.965f, 1f, 1f);
        _craftButtonHintText.raycastTarget = false;
        EnableTextBestFit(_craftButtonHintText, 13, 19);

        SetGameObjectActive(panelObject, false);
    }

    private void PositionCraftButtonHint()
    {
        if (_craftButtonHintPanel == null || craftButton == null || _canvas == null)
        {
            return;
        }

        RectTransform buttonRect = craftButton.transform as RectTransform;
        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (buttonRect == null || canvasRect == null)
        {
            return;
        }

        Vector3 bottomCenter = buttonRect.TransformPoint(new Vector3(buttonRect.rect.center.x, buttonRect.rect.yMin, 0f));
        Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, bottomCenter);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector2 localPoint))
        {
            return;
        }

        Vector2 hintSize = _craftButtonHintPanel.sizeDelta;

        localPoint.y -= 5f;
        const float margin = 5f;
        Rect canvasBounds = canvasRect.rect;
        float unclampedX = localPoint.x;
        float minX = canvasBounds.xMin + hintSize.x * 0.5f + margin;
        float maxX = canvasBounds.xMax - hintSize.x * 0.5f - margin;
        float minY = canvasBounds.yMin + hintSize.y + margin;
        float maxY = canvasBounds.yMax - margin;

        localPoint.x = minX > maxX ? 0f : Mathf.Clamp(localPoint.x, minX, maxX);
        localPoint.y = minY > maxY ? 0f : Mathf.Clamp(localPoint.y, minY, maxY);
        _craftButtonHintPanel.anchoredPosition = localPoint;

        float arrowLimit = (hintSize.x - _craftButtonHintArrow.sizeDelta.x) * 0.5f;
        float arrowX = Mathf.Clamp(unclampedX - localPoint.x, -arrowLimit, arrowLimit);
        _craftButtonHintArrow.anchoredPosition = new Vector2(arrowX, -9f);
        _craftButtonHintPanel.SetAsLastSibling();
    }

    private bool CanOpenCraftFromHud()
    {
        return string.IsNullOrEmpty(GetHudCraftBlockReason());
    }

    private string GetHudCraftBlockReason()
    {
        if (_hudPerks.Length < 2)
        {
            return "Нужны два слота перков для крафта.";
        }

        if (_hudPerks[0] == null && _hudPerks[1] == null)
        {
            return "В слотах нет перков для крафта.";
        }

        if (_hudPerks[0] == null || _hudPerks[1] == null)
        {
            return "Помести два перка в слоты перед крафтом.";
        }

        if (_hudPerks[0].Id != _hudPerks[1].Id)
        {
            return "Для крафта нужны два перка одного типа.";
        }

        return string.Empty;
    }

    private void TryMoveHudPerksToCraftTable()
    {
        _craftInputs[0] = null;
        _craftInputs[1] = null;
        _craftEnergyPlaced = false;
        _currentCraftCost = 0;

        if (_hudPerks.Length < 2)
        {
            SetCraftStatus("Нужны два HUD-слота.");
            return;
        }

        PerkItem first = _hudPerks[0];
        PerkItem second = _hudPerks[1];

        if (first == null || second == null)
        {
            SetCraftStatus("Помести два перка в HUD.");
            return;
        }

        if (first.Id != second.Id)
        {
            SetCraftStatus("Для крафта нужны два перка одного типа.");
            return;
        }

        _hudPerks[0] = null;
        _hudPerks[1] = null;

        _craftInputs[0] = first;
        _craftInputs[1] = second;

        _currentCraftCost = GetCraftCost(first, second);
        SetCraftStatus(GetCraftPrompt(first, _currentCraftCost));
    }

    private int GetCraftCost(PerkItem first, PerkItem second)
    {
        if (first == null || second == null)
        {
            return 0;
        }

        return Mathf.Max(10, first.Tier * second.Tier * 10);
    }

    private static string GetCraftPrompt(PerkItem item, int cost)
    {
        if (item == null || cost <= 0)
        {
            return "Сначала нужны два подходящих перка.";
        }

        return $"Стоимость: {cost} энергии. {item.DisplayName}, тир {item.Tier}.";
    }

    private string GetCraftEnergyDragBlockReason()
    {
        if (_craftInputs[0] == null || _craftInputs[1] == null)
        {
            return "В слотах нет перков для крафта.";
        }

        if (_craftInputs[0].Id != _craftInputs[1].Id)
        {
            return "Для крафта нужны два перка одного типа.";
        }

        _currentCraftCost = GetCraftCost(_craftInputs[0], _craftInputs[1]);
        if (_currentCraftCost <= 0)
        {
            return "Сначала нужны два подходящих перка.";
        }

        if (_craftEnergyPlaced)
        {
            return "Энергия уже помещена.";
        }

        if (_energy < _currentCraftCost)
        {
            return $"Недостаточно энергии: нужно {_currentCraftCost}, есть {_energy}.";
        }

        return string.Empty;
    }

    private void SetButtonText(Button button, string value)
    {
        if (button == null)
        {
            return;
        }

        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = value;
        }
    }
    public bool IsBlockingBastionShooting =>
    _activeDragBlockers > 0 ||
    _energyDragObject != null ||
    _energyDragFollowingPointer;

    public void BeginBastionShootBlock()
    {
        _activeDragBlockers++;
    }

    public void EndBastionShootBlock()
    {
        _activeDragBlockers = Mathf.Max(0, _activeDragBlockers - 1);
    }

    public RectTransform BeginCraftEnergyDrag(Vector2 screenPosition)
    {
        if (_currentScreen != ScreenState.Craft)
        {
            return null;
        }

        string blockReason = GetCraftEnergyDragBlockReason();
        if (!string.IsNullOrEmpty(blockReason))
        {
            ShowToast(blockReason);
            return null;
        }

        if (energyDragTemplate == null)
        {
            ShowToast("Не назначен шаблон энергии.");
            return null;
        }

        RectTransform canvasRect = _canvas == null ? null : _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return null;
        }

        GameObject dragObject = Instantiate(energyDragTemplate.gameObject, canvasRect);
        dragObject.name = "Craft Energy Drag";
        dragObject.SetActive(true);
        dragObject.transform.SetAsLastSibling();

        RectTransform dragRect = dragObject.GetComponent<RectTransform>();
        if (dragRect != null)
        {
            Vector2 templateSize = energyDragTemplate.rect.size;
            if (templateSize.x <= 0f || templateSize.y <= 0f)
            {
                templateSize = energyDragTemplate.sizeDelta;
            }

            dragRect.anchorMin = new Vector2(0.5f, 0.5f);
            dragRect.anchorMax = new Vector2(0.5f, 0.5f);
            dragRect.pivot = new Vector2(0.5f, 0.5f);
            dragRect.sizeDelta = templateSize;

            MoveRectToScreenPosition(dragRect, screenPosition);
        }

        Image image = dragObject.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = false;
        }

        CanvasGroup group = dragObject.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = dragObject.AddComponent<CanvasGroup>();
        }

        group.alpha = 0.92f;
        group.blocksRaycasts = false;

        BeginBastionShootBlock();

        return dragRect;
    }

    public void EndCraftEnergyDrag(RectTransform dragVisual, Vector2 screenPosition)
    {
        EndBastionShootBlock();

        if (dragVisual == null)
        {
            return;
        }

        if (dragVisual != null)
        {
            Destroy(dragVisual.gameObject);
        }

        if (_currentScreen != ScreenState.Craft)
        {
            return;
        }

        if (craftEnergySlot == null)
        {
            ShowToast("Не назначен слот энергии.");
            return;
        }

        bool droppedOnEnergySlot = RectTransformUtility.RectangleContainsScreenPoint(
            craftEnergySlot,
            screenPosition,
            GetCanvasCamera());

        if (!droppedOnEnergySlot)
        {
            return;
        }

        string blockReason = GetCraftEnergyDragBlockReason();
        if (!string.IsNullOrEmpty(blockReason))
        {
            ShowToast(blockReason);
            return;
        }

        _craftEnergyPlaced = true;
        CreateCraftEnergyVisual();
        UpdateCraftState();
        ShowToast("Энергия помещена.");
    }

    private void EnsureCraftEnergyDragSource()
    {
        if (energyDropTarget == null)
        {
            return;
        }

        ElectrobastionCraftEnergyDragSource source =
            energyDropTarget.GetComponent<ElectrobastionCraftEnergyDragSource>();

        if (source == null)
        {
            source = energyDropTarget.gameObject.AddComponent<ElectrobastionCraftEnergyDragSource>();
        }

        source.Initialize(this);
    }

    private void EnsureCraftStatusLabel()
    {
        if (craftScreen == null)
        {
            return;
        }

        RectTransform panel = ResolveCraftPanel();
        Transform statusParent = panel != null ? (Transform)panel : craftScreen.transform;

        if (craftStatusLabel == null)
        {
            GameObject statusObject = new("Craft Status");
            statusObject.transform.SetParent(statusParent, false);

            craftStatusLabel = statusObject.AddComponent<Text>();
            craftStatusLabel.font = _font;
            craftStatusLabel.raycastTarget = false;
        }
        else if (craftStatusLabel.transform.parent != statusParent)
        {
            craftStatusLabel.transform.SetParent(statusParent, false);
        }

        // Rides with the tablet on the metal bridge between the energy slot and the action button.
        RectTransform statusRect = craftStatusLabel.rectTransform;
        statusRect.anchorMin = new Vector2(0.5f, 0.5f);
        statusRect.anchorMax = new Vector2(0.5f, 0.5f);
        statusRect.pivot = new Vector2(0.5f, 0.5f);
        statusRect.anchoredPosition = new Vector2(0f, -253f);
        statusRect.sizeDelta = new Vector2(420f, 48f);

        craftStatusLabel.fontSize = 26;
        craftStatusLabel.alignment = TextAnchor.MiddleCenter;
        craftStatusLabel.color = new Color(0.835f, 0.965f, 1f, 1f);
        craftStatusLabel.raycastTarget = false;
        EnableTextBestFit(craftStatusLabel, 19, 26, true);
        craftStatusLabel.transform.SetAsLastSibling();
        ConfigureCraftLayout();
    }

    private void ConfigureCraftLayout()
    {
        RectTransform panel = ResolveCraftPanel();
        if (panel == null)
        {
            return;
        }

        Transform captionTransform = panel.Find("Energy");
        RectTransform captionRect = captionTransform as RectTransform;
        if (captionRect != null)
        {
            captionRect.anchorMin = new Vector2(0.5f, 0.5f);
            captionRect.anchorMax = new Vector2(0.5f, 0.5f);
            captionRect.pivot = new Vector2(0.5f, 0.5f);
            captionRect.anchoredPosition = new Vector2(-4f, -94f);
            captionRect.sizeDelta = new Vector2(72f, 42f);

            Text caption = captionRect.GetComponent<Text>();
            if (caption != null)
            {
                caption.font = _font;
                caption.fontSize = 26;
                caption.alignment = TextAnchor.MiddleRight;
                caption.color = new Color(0.753f, 0.831f, 0.910f, 1f);
                EnableTextBestFit(caption, 20, 26, true);
            }
        }

        if (craftEnergyLabel != null)
        {
            RectTransform priceRect = craftEnergyLabel.rectTransform;
            priceRect.anchorMin = new Vector2(0.5f, 0.5f);
            priceRect.anchorMax = new Vector2(0.5f, 0.5f);
            priceRect.pivot = new Vector2(0.5f, 0.5f);
            priceRect.anchoredPosition = new Vector2(88f, -94f);
            priceRect.sizeDelta = new Vector2(96f, 46f);
            craftEnergyLabel.font = _font;
            craftEnergyLabel.fontSize = 34;
            craftEnergyLabel.alignment = TextAnchor.MiddleLeft;
            craftEnergyLabel.color = new Color(0.478f, 0.918f, 1f, 1f);
            EnableTextBestFit(craftEnergyLabel, 24, 34, true);
        }

        if (craftResultSlot != null && craftResultSlot.childCount == 0)
        {
            SetCraftResultSlotDim(true);
        }
    }

    private void SetCraftResultSlotDim(bool dim)
    {
        if (craftResultSlot == null)
        {
            return;
        }

        Image slotImage = craftResultSlot.GetComponent<Image>();
        if (slotImage == null)
        {
            return;
        }

        Color color = slotImage.color;
        color.a = dim ? 0.94f : 0.72f;
        slotImage.color = color;
    }

    private void CreateCraftEnergyVisual()
    {
        ClearChildren(craftEnergySlot);

        if (craftEnergySlot == null || energyDragTemplate == null)
        {
            return;
        }

        GameObject visual = Instantiate(energyDragTemplate.gameObject, craftEnergySlot);
        visual.name = "Craft Energy Placed";
        visual.SetActive(true);

        RectTransform rect = visual.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = energyDragTemplate.sizeDelta;
        }

        Image image = visual.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = false;
        }
    }



    public void StartNewGame()
    {
        Time.timeScale = 1f;

        _startGameAfterSceneReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ContinueGame()
    {
        if (!_hasStartedSession)
        {
            ShowToast("Сначала начни новую игру.");
            return;
        }

        ShowGame();
    }

    public void CompleteWave()
    {
        if (!_hasStartedSession)
        {
            return;
        }

        if (_nextWaveCountdownCoroutine != null)
        {
            return;
        }

        _nextWaveCountdownCoroutine = StartCoroutine(NextWaveCountdownRoutine());
    }

    private IEnumerator NextWaveCountdownRoutine()
    {
        ShowToast("Раунд окончен.", roundOverMessageDelay);
        yield return new WaitForSecondsRealtime(roundOverMessageDelay);

        int countdown = Mathf.Max(1, nextWaveCountdownSeconds);

        for (int secondsLeft = countdown; secondsLeft > 0; secondsLeft--)
        {
            ShowToast($"Новая волна через {secondsLeft}...", 1.1f);
            yield return new WaitForSecondsRealtime(1f);
        }

        ElectrobastionLootDropper.ClearGroundLoot();

        _nextWaveCountdownCoroutine = null;

        StartNextWave();
    }

    public void StartNextWave()
    {
        _wave++;

        // No free energy on new wave.
        // AddEnergy(1, false); must stay removed.

        _towerDurability = Mathf.Min(100f, _towerDurability + 12f);
        UpdateHud();

        ElectrobastionRoundController.StartActiveRoundForWave(_wave);
    }
    public void SetTowerDurability(float value)
    {
        _towerDurability = Mathf.Clamp(value, 0f, 100f);
        UpdateHud();

        if (_towerDurability <= 0f)
        {
            ShowEndGame();
        }
    }
    public void DamageTower(float amount)
    {
        float damage = Mathf.Max(0f, amount);
        if (damage <= 0f || _towerDurability <= 0f)
        {
            return;
        }

        _damageFlashAlpha = Mathf.Min(0.30f, _damageFlashAlpha + Mathf.Lerp(0.10f, 0.24f, Mathf.Clamp01(damage / 20f)));
        SetTowerDurability(_towerDurability - damage);
        ShakeWorldCamera();
    }

    private void ShakeWorldCamera()
    {
        if (_cameraShake == null)
        {
            Camera camera = worldCamera != null ? worldCamera : Camera.main;
            if (camera != null)
            {
                _cameraShake = camera.GetComponent<ElectrobastionCameraShake>();
                if (_cameraShake == null)
                {
                    _cameraShake = camera.gameObject.AddComponent<ElectrobastionCameraShake>();
                }
            }
        }

        _cameraShake?.Shake();
    }

    public void AddEnergy(int amount, bool announce = true)
    {
        int previousEnergy = _energy;
        _energy = Mathf.Max(0, _energy + amount);
        UpdateHud();
        UpdateCraftState();

        if (amount > 0 && _energy > previousEnergy)
        {
            PlayEnergyBadgePickupAnimation(previousEnergy <= 0);
        }

        if (announce && amount != 0)
        {
            ShowToast(amount > 0 ? $"Энергия +{amount}." : $"Энергия {amount}.");
        }
    }

    public void CollectEnergyBottle(int amount)
    {
        AddEnergy(amount, true);
    }
    public bool TrySpendEnergy(int amount)
    {
        amount = Mathf.Max(1, amount);

        if (_energy < amount)
        {
            ShowToast("Недостаточно энергии.");
            return false;
        }

        _energy -= amount;
        UpdateHud();
        UpdateCraftState();

        return true;
    }

    public bool BeginEnergyBottleDrag(
        Vector2 bottleScreenPosition,
        Vector2 pointerScreenPosition,
        int pointerId,
        int amount,
        ElectrobastionEnergyPickup sourcePickup,
        bool followPointer)
    {
        ResolveEnergyPickupReferences();

        RectTransform canvasRect = _canvas == null ? null : _canvas.transform as RectTransform;
        if (canvasRect == null || energyDragTemplate == null)
        {
            return false;
        }

        ClearEnergyDragObject();

        _energyDragObject = Instantiate(energyDragTemplate.gameObject, canvasRect);
        _energyDragObject.name = "Dragged Energy Bottle";
        _energyDragObject.SetActive(true);
        _energyDragObject.transform.SetAsLastSibling();

        _energyDragRect = _energyDragObject.GetComponent<RectTransform>();
        if (_energyDragRect != null)
        {
            Vector2 templateSize = energyDragTemplate.rect.size;
            if (templateSize.x <= 0f || templateSize.y <= 0f)
            {
                templateSize = energyDragTemplate.sizeDelta;
            }

            _energyDragRect.anchorMin = new Vector2(0.5f, 0.5f);
            _energyDragRect.anchorMax = new Vector2(0.5f, 0.5f);
            _energyDragRect.pivot = new Vector2(0.5f, 0.5f);
            _energyDragRect.sizeDelta = templateSize;

            MoveRectToScreenPosition(_energyDragRect, bottleScreenPosition);
        }

        Image image = _energyDragObject.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = false;
        }

        _energyDragCanvasGroup = _energyDragObject.GetComponent<CanvasGroup>();
        if (_energyDragCanvasGroup == null)
        {
            _energyDragCanvasGroup = _energyDragObject.AddComponent<CanvasGroup>();
        }

        _energyDragCanvasGroup.alpha = 0.92f;
        _energyDragCanvasGroup.blocksRaycasts = false;

        _energyDragSource = sourcePickup;
        _energyDragAmount = amount;
        _energyDragPointerId = pointerId;
        _energyDragFollowingPointer = followPointer;

        CaptureEnergyDragOffset(pointerScreenPosition);

        if (followPointer)
        {
            MoveEnergyDragToScreenPosition(pointerScreenPosition);
        }
        else
        {
            GameObject dragObject = _energyDragObject;
            RectTransform dragRect = _energyDragRect;
            CanvasGroup canvasGroup = _energyDragCanvasGroup;
            int energyAmount = _energyDragAmount;

            ClearEnergyDragObject(false);

            if (_energyPickupAnimationRoutine != null)
            {
                StopCoroutine(_energyPickupAnimationRoutine);
            }

            _energyPickupAnimationRoutine = StartCoroutine(CompleteEnergyBottlePickupRoutine(
                dragObject,
                dragRect,
                canvasGroup,
                energyAmount));
        }

        return true;
    }

    private void UpdateEnergyBottleDrag()
    {
        if (!_energyDragFollowingPointer || _energyDragObject == null)
        {
            return;
        }

        if (!TryGetEnergyPointerState(_energyDragPointerId, out Vector2 screenPosition, out bool isPressed))
        {
            CompleteEnergyBottleDrag(_energyDragRect == null ? Vector2.zero : (Vector2)_energyDragRect.position);
            return;
        }

        MoveEnergyDragToScreenPosition(screenPosition);

        if (!isPressed)
        {
            CompleteEnergyBottleDrag(screenPosition);
        }
    }

    private void CompleteEnergyBottleDrag(Vector2 screenPosition)
    {
        if (_energyDragObject == null)
        {
            return;
        }

        bool droppedOnEnergyTarget =
            energyDropTarget != null &&
            RectTransformUtility.RectangleContainsScreenPoint(
                energyDropTarget,
                screenPosition,
                GetCanvasCamera());

        if (droppedOnEnergyTarget)
        {
            GameObject dragObject = _energyDragObject;
            RectTransform dragRect = _energyDragRect;
            CanvasGroup canvasGroup = _energyDragCanvasGroup;
            int energyAmount = _energyDragAmount;

            ClearEnergyDragObject(false);

            if (_energyPickupAnimationRoutine != null)
            {
                StopCoroutine(_energyPickupAnimationRoutine);
            }

            _energyPickupAnimationRoutine = StartCoroutine(CompleteEnergyBottlePickupRoutine(
                dragObject,
                dragRect,
                canvasGroup,
                energyAmount));
        }
        else if (_energyDragSource != null)
        {
            _energyDragSource.RestoreAfterFailedEnergyDrag();
            ClearEnergyDragObject();
        }
        else
        {
            ClearEnergyDragObject();
        }
    }

    private void ClearEnergyDragObject()
    {
        ClearEnergyDragObject(true);
    }

    private void ClearEnergyDragObject(bool destroyVisual)
    {
        if (_energyDragObject != null)
        {
            if (destroyVisual)
            {
                Destroy(_energyDragObject);
            }
        }

        _energyDragObject = null;
        _energyDragRect = null;
        _energyDragCanvasGroup = null;
        _energyDragSource = null;
        _energyDragAmount = 0;
        _energyDragPointerId = -1;
        _energyDragOffset = Vector2.zero;
        _energyDragFollowingPointer = false;
    }

    private IEnumerator CompleteEnergyBottlePickupRoutine(
        GameObject dragObject,
        RectTransform dragRect,
        CanvasGroup canvasGroup,
        int energyAmount)
    {
        if (dragObject != null && dragRect != null && energyDropTarget != null)
        {
            yield return AnimateRectToTargetRoutine(
                dragRect,
                energyDropTarget,
                canvasGroup,
                0.24f,
                true);
        }

        CollectEnergyBottle(energyAmount);

        if (dragObject != null)
        {
            Destroy(dragObject);
        }

        _energyPickupAnimationRoutine = null;
    }

    private void MoveEnergyDragToScreenPosition(Vector2 screenPosition)
    {
        if (_energyDragRect == null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            GetCanvasCamera(),
            out Vector2 localPoint))
        {
            _energyDragRect.anchoredPosition = localPoint + _energyDragOffset;
        }
    }

    private void CaptureEnergyDragOffset(Vector2 screenPosition)
    {
        _energyDragOffset = Vector2.zero;

        if (_energyDragRect == null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            GetCanvasCamera(),
            out Vector2 localPoint))
        {
            _energyDragOffset = _energyDragRect.anchoredPosition - localPoint;
        }
    }

    private Camera GetCanvasCamera()
    {
        if (_canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return _canvas.worldCamera;
    }

    private static bool TryGetEnergyPointerState(int pointerId, out Vector2 screenPosition, out bool isPressed)
    {
#if ENABLE_INPUT_SYSTEM
        if (pointerId < 0 && Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            isPressed = Mouse.current.leftButton.isPressed;
            return true;
        }

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.touchId.ReadValue() == pointerId)
                {
                    screenPosition = touch.position.ReadValue();
                    isPressed = touch.press.isPressed;
                    return true;
                }
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (pointerId < 0)
        {
            screenPosition = Input.mousePosition;
            isPressed = Input.GetMouseButton(0);
            return true;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId == pointerId)
            {
                screenPosition = touch.position;
                isPressed = touch.phase != TouchPhase.Canceled && touch.phase != TouchPhase.Ended;
                return true;
            }
        }
#endif

        screenPosition = default;
        isPressed = false;
        return false;
    }

    public void MoveRectToScreenPosition(RectTransform rectTransform, Vector2 screenPosition)
    {
        if (rectTransform == null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    private IEnumerator AnimateRectToTargetRoutine(
        RectTransform rectTransform,
        RectTransform target,
        CanvasGroup canvasGroup,
        float duration,
        bool fadeOut)
    {
        if (rectTransform == null || target == null || _canvas == null)
        {
            yield break;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            yield break;
        }

        rectTransform.SetAsLastSibling();

        Vector2 startPosition = rectTransform.anchoredPosition;
        Vector2 endPosition = GetRectCenterCanvasPosition(target, canvasRect);
        Vector3 startScale = rectTransform.localScale;
        Vector3 endScale = startScale * 0.45f;
        float startAlpha = canvasGroup == null ? 1f : canvasGroup.alpha;
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float eased = EaseOutCubic(progress);

            rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPosition, endPosition, eased);
            rectTransform.localScale = Vector3.LerpUnclamped(startScale, endScale, eased);

            if (fadeOut && canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0.08f, progress);
            }

            yield return null;
        }

        rectTransform.anchoredPosition = endPosition;
        rectTransform.localScale = endScale;

        if (fadeOut && canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }
    }

    private Vector2 GetRectCenterCanvasPosition(RectTransform source, RectTransform canvasRect)
    {
        Vector3[] corners = new Vector3[4];
        source.GetWorldCorners(corners);
        Vector3 center = (corners[0] + corners[2]) * 0.5f;
        Camera uiCamera = GetCanvasCamera();
        Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(uiCamera, center);

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            uiCamera,
            out Vector2 localPoint)
            ? localPoint
            : Vector2.zero;
    }

    private static float EaseOutCubic(float value)
    {
        value = Mathf.Clamp01(value);
        float inverse = 1f - value;
        return 1f - inverse * inverse * inverse;
    }

    public void ResolveEnergyPickupReferences()
    {
        if (_canvas == null)
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        Transform gameTransform = gameScreen == null ? transform.Find("Game Screen") : gameScreen.transform;
        if (energyDropTarget == null && gameTransform != null)
        {
            energyDropTarget = gameTransform.Find("Energy Badge") as RectTransform;
        }

        if (energyDragTemplate == null && gameTransform != null)
        {
            Transform template = gameTransform.Find("Energy");
            if (template != null && template.GetComponent<Image>() != null)
            {
                energyDragTemplate = template as RectTransform;
            }
        }

        if (energyDropTarget == null && energyLabel != null)
        {
            energyDropTarget = energyLabel.transform.parent as RectTransform;
        }
    }

    private void HideEnergyDragTemplate()
    {
        if (energyDragTemplate != null)
        {
            energyDragTemplate.gameObject.SetActive(false);
        }
    }

    private void UpdateEnergyBadgeIcon()
    {
        ResolveEnergyBadgeIconObject();
        CaptureEnergyBadgeBaseScale();

        if (energyBadgeIconObject == null)
        {
            return;
        }

        // At zero energy keep a faint bottle silhouette in the badge frame instead of an empty hole.
        bool hasEnergy = _energy > 0;
        if (_hudEnergyBadge != energyBadgeIconObject || _hudEnergyBadgeHasEnergy != hasEnergy)
        {
            _hudEnergyBadge = energyBadgeIconObject;
            _hudEnergyBadgeHasEnergy = hasEnergy;
            energyBadgeIconObject.SetActive(true);

            Image image = energyBadgeIconObject.GetComponent<Image>();
            if (image != null)
            {
                image.enabled = true;

                Color color = image.color;
                color.a = hasEnergy ? 1f : 0.22f;
                image.color = color;

                image.raycastTarget = false;
            }
        }

        if (!hasEnergy)
        {
            StopEnergyBadgePulse();
            return;
        }

        UpdateEnergyBadgePulse();
    }

    private void CaptureEnergyBadgeBaseScale()
    {
        if (_hasEnergyBadgeBaseScale || energyBadgeIconObject == null)
        {
            return;
        }

        _energyBadgeBaseScale = energyBadgeIconObject.transform.localScale;
        if (_energyBadgeBaseScale == Vector3.zero)
        {
            _energyBadgeBaseScale = Vector3.one;
        }

        _hasEnergyBadgeBaseScale = true;
    }

    private void UpdateEnergyBadgePulse()
    {
        ResolveEnergyBadgeIconObject();
        CaptureEnergyBadgeBaseScale();

        bool validPair = _craftInputs[0] != null && _craftInputs[1] != null && _craftInputs[0].Id == _craftInputs[1].Id;
        bool canTransferEnergy = _currentCraftCost > 0 && _energy >= _currentCraftCost && !_craftEnergyPlaced;
        bool shouldPulse =
            _currentScreen == ScreenState.Craft &&
            validPair &&
            canTransferEnergy &&
            energyBadgeIconObject != null &&
            energyBadgeIconObject.activeInHierarchy;

        if (shouldPulse)
        {
            if (_energyBadgePulseRoutine == null)
            {
                _energyBadgePulseRoutine = StartCoroutine(EnergyBadgeCraftPulseRoutine());
            }
        }
        else
        {
            StopEnergyBadgePulse();
        }
    }

    private void StopEnergyBadgePulse()
    {
        if (_energyBadgePulseRoutine != null)
        {
            StopCoroutine(_energyBadgePulseRoutine);
            _energyBadgePulseRoutine = null;
        }

        if (energyBadgeIconObject != null && _hasEnergyBadgeBaseScale && _energyBadgePickupRoutine == null)
        {
            energyBadgeIconObject.transform.localScale = _energyBadgeBaseScale;
        }
    }

    private IEnumerator EnergyBadgeCraftPulseRoutine()
    {
        while (energyBadgeIconObject != null && energyBadgeIconObject.activeInHierarchy)
        {
            float wave = (Mathf.Sin(Time.unscaledTime * 5.712f) + 1f) * 0.5f;
            float scale = Mathf.Lerp(1f, 1.06f, wave);
            energyBadgeIconObject.transform.localScale = _energyBadgeBaseScale * scale;
            yield return null;
        }

        _energyBadgePulseRoutine = null;

        if (energyBadgeIconObject != null && _hasEnergyBadgeBaseScale)
        {
            energyBadgeIconObject.transform.localScale = _energyBadgeBaseScale;
        }
    }

    private void PlayEnergyBadgePickupAnimation(bool fromHidden)
    {
        ResolveEnergyBadgeIconObject();
        CaptureEnergyBadgeBaseScale();

        if (energyBadgeIconObject == null || _energyBadgePulseRoutine != null)
        {
            return;
        }

        if (_energyBadgePickupRoutine != null)
        {
            StopCoroutine(_energyBadgePickupRoutine);
        }

        _energyBadgePickupRoutine = StartCoroutine(EnergyBadgePickupAnimationRoutine(fromHidden));
    }

    private IEnumerator EnergyBadgePickupAnimationRoutine(bool fromHidden)
    {
        Transform iconTransform = energyBadgeIconObject == null ? null : energyBadgeIconObject.transform;
        if (iconTransform == null)
        {
            _energyBadgePickupRoutine = null;
            yield break;
        }

        Vector3 startScale = fromHidden ? _energyBadgeBaseScale * 0.55f : _energyBadgeBaseScale;
        Vector3 peakScale = _energyBadgeBaseScale * 1.24f;
        float duration = 0.22f;
        float elapsed = 0f;

        while (elapsed < duration && iconTransform != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            if (progress < 0.55f)
            {
                float upProgress = EaseOutCubic(progress / 0.55f);
                iconTransform.localScale = Vector3.LerpUnclamped(startScale, peakScale, upProgress);
            }
            else
            {
                float downProgress = EaseOutCubic((progress - 0.55f) / 0.45f);
                iconTransform.localScale = Vector3.LerpUnclamped(peakScale, _energyBadgeBaseScale, downProgress);
            }

            yield return null;
        }

        if (iconTransform != null)
        {
            iconTransform.localScale = _energyBadgeBaseScale;
        }

        _energyBadgePickupRoutine = null;
        UpdateEnergyBadgePulse();
    }

    private void ResolveEnergyBadgeIconObject()
    {
        if (energyBadgeIconObject != null)
        {
            return;
        }

        if (energyDropTarget != null)
        {
            Transform icon = energyDropTarget.Find("Energy Badge Icon");
            if (icon != null)
            {
                energyBadgeIconObject = icon.gameObject;
                return;
            }
        }

        if (gameScreen != null)
        {
            Transform icon = gameScreen.transform.Find("Energy Badge/Energy Badge Icon");
            if (icon != null)
            {
                energyBadgeIconObject = icon.gameObject;
            }
        }
    }

    public void HandlePerkClicked(int itemInstanceId, ElectrobastionPerkSource source, int sourceIndex)
    {
        if (source == ElectrobastionPerkSource.Craft)
        {
            return;
        }

        if (!_itemsById.TryGetValue(itemInstanceId, out PerkItem item))
        {
            return;
        }

        bool handled = source == ElectrobastionPerkSource.Inventory
            ? MoveToHudSlot(item, source, sourceIndex, FirstFreeHudSlot())
            : MoveToInventory(item, source, sourceIndex);

        if (handled)
        {
            RebuildPerkViews();
            UpdateCraftState();
        }
    }

    public bool BeginScenePerkDrag(
        Vector2 perkScreenPosition,
        Vector2 pointerScreenPosition,
        int pointerId,
        RectTransform dragTemplate,
        ElectrobastionPerkPickup sourcePickup,
        string perkId,
        string perkDisplayName,
        int perkTier,
        bool followPointer)
    {
        if (dragTemplate == null)
        {
            return false;
        }

        if (_canvas == null)
        {
            _canvas = GetComponentInParent<Canvas>();
        }

        RectTransform canvasRect = _canvas == null ? null : _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return false;
        }

        GameObject dragObject = Instantiate(dragTemplate.gameObject, canvasRect);
        dragObject.name = $"Dragged {perkDisplayName}";
        dragObject.SetActive(true);
        dragObject.transform.SetAsLastSibling();

        RectTransform dragRect = dragObject.GetComponent<RectTransform>();
        if (dragRect != null)
        {
            Vector2 templateSize = dragTemplate.rect.size;
            if (templateSize.x <= 0f || templateSize.y <= 0f)
            {
                templateSize = dragTemplate.sizeDelta;
            }

            dragRect.anchorMin = new Vector2(0.5f, 0.5f);
            dragRect.anchorMax = new Vector2(0.5f, 0.5f);
            dragRect.pivot = new Vector2(0.5f, 0.5f);
            dragRect.sizeDelta = templateSize;

            MoveRectToScreenPosition(dragRect, pointerScreenPosition);
        }

        Image image = dragObject.GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = false;
        }

        CanvasGroup canvasGroup = dragObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = dragObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = 0.92f;
        canvasGroup.blocksRaycasts = false;

        BeginBastionShootBlock();

        StartCoroutine(DragScenePerkToHudRoutine(
            dragObject,
            dragRect,
            pointerId,
            sourcePickup,
            perkId,
            perkDisplayName,
            perkTier));

        return true;
    }

    private static bool TryGetPointerState(int pointerId, out Vector2 screenPosition, out bool isPressed)
    {
#if ENABLE_INPUT_SYSTEM
        if (pointerId < 0 && Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            isPressed = Mouse.current.leftButton.isPressed;
            return true;
        }

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.touchId.ReadValue() == pointerId)
                {
                    screenPosition = touch.position.ReadValue();
                    isPressed = touch.press.isPressed;
                    return true;
                }
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (pointerId < 0)
        {
            screenPosition = Input.mousePosition;
            isPressed = Input.GetMouseButton(0);
            return true;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId == pointerId)
            {
                screenPosition = touch.position;
                isPressed = touch.phase != TouchPhase.Canceled && touch.phase != TouchPhase.Ended;
                return true;
            }
        }
#endif

        screenPosition = default;
        isPressed = false;
        return false;
    }

    private System.Collections.IEnumerator DragScenePerkToHudRoutine(
        GameObject dragObject,
        RectTransform dragRect,
        int pointerId,
        ElectrobastionPerkPickup sourcePickup,
        string perkId,
        string perkDisplayName,
        int perkTier)
    {
        Vector2 screenPosition = Vector2.zero;
        bool isPressed = true;

        while (TryGetPointerState(pointerId, out screenPosition, out isPressed) && isPressed)
        {
            if (dragRect != null)
            {
                MoveRectToScreenPosition(dragRect, screenPosition);
            }

            yield return null;
        }

        int hudSlotIndex = FindSlot(hudSlots, screenPosition);

        if (hudSlotIndex >= 0)
        {
            CanvasGroup canvasGroup = dragObject == null ? null : dragObject.GetComponent<CanvasGroup>();
            if (dragRect != null && hudSlotIndex < hudSlots.Length && hudSlots[hudSlotIndex] != null)
            {
                yield return AnimateRectToTargetRoutine(
                    dragRect,
                    hudSlots[hudSlotIndex],
                    canvasGroup,
                    0.22f,
                    true);
            }

            PerkItem newPerk = new(
                _nextPerkInstanceId++,
                string.IsNullOrWhiteSpace(perkId) ? "unknown" : perkId,
                string.IsNullOrWhiteSpace(perkDisplayName) ? "Perk" : perkDisplayName,
                perkTier);

            _itemsById[newPerk.InstanceId] = newPerk;

            if (_hudPerks[hudSlotIndex] != null)
            {
                PerkItem replaced = _hudPerks[hudSlotIndex];
                DropPerkToRightSideOfScene(replaced);
                _itemsById.Remove(replaced.InstanceId);
            }

            _hudPerks[hudSlotIndex] = newPerk;
            _itemsPendingAppearAnimation.Add(newPerk.InstanceId);

            RebuildPerkViews();
            UpdateCraftState();
            ShowToast("Перк добавлен в HUD.");
        }
        else if (sourcePickup != null)
        {
            sourcePickup.RestoreAfterFailedPerkDrag();
        }

        if (dragObject != null)
        {
            Destroy(dragObject);
        }

        EndBastionShootBlock();
    }

    public void HandlePerkDropped(int itemInstanceId, ElectrobastionPerkSource source, int sourceIndex, Vector2 screenPosition)
    {
        if (source == ElectrobastionPerkSource.Craft)
        {
            RebuildPerkViews();
            UpdateCraftState();
            return;
        }

        if (!_itemsById.TryGetValue(itemInstanceId, out PerkItem item))
        {
            RebuildPerkViews();
            return;
        }

        bool handled = false;

        // 1. If craft screen is open, allow drop into craft slots.
        if (_currentScreen == ScreenState.Craft)
        {
            int craftSlot = FindSlot(craftSlots, screenPosition);
            if (craftSlot >= 0)
            {
                handled = MoveToCraftSlot(item, source, sourceIndex, craftSlot);
            }
        }

        // 2. Allow drop into HUD slots.
        // This keeps HUD-to-HUD movement working.
        if (!handled)
        {
            int hudSlot = FindSlot(hudSlots, screenPosition);
            if (hudSlot >= 0)
            {
                handled = MoveToHudSlot(item, source, sourceIndex, hudSlot);
            }
        }

        // 3. Allow returning to inventory panel.
        if (!handled &&
            source != ElectrobastionPerkSource.Inventory &&
            inventoryContent != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryContent, screenPosition, GetCanvasCamera()))
        {
            handled = MoveToInventory(item, source, sourceIndex);
        }

        // 4. If dragged from HUD and dropped outside UI targets,
        // spawn the corresponding 3D perk object back into the scene.
        if (!handled && source == ElectrobastionPerkSource.Hud)
        {
            handled = TryDropHudPerkToScene(item, sourceIndex, screenPosition);
        }

        RebuildPerkViews();
        UpdateCraftState();
    }

    public void ShowPerkTooltip(int itemInstanceId, RectTransform sourceRect)
    {
        if (perkTooltip == null || !_itemsById.TryGetValue(itemInstanceId, out PerkItem item))
        {
            return;
        }

        _worldPerkTooltipOwner = null;
        ShowPerkTooltip(item.Id, item.DisplayName, item.Tier, GetRectTopScreenPosition(sourceRect));
    }

    public void ShowWorldPerkTooltip(
        ElectrobastionPerkPickup owner,
        string perkId,
        string perkDisplayName,
        int perkTier,
        Vector2 screenPosition)
    {
        if (owner == null || _currentScreen != ScreenState.Game)
        {
            // World pickups sit under the tablet/pause overlays; never float their tooltip above modal screens.
            return;
        }

        _worldPerkTooltipOwner = owner;
        ShowPerkTooltip(perkId, perkDisplayName, perkTier, screenPosition);
    }

    public void HideWorldPerkTooltip(ElectrobastionPerkPickup owner)
    {
        if (_worldPerkTooltipOwner == owner)
        {
            HidePerkTooltip();
        }
    }

    public void HidePerkTooltip()
    {
        _worldPerkTooltipOwner = null;
        SetPerkTooltipVisible(false);
    }

    private static string FormatTier(int tier)
    {
        return $"Тир {Mathf.Max(1, tier)}";
    }

    private void ShowPerkTooltip(string perkId, string perkDisplayName, int perkTier, Vector2 screenPosition)
    {
        if (perkTooltip == null)
        {
            return;
        }

        EnsurePerkTooltipView();

        int tier = Mathf.Max(1, perkTier);
        perkTooltip.text = $"{GetPerkTooltipName(perkId, perkDisplayName)} {tier}";

        if (_perkTooltipDescription != null)
        {
            _perkTooltipDescription.text = GetPerkTooltipDescription(perkId);
        }

        if (_perkTooltipIcon != null)
        {
            _perkTooltipIcon.texture = GetPerkTexture(perkId);
            _perkTooltipIcon.color = _perkTooltipIcon.texture == null ? GetPerkColor(perkId) : Color.white;
        }

        PositionPerkTooltip(screenPosition);
        SetPerkTooltipVisible(true);
    }

    private void EnsurePerkTooltipView()
    {
        if (perkTooltip == null)
        {
            return;
        }

        _perkTooltipPanel = perkTooltip.transform.parent as RectTransform;
        if (_perkTooltipPanel == null || _perkTooltipPanel.GetComponent<Image>() == null)
        {
            _perkTooltipPanel = perkTooltip.rectTransform;
        }

        _perkTooltipPanel.sizeDelta = new Vector2(620f, 220f);
        _perkTooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        _perkTooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        _perkTooltipPanel.pivot = new Vector2(0.5f, 0f);

        Image panelImage = _perkTooltipPanel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = new Color(0.02f, 0.03f, 0.12f, 0.96f);
            panelImage.raycastTarget = false;
        }

        Outline panelOutline = _perkTooltipPanel.GetComponent<Outline>();
        if (panelOutline == null)
        {
            panelOutline = _perkTooltipPanel.gameObject.AddComponent<Outline>();
        }

        panelOutline.effectColor = new Color(0.05f, 0.72f, 1f, 0.95f);
        panelOutline.effectDistance = new Vector2(4f, -4f);

        RectTransform titleRect = perkTooltip.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(202f, -31f);
        titleRect.sizeDelta = new Vector2(364f, 50f);

        perkTooltip.font = _font;
        perkTooltip.fontSize = 40;
        perkTooltip.alignment = TextAnchor.MiddleLeft;
        perkTooltip.color = Color.white;
        perkTooltip.raycastTarget = false;
        EnableTextBestFit(perkTooltip, 30, 40, true);

        EnsurePerkTooltipIcon();
        EnsurePerkTooltipDescription();
    }

    private void EnsurePerkTooltipIcon()
    {
        if (_perkTooltipIcon != null || _perkTooltipPanel == null)
        {
            return;
        }

        GameObject iconObject = new("Perk Tooltip Icon");
        iconObject.transform.SetParent(_perkTooltipPanel, false);

        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(48f, 0f);
        iconRect.sizeDelta = new Vector2(136f, 136f);

        _perkTooltipIcon = iconObject.AddComponent<RawImage>();
        _perkTooltipIcon.raycastTarget = false;
    }

    private void EnsurePerkTooltipDescription()
    {
        if (_perkTooltipDescription != null || _perkTooltipPanel == null)
        {
            return;
        }

        Text existingDescription = _perkTooltipPanel.Find("Perk Tooltip Description")?.GetComponent<Text>();
        if (existingDescription != null)
        {
            _perkTooltipDescription = existingDescription;
        }
        else
        {
            GameObject descriptionObject = new("Perk Tooltip Description");
            descriptionObject.transform.SetParent(_perkTooltipPanel, false);
            _perkTooltipDescription = descriptionObject.AddComponent<Text>();
        }

        RectTransform descriptionRect = _perkTooltipDescription.rectTransform;
        descriptionRect.anchorMin = new Vector2(0f, 1f);
        descriptionRect.anchorMax = new Vector2(0f, 1f);
        descriptionRect.pivot = new Vector2(0f, 1f);
        descriptionRect.anchoredPosition = new Vector2(202f, -86f);
        descriptionRect.sizeDelta = new Vector2(364f, 102f);

        _perkTooltipDescription.font = _font;
        _perkTooltipDescription.fontSize = 26;
        _perkTooltipDescription.alignment = TextAnchor.UpperLeft;
        _perkTooltipDescription.color = new Color(0.835f, 0.898f, 0.965f, 1f);
        _perkTooltipDescription.raycastTarget = false;
        EnableTextBestFit(_perkTooltipDescription, 21, 26);
    }

    private Vector2 GetRectTopScreenPosition(RectTransform sourceRect)
    {
        if (sourceRect == null)
        {
            return GetDefaultTooltipScreenPosition();
        }

        Vector3[] corners = new Vector3[4];
        sourceRect.GetWorldCorners(corners);
        Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
        Camera camera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
        return RectTransformUtility.WorldToScreenPoint(camera, topCenter) + Vector2.up * 18f;
    }

    private Vector2 GetDefaultTooltipScreenPosition()
    {
        RectTransform canvasRect = _canvas == null ? null : _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return Vector2.zero;
        }

        return RectTransformUtility.WorldToScreenPoint(null, canvasRect.position);
    }

    private void PositionPerkTooltip(Vector2 screenPosition)
    {
        if (_perkTooltipPanel == null || _canvas == null)
        {
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        if (canvasRect == null)
        {
            return;
        }

        if (_perkTooltipPanel.parent != canvasRect)
        {
            _perkTooltipPanel.SetParent(canvasRect, true);
        }

        Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, uiCamera, out Vector2 localPoint))
        {
            return;
        }

        Vector2 tooltipSize = _perkTooltipPanel.rect.size;
        if (tooltipSize.x <= 0f || tooltipSize.y <= 0f)
        {
            tooltipSize = _perkTooltipPanel.sizeDelta;
        }

        const float margin = 24f;
        Rect canvasBounds = canvasRect.rect;
        float minX = canvasBounds.xMin + tooltipSize.x * 0.5f + margin;
        float maxX = canvasBounds.xMax - tooltipSize.x * 0.5f - margin;
        float minY = canvasBounds.yMin + margin;
        float maxY = canvasBounds.yMax - tooltipSize.y - margin;

        float x = minX > maxX ? 0f : Mathf.Clamp(localPoint.x, minX, maxX);
        float y = localPoint.y;
        if (y > maxY)
        {
            // No room above the source (a pickup near the top edge): flip below the anchor instead of covering the target.
            y = localPoint.y - tooltipSize.y - 40f;
        }

        y = minY > maxY ? 0f : Mathf.Clamp(y, minY, maxY);
        _perkTooltipPanel.anchoredPosition = new Vector2(x, y);
        _perkTooltipPanel.SetAsLastSibling();
    }

    private void SetPerkTooltipVisible(bool visible)
    {
        if (perkTooltip == null)
        {
            return;
        }

        if (_perkTooltipPanel == null)
        {
            _perkTooltipPanel = perkTooltip.transform.parent as RectTransform;
        }

        if (_perkTooltipPanel != null && _perkTooltipPanel.GetComponent<Image>() != null)
        {
            SetGameObjectActive(_perkTooltipPanel.gameObject, visible);
        }
        else
        {
            SetTextVisible(perkTooltip, visible);
        }
    }

    private static string GetPerkTooltipName(string perkId, string fallbackName)
    {
        return perkId switch
        {
            "perk1" => "Стойкость",
            "perk2" => "Добыча",
            _ => string.IsNullOrWhiteSpace(fallbackName) ? "Перк" : fallbackName
        };
    }

    private static string GetPerkTooltipDescription(string perkId)
    {
        return perkId switch
        {
            "perk1" => "Снижает получаемый урон",
            "perk2" => "Даёт больше энергии\nпри её сборе",
            _ => "Перетащи в слот HUD или в крафт."
        };
    }

    public void CreateCardVisual(RectTransform parent, int itemInstanceId, ElectrobastionPerkSource source, int sourceIndex, bool compact)
    {
        if (!_itemsById.TryGetValue(itemInstanceId, out PerkItem item))
        {
            return;
        }

        GameObject card = new($"Perk {item.DisplayName}");
        card.transform.SetParent(parent, false);
        RectTransform rect = card.AddComponent<RectTransform>();
        rect.sizeDelta = compact ? new Vector2(78f, 78f) : new Vector2(250f, 78f);

        Image background = card.AddComponent<Image>();
        background.color = item.Tier > 1
            ? new Color(0.55f, 0.22f, 0.08f, 0.95f)
            : new Color(0.05f, 0.11f, 0.17f, 0.92f);

        CanvasGroup canvasGroup = card.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = true;

        if (_itemsPendingAppearAnimation.Remove(itemInstanceId))
        {
            canvasGroup.alpha = 0f;
            rect.localScale = Vector3.one * 0.78f;
            StartCoroutine(PlayUiAppearRoutine(rect, canvasGroup));
        }

        GameObject iconObject = new("Icon");
        iconObject.transform.SetParent(card.transform, false);
        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = compact ? Vector2.zero : new Vector2(10f, 0f);
        iconRect.sizeDelta = compact ? rect.sizeDelta : new Vector2(56f, 56f);
        RawImage icon = iconObject.AddComponent<RawImage>();
        icon.texture = GetPerkTexture(item.Id);
        icon.color = icon.texture == null ? GetPerkColor(item.Id) : Color.white;

        if (!compact)
        {
            Text name = CreateText(card.transform, "Name", item.DisplayName, 20, TextAnchor.MiddleLeft, Color.white);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = new Vector2(1f, 0.5f);
            nameRect.pivot = new Vector2(0f, 0.5f);
            nameRect.anchoredPosition = new Vector2(76f, 12f);
            nameRect.sizeDelta = new Vector2(-86f, 30f);

            Text tier = CreateText(card.transform, "Tier", FormatTier(item.Tier), 14, TextAnchor.MiddleLeft, new Color(0.74f, 0.84f, 0.93f));
            RectTransform tierRect = tier.rectTransform;
            tierRect.anchorMin = new Vector2(0f, 0.5f);
            tierRect.anchorMax = new Vector2(1f, 0.5f);
            tierRect.pivot = new Vector2(0f, 0.5f);
            tierRect.anchoredPosition = new Vector2(76f, -16f);
            tierRect.sizeDelta = new Vector2(-86f, 24f);
        }
        else if (item.Tier > 1)
        {
            Text badge = CreateText(card.transform, "Tier Badge", $"T{item.Tier}", 16, TextAnchor.LowerRight, new Color(1f, 0.82f, 0.35f, 1f));
            RectTransform badgeRect = badge.rectTransform;
            badgeRect.anchorMin = new Vector2(1f, 0f);
            badgeRect.anchorMax = new Vector2(1f, 0f);
            badgeRect.pivot = new Vector2(1f, 0f);
            badgeRect.anchoredPosition = new Vector2(-4f, 3f);
            badgeRect.sizeDelta = new Vector2(44f, 20f);
            badge.raycastTarget = false;
        }

        ElectrobastionCanvasPerkDragItem dragItem = card.AddComponent<ElectrobastionCanvasPerkDragItem>();
        dragItem.Initialize(this, _canvas, itemInstanceId, source, sourceIndex);
    }

    private IEnumerator PlayUiAppearRoutine(RectTransform rectTransform, CanvasGroup canvasGroup)
    {
        if (rectTransform == null || canvasGroup == null)
        {
            yield break;
        }

        Vector3 baseScale = Vector3.one;
        Vector3 startScale = baseScale * 0.78f;
        Vector3 peakScale = baseScale * 1.08f;
        float duration = 0.2f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.SmoothStep(0f, 1f, progress);

            if (progress < 0.72f)
            {
                rectTransform.localScale = Vector3.LerpUnclamped(startScale, peakScale, EaseOutCubic(progress / 0.72f));
            }
            else
            {
                rectTransform.localScale = Vector3.LerpUnclamped(peakScale, baseScale, EaseOutCubic((progress - 0.72f) / 0.28f));
            }

            yield return null;
        }

        canvasGroup.alpha = 1f;
        rectTransform.localScale = baseScale;
    }

    private void BindButtons()
    {
        Bind(newGameButton, StartNewGame);
        Bind(continueButton, ContinueGame);
        Bind(settingsButton, ToggleMainMenuSettings);
        Bind(exitButton, () => ShowExitConfirm(ScreenState.MainMenu));
        Bind(settingsBackButton, () => ShowScreen(_settingsReturnScreen));
        Bind(pauseButton, ShowPause);
        Bind(resumeButton, ShowGame);
        Bind(pauseSettingsButton, () => ShowSettings(ScreenState.Pause));
        Bind(pauseMainMenuButton, ReturnToMainMenu);
        Bind(pauseExitButton, () => ShowExitConfirm(ScreenState.Pause));
        Bind(craftButton, ToggleCraft);
        Bind(craftBackButton, ToggleCraft);
        Bind(createCraftButton, CreateCraftedPerk);
        Bind(energyButton, () => AddEnergy(1));
        Bind(completeWaveButton, CompleteWave);
        Bind(damageTowerButton, () => SetTowerDurability(_towerDurability - 35f));
        Bind(startNextWaveButton, StartNextWave);
        Bind(nextWaveMainMenuButton, ReturnToMainMenu);
        Bind(restartButton, StartNewGame);
        Bind(endMainMenuButton, ReturnToMainMenu);
        Bind(confirmExitButton, QuitGame);
        Bind(cancelExitButton, () => ShowScreen(_exitReturnScreen));

        ConfigureMenuButtonVisuals();
        EnsureCraftButtonHoverHintTrigger();
    }

    private static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }
    }

    private void ConfigureMenuButtonVisuals()
    {
        if (_mainMenuChoices != null)
        {
            return;
        }

        ConfigureMenuButtonVisual(newGameButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(continueButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(settingsButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(exitButton, ElectrobastionMenuButtonVisualStyle.Danger);
        _mainMenuChoices = new ElectrobastionMenuButtonVisual[4];
        Button[] menuButtons = { newGameButton, continueButton, settingsButton, exitButton };
        for (int i = 0; i < menuButtons.Length; i++)
        {
            if (menuButtons[i] != null)
            {
                _mainMenuChoices[i] = menuButtons[i].GetComponent<ElectrobastionMenuButtonVisual>();
                _mainMenuChoices[i].SetSelectionMarker(menuSelectionBolt);
            }
        }
        UpdateMainMenuSelection();
        ConfigureMenuButtonVisual(resumeButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(pauseSettingsButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(pauseMainMenuButton, ElectrobastionMenuButtonVisualStyle.Back);
        ConfigureMenuButtonVisual(pauseExitButton, ElectrobastionMenuButtonVisualStyle.Danger);
        ConfigureMenuButtonVisual(settingsBackButton, ElectrobastionMenuButtonVisualStyle.Framed, menuBackButtonSprite, menuBackButtonHoverSprite);
        ConfigureMenuButtonVisual(nextWaveMainMenuButton, ElectrobastionMenuButtonVisualStyle.Default);
        ConfigureMenuButtonVisual(restartButton, ElectrobastionMenuButtonVisualStyle.Framed, menuBackButtonSprite, menuBackButtonHoverSprite);
        ConfigureMenuButtonVisual(endMainMenuButton, ElectrobastionMenuButtonVisualStyle.Framed, menuBackButtonSprite, menuBackButtonHoverSprite);
        ConfigureMenuButtonVisual(confirmExitButton, ElectrobastionMenuButtonVisualStyle.Framed, menuBackButtonSprite, menuBackButtonHoverSprite);
        ConfigureMenuButtonVisual(cancelExitButton, ElectrobastionMenuButtonVisualStyle.Framed, menuBackButtonSprite, menuBackButtonHoverSprite);
    }

    private void UpdateMainMenuSelection()
    {
        if (_mainMenuChoices == null || mainMenuScreen == null || !mainMenuScreen.activeInHierarchy)
        {
            return;
        }

        // No choice is highlighted by default. A highlight comes only from an explicit
        // hover or keyboard/gamepad selection.
        ElectrobastionMenuButtonVisual highlight = null;
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        foreach (ElectrobastionMenuButtonVisual choice in _mainMenuChoices)
        {
            if (choice != null && choice.isActiveAndEnabled && choice.gameObject == selected)
            {
                highlight = choice;
                break;
            }
        }

        foreach (ElectrobastionMenuButtonVisual choice in _mainMenuChoices)
        {
            if (choice != null && choice.isActiveAndEnabled && choice.HasPointer)
            {
                highlight = choice;
                break;
            }
        }

        foreach (ElectrobastionMenuButtonVisual choice in _mainMenuChoices)
        {
            choice?.SetActiveHighlight(choice == highlight);
        }
    }

    private static void ConfigureMenuButtonVisual(
        Button button,
        ElectrobastionMenuButtonVisualStyle style,
        Sprite backgroundSprite = null,
        Sprite backgroundHoverSprite = null)
    {
        if (button == null)
        {
            return;
        }

        button.transition = Selectable.Transition.None;
        ElectrobastionMenuButtonVisual visual = button.GetComponent<ElectrobastionMenuButtonVisual>();
        if (visual == null)
        {
            visual = button.gameObject.AddComponent<ElectrobastionMenuButtonVisual>();
        }

        visual.Initialize(style, backgroundSprite, backgroundHoverSprite);
    }

    private void EnsureCraftButtonHoverHintTrigger()
    {
        if (craftButton == null)
        {
            return;
        }

        ElectrobastionCraftButtonHoverHint hoverHint = craftButton.GetComponent<ElectrobastionCraftButtonHoverHint>();
        if (hoverHint == null)
        {
            hoverHint = craftButton.gameObject.AddComponent<ElectrobastionCraftButtonHoverHint>();
        }

        hoverHint.Initialize(this);
    }

    private void ResetSession()
    {
        _wave = 1;
        _energy = Mathf.Max(0, startingEnergy);
        _towerDurability = startingTowerDurability;
        _itemsById.Clear();
        _inventory.Clear();

        for (int i = 0; i < _hudPerks.Length; i++)
        {
            _hudPerks[i] = null;
        }

        for (int i = 0; i < _craftInputs.Length; i++)
        {
            _craftInputs[i] = null;
        }

        ClearEnergyDragObject();

        AddInventoryPerk("perk1", "Perk 1");
        AddInventoryPerk("perk1", "Perk 1");
        AddInventoryPerk("perk2", "Perk 2");

        UpdateHud();
        RebuildPerkViews();
        UpdateCraftState();
        SetTextVisible(toastLabel, false);
        HidePerkTooltip();
    }

    private void AddInventoryPerk(string id, string name, int tier = 1)
    {
        PerkItem item = new(_nextPerkInstanceId++, id, name, tier);
        _itemsById[item.InstanceId] = item;
        _inventory.Add(item);
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        ReturnCraftInputsToHudIfNeeded();
        ClearEnergyDragObject();
        ElectrobastionRoundController.StopActiveRoundAndClearEnemies();
        _hasStartedSession = false;
        ShowMainMenu();
    }

    private void ToggleMainMenuSettings()
    {
        if (_currentScreen == ScreenState.Settings && _settingsReturnScreen == ScreenState.MainMenu)
        {
            ShowMainMenu();
            return;
        }

        ShowSettings(ScreenState.MainMenu);
    }

    private void ShowMainMenu()
    {
        RestoreCraftButtonParent();
        _currentScreen = ScreenState.MainMenu;
        SetGameplayPaused(false);
        SetScreen(mainMenuScreen);
        ResetMainMenuInteraction();
        SetGameObjectActive(continueButton == null ? null : continueButton.gameObject, _hasStartedSession);
        UpdateCraftButtonState();
        UpdateEnergyBadgePulse();
    }

    private void ResetMainMenuInteraction()
    {
        if (_mainMenuChoices != null)
        {
            foreach (ElectrobastionMenuButtonVisual choice in _mainMenuChoices)
            {
                choice?.ResetInteractionState();
            }
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void ShowGame()
    {
        RestoreCraftButtonParent();
        _currentScreen = ScreenState.Game;
        SetGameplayPaused(false);
        SetScreen(gameScreen);
        UpdateHud();
        RebuildPerkViews();
        UpdateCraftButtonState();
        UpdateEnergyBadgePulse();
    }

    private void ShowPause()
    {
        if (!_hasStartedSession)
        {
            ShowMainMenu();
            return;
        }

        RestoreCraftButtonParent();
        _currentScreen = ScreenState.Pause;
        SetGameplayPaused(true);
        SetOverlay(gameScreen, pauseScreen);
        UpdateCraftButtonState();
        UpdateEnergyBadgePulse();
    }

    private void ShowCraft()
    {
        if (!_hasStartedSession)
        {
            return;
        }

        if (!CanOpenCraftFromHud())
        {
            ShowToast(GetHudCraftBlockReason());
            UpdateCraftButtonState();
            return;
        }

        bool craftScreenWasActive = craftScreen != null && craftScreen.activeInHierarchy;
        StopCraftSlideRoutine();
        _currentScreen = ScreenState.Craft;
        SetOverlay(gameScreen, craftScreen);
        SetGameplayPaused(false);
        PromoteCraftButtonForCraftScreen();

        PlayCraftOpenAnimation(craftScreenWasActive);

        TryMoveHudPerksToCraftTable();
        RebuildPerkViews();
        UpdateCraftState();
        UpdateCraftButtonState();
        UpdateEnergyBadgePulse();
    }

    private void ShowSettings(ScreenState returnScreen)
    {
        RestoreCraftButtonParent();
        _settingsReturnScreen = returnScreen;
        _currentScreen = ScreenState.Settings;
        bool mainMenuMode = returnScreen == ScreenState.MainMenu;
        SetGameplayPaused(!mainMenuMode);
        SetOverlay(mainMenuMode ? mainMenuScreen : gameScreen, settingsScreen);
        SetGameObjectActive(settingsBackButton == null ? null : settingsBackButton.gameObject, !mainMenuMode);
        ApplySettingsBackdrop(returnScreen);
        ApplySettingsLayout(mainMenuMode);
        UpdateEnergyBadgePulse();
        UpdateCraftButtonState();
    }

    private void ShowNextWave()
    {
        RestoreCraftButtonParent();
        _currentScreen = ScreenState.NextWave;
        SetOverlay(gameScreen, nextWaveScreen);
        ShowToast("Волна завершена.");
    }

    private void ShowEndGame()
    {
        RestoreCraftButtonParent();
        ElectrobastionRoundController.StopActiveRoundAndClearEnemies();
        _currentScreen = ScreenState.EndGame;
        if (endStatsLabel != null)
        {
            endStatsLabel.text = $"Волн пройдено: {Mathf.Max(0, _wave - 1)}";
        }

        SetScreen(endGameScreen);
    }

    private void ShowExitConfirm(ScreenState returnScreen)
    {
        RestoreCraftButtonParent();
        _exitReturnScreen = returnScreen;
        _currentScreen = ScreenState.ExitConfirm;
        SetGameplayPaused(returnScreen == ScreenState.Pause);
        SetOverlay(returnScreen == ScreenState.Pause ? gameScreen : mainMenuScreen, exitConfirmScreen);
    }

    private static void SetGameplayPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;
    }

    private void ShowScreen(ScreenState screen)
    {
        switch (screen)
        {
            case ScreenState.MainMenu:
                ShowMainMenu();
                break;
            case ScreenState.Settings:
                ShowSettings(ScreenState.MainMenu);
                break;
            case ScreenState.Game:
                ShowGame();
                break;
            case ScreenState.Pause:
                ShowPause();
                break;
            case ScreenState.Craft:
                ShowCraft();
                break;
            case ScreenState.NextWave:
                ShowNextWave();
                break;
            case ScreenState.EndGame:
                ShowEndGame();
                break;
            case ScreenState.ExitConfirm:
                ShowExitConfirm(ScreenState.MainMenu);
                break;
        }
    }

    private void SetScreen(GameObject activeScreen)
    {
        HidePerkTooltip();
        ClearSettingsBackdrop();
        SetGameObjectActive(mainMenuScreen, activeScreen == mainMenuScreen);
        SetGameObjectActive(gameScreen, activeScreen == gameScreen);
        SetGameObjectActive(settingsScreen, activeScreen == settingsScreen);
        SetGameObjectActive(endGameScreen, activeScreen == endGameScreen);
        SetGameObjectActive(pauseScreen, false);
        SetGameObjectActive(craftScreen, false);
        SetGameObjectActive(nextWaveScreen, false);
        SetGameObjectActive(exitConfirmScreen, false);
        SetMenuWorldRendering(activeScreen);
        UpdateEnergyBadgePulse();
    }

    private void SetMenuWorldRendering(GameObject baseScreen)
    {
        // Settings and exit confirmation keep the same opaque menu backdrop.
        bool covered = baseScreen == mainMenuScreen && _canvas != null &&
            _canvas.renderMode == RenderMode.ScreenSpaceOverlay && mainMenuBackgroundImage != null &&
            mainMenuBackgroundImage.isActiveAndEnabled && mainMenuBackgroundImage.texture != null &&
            mainMenuBackgroundImage.color.a >= 1f;
        if (!covered)
        {
            RestoreWorldRendering();
            return;
        }
        if (worldCamera == null || _menuSuppressedCamera == worldCamera) return;

        RestoreWorldRendering();
        _menuSuppressedCamera = worldCamera;
        _menuSavedCullingMask = worldCamera.cullingMask;
        worldCamera.cullingMask = 0; // Keep Camera.main and overlay composition alive.
        if (worldCamera.TryGetComponent(out _menuSuppressedCameraData))
        {
            _menuSavedShadows = _menuSuppressedCameraData.renderShadows;
            _menuSavedPost = _menuSuppressedCameraData.renderPostProcessing;
            _menuSavedDepth = _menuSuppressedCameraData.requiresDepthOption;
            _menuSavedColor = _menuSuppressedCameraData.requiresColorOption;
            _menuSuppressedCameraData.renderShadows = false;
            _menuSuppressedCameraData.renderPostProcessing = false;
            _menuSuppressedCameraData.requiresDepthOption = CameraOverrideOption.Off;
            _menuSuppressedCameraData.requiresColorOption = CameraOverrideOption.Off;
        }
    }

    private void RestoreWorldRendering()
    {
        if (_menuSuppressedCamera != null)
        {
            _menuSuppressedCamera.cullingMask = _menuSavedCullingMask;
        }
        if (_menuSuppressedCameraData != null)
        {
            _menuSuppressedCameraData.renderShadows = _menuSavedShadows;
            _menuSuppressedCameraData.renderPostProcessing = _menuSavedPost;
            _menuSuppressedCameraData.requiresDepthOption = _menuSavedDepth;
            _menuSuppressedCameraData.requiresColorOption = _menuSavedColor;
        }
        _menuSuppressedCamera = null;
        _menuSuppressedCameraData = null;
    }

    private void SetOverlay(GameObject baseScreen, GameObject overlayScreen)
    {
        SetScreen(baseScreen);
        SetGameObjectActive(overlayScreen, true);
    }

    private void ResolveSettingsBackdropReferences()
    {
        if (_settingsBackdropReferencesResolved &&
            mainMenuBackgroundImage != null &&
            gameBackgroundImage != null &&
            settingsBackgroundImage != null &&
            settingsDimImage != null)
        {
            return;
        }

        if (mainMenuBackgroundImage == null)
        {
            mainMenuBackgroundImage = FindChildComponent<RawImage>(mainMenuScreen, "Background");
        }

        if (gameBackgroundImage == null)
        {
            gameBackgroundImage = FindChildComponent<RawImage>(gameScreen, "Background");
        }

        if (settingsBackgroundImage == null)
        {
            settingsBackgroundImage = FindChildComponent<RawImage>(settingsScreen, "Background");
        }

        if (settingsDimImage == null)
        {
            settingsDimImage = FindChildComponent<Image>(settingsScreen, "Dim");
        }

        _settingsBackdropReferencesResolved = true;
    }

    private static T FindChildComponent<T>(GameObject root, string childName) where T : Component
    {
        if (root == null)
        {
            return null;
        }

        T[] components = root.GetComponentsInChildren<T>(true);
        foreach (T component in components)
        {
            if (component != null && component.name == childName)
            {
                return component;
            }
        }

        return null;
    }

    private static Transform FindChildTransform(GameObject root, string childName)
    {
        if (root == null)
        {
            return null;
        }

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in transforms)
        {
            if (child != null && child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    private void ResolveTowerDurabilityReferences()
    {
        if (towerDurabilityFill != null && towerDurabilityFillImage == null)
        {
            towerDurabilityFillImage = towerDurabilityFill.GetComponent<Image>();
        }

        if (towerDurabilityLabel == null)
        {
            towerDurabilityLabel = FindChildComponent<Text>(gameScreen, "Health Points");
        }

        RectTransform healthBarRoot = GetTowerDurabilityRoot();
        if (towerDurabilityLabel == null && healthBarRoot != null)
        {
            _towerDurabilityLabelCreatedAtRuntime = true;
            towerDurabilityLabel = CreateText(
                healthBarRoot,
                "Health Points",
                string.Empty,
                48,
                TextAnchor.MiddleLeft,
                Color.white);
        }

        if (towerDurabilityLabel != null)
        {
            if (_towerDurabilityLabelCreatedAtRuntime)
            {
                ConfigureTowerDurabilityLabel(towerDurabilityLabel);
            }
            else
            {
                ConfigureExistingTowerDurabilityLabel(towerDurabilityLabel);
            }

            EnableTextBestFit(towerDurabilityLabel, 26, 36, true);
        }

        if (healthBarRoot != null)
        {
            SetGameObjectActive(FindChildTransform(healthBarRoot.gameObject, "Plus")?.gameObject, false);
            SetGameObjectActive(FindChildTransform(healthBarRoot.gameObject, "Max")?.gameObject, false);
        }
    }

    private RectTransform GetTowerDurabilityRoot()
    {
        if (towerDurabilityFill == null)
        {
            return null;
        }

        Transform parent = towerDurabilityFill.parent;
        if (parent != null && parent.parent is RectTransform root)
        {
            return root;
        }

        return parent as RectTransform;
    }

    private void ConfigureTowerDurabilityLabel(Text label)
    {
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(0f, 0.5f);
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = new Vector2(539f, -3f);
        labelRect.sizeDelta = new Vector2(260f, 72f);

        label.font = _font;
        label.fontSize = 48;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = Color.white;
        ConfigureExistingTowerDurabilityLabel(label);
    }

    private static void ConfigureExistingTowerDurabilityLabel(Text label)
    {
        if (label == null)
        {
            return;
        }

        label.raycastTarget = false;
        label.supportRichText = true;
        label.lineSpacing = 1f;
    }

    private void ApplySettingsBackdrop(ScreenState returnScreen)
    {
        ResolveSettingsBackdropReferences();

        bool openedFromMainMenu = returnScreen == ScreenState.MainMenu;
        if (settingsBackgroundImage != null)
        {
            settingsBackgroundImage.raycastTarget = false;
            SetGameObjectActive(settingsBackgroundImage.gameObject, false);
        }

        if (openedFromMainMenu)
        {
            ApplyBlurredBackdrop(mainMenuBackgroundImage);
        }
        else if (gameBackgroundImage != null)
        {
            ApplyBlurredBackdrop(gameBackgroundImage);
        }
        else
        {
            ApplyCapturedGameBackdrop();
        }

        if (settingsDimImage != null)
        {
            // Only the pause overlay should block input to the underlying HUD.
            settingsDimImage.raycastTarget = !openedFromMainMenu;
            SetGameObjectActive(settingsDimImage.gameObject, !openedFromMainMenu);
        }
    }

    private void ApplyBlurredBackdrop(RawImage backdrop, Texture overrideTexture = null)
    {
        if (backdrop == null)
        {
            return;
        }

        foreach (BackdropVisualCache cache in _settingsBackdropVisualCache)
        {
            if (cache.Image == backdrop)
            {
                return;
            }
        }

        Material originalMaterial = backdrop.material == backdrop.defaultMaterial ? null : backdrop.material;
        _settingsBackdropVisualCache.Add(new BackdropVisualCache(backdrop, originalMaterial, backdrop.color, backdrop.texture));

        Material blurMaterial = GetSettingsBackdropMaterial();
        if (blurMaterial != null)
        {
            backdrop.material = blurMaterial;
        }

        if (overrideTexture != null)
        {
            backdrop.texture = overrideTexture;
        }

        backdrop.color = settingsBackdropTint;
    }

    private void ApplyCapturedGameBackdrop()
    {
        if (settingsBackgroundImage == null)
        {
            return;
        }

        Texture2D capturedTexture = CaptureGameBackdropTexture();
        if (capturedTexture == null)
        {
            return;
        }

        DestroySettingsGameBackdropTexture();
        _settingsGameBackdropTexture = capturedTexture;
        ApplyBlurredBackdrop(settingsBackgroundImage, _settingsGameBackdropTexture);
        SetGameObjectActive(settingsBackgroundImage.gameObject, true);
    }

    private Texture2D CaptureGameBackdropTexture()
    {
        Camera camera = worldCamera != null ? worldCamera : Camera.main;
        if (camera == null)
        {
            return CaptureScreenBackdropTexture();
        }

        int width = Mathf.Clamp(Screen.width / 4, 320, 960);
        int height = Mathf.Clamp(Screen.height / 4, 180, 540);
        if (Screen.width <= 0 || Screen.height <= 0)
        {
            width = 480;
            height = 270;
        }

        RenderTexture renderTexture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousActive = RenderTexture.active;
        RenderTexture previousTarget = camera.targetTexture;

        try
        {
            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();

            Texture2D snapshot = new(width, height, TextureFormat.RGB24, false);
            snapshot.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            snapshot.Apply(false, false);
            return snapshot;
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(renderTexture);
        }
    }

    private static Texture2D CaptureScreenBackdropTexture()
    {
        try
        {
            return ScreenCapture.CaptureScreenshotAsTexture();
        }
        catch
        {
            return null;
        }
    }

    private Material GetSettingsBackdropMaterial()
    {
        if (_settingsBackdropRuntimeMaterial != null)
        {
            _settingsBackdropRuntimeMaterial.SetFloat("_BlurSize", settingsBackdropBlurSize);
            return _settingsBackdropRuntimeMaterial;
        }

        Material sourceMaterial = settingsBackdropBlurMaterial;
        if (sourceMaterial != null)
        {
            _settingsBackdropRuntimeMaterial = new Material(sourceMaterial);
        }
        else
        {
            Shader blurShader = Shader.Find("Hidden/Electrobastion/UIBackgroundBlur");
            if (blurShader != null)
            {
                _settingsBackdropRuntimeMaterial = new Material(blurShader);
            }
        }

        if (_settingsBackdropRuntimeMaterial != null)
        {
            _settingsBackdropRuntimeMaterial.hideFlags = HideFlags.DontSave;
            _settingsBackdropRuntimeMaterial.SetFloat("_BlurSize", settingsBackdropBlurSize);
        }

        return _settingsBackdropRuntimeMaterial;
    }

    private void ClearSettingsBackdrop()
    {
        if (_settingsBackdropVisualCache.Count > 0)
        {
            foreach (BackdropVisualCache cache in _settingsBackdropVisualCache)
            {
                if (cache.Image == null)
                {
                    continue;
                }

                cache.Image.material = cache.Material;
                cache.Image.color = cache.Color;
                cache.Image.texture = cache.Texture;
            }

            _settingsBackdropVisualCache.Clear();
        }

        DestroySettingsGameBackdropTexture();
        ResolveSettingsBackdropReferences();
        SetGameObjectActive(settingsBackgroundImage == null ? null : settingsBackgroundImage.gameObject, true);
        SetGameObjectActive(settingsDimImage == null ? null : settingsDimImage.gameObject, true);
    }

    private void DestroySettingsGameBackdropTexture()
    {
        if (_settingsGameBackdropTexture == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(_settingsGameBackdropTexture);
        }
        else
        {
            DestroyImmediate(_settingsGameBackdropTexture);
        }

        _settingsGameBackdropTexture = null;
    }

    private static void SetGameObjectActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
        {
            target.SetActive(active);
        }
    }

    private void UpdateWaveHud()
    {
        if (waveLabel == null) return;

        bool waveChanged = _hudWave != _wave;
        if (waveChanged)
        {
            _hudWave = _wave;
            waveLabel.text = _wave.ToString("00");
        }

        if (_waveWordRect == null) return;

        float width = waveLabel.rectTransform.rect.width;
        Font font = waveLabel.font;
        if (waveChanged || width != _hudWaveLayoutWidth || font != _hudWaveLayoutFont)
        {
            _hudWaveLayoutWidth = width;
            _hudWaveLayoutFont = font;
            float numberWidth = Mathf.Min(waveLabel.preferredWidth, width);
            _waveWordRect.anchoredPosition = new Vector2(-55f - numberWidth, -41f);
        }
    }

    private void UpdateHud()
    {
        UpdateWaveHud();

        if (energyLabel != null && _hudEnergy != _energy)
        {
            _hudEnergy = _energy;
            energyLabel.text = _energy.ToString();
            energyLabel.color = Color.white;
        }

        UpdateEnergyBadgeIcon();

        if (towerDurabilityFill != null)
        {
            float normalizedDurability = _towerDurability / 100f;
            towerDurabilityFill.anchorMax = new Vector2(normalizedDurability, 1f);
        }

        if (towerDurabilityFillImage != null)
        {
            towerDurabilityFillImage.color = _towerDurability <= towerCriticalDurabilityThreshold
                ? towerDurabilityCriticalFillColor
                : towerDurabilityFillColor;
        }

        if (towerDurabilityLabel != null)
        {
            int currentDurability = Mathf.CeilToInt(_towerDurability);
            if (_hudDurability != currentDurability)
            {
                _hudDurability = currentDurability;
                towerDurabilityLabel.text = $"<b>+</b> {currentDurability}<size=17>/100</size>";
            }
        }

    }

    private void RebuildPerkViews()
    {
        ClearChildren(inventoryContent);
        foreach (PerkItem item in _inventory)
        {
            CreateCardVisual(inventoryContent, item.InstanceId, ElectrobastionPerkSource.Inventory, -1, false);
        }

        for (int i = 0; i < hudSlots.Length; i++)
        {
            ClearChildren(hudSlots[i]);
            if (_hudPerks[i] != null)
            {
                CreateCardVisual(hudSlots[i], _hudPerks[i].InstanceId, ElectrobastionPerkSource.Hud, i, true);
            }
        }

        for (int i = 0; i < craftSlots.Length; i++)
        {
            ClearChildren(craftSlots[i]);

            if (i < _craftInputs.Length && _craftInputs[i] != null)
            {
                CreateCardVisual(craftSlots[i], _craftInputs[i].InstanceId, ElectrobastionPerkSource.Craft, i, true);
            }
        }

        UpdateCraftButtonState();
    }

    private static void ClearChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private void UpdateCraftState()
    {
        UpdateCraftStateCore();
        UpdateEnergyBadgePulse();
    }

    private void UpdateCraftStateCore()
    {
        _itemsById.Remove(PreviewPerkInstanceId);
        ClearChildren(craftResultSlot);
        SetCraftResultSlotDim(true);

        if (!_craftEnergyPlaced)
        {
            ClearChildren(craftEnergySlot);
        }

        bool hasTwoPerks = _craftInputs[0] != null && _craftInputs[1] != null;
        bool sameType = hasTwoPerks && _craftInputs[0].Id == _craftInputs[1].Id;

        if (createCraftButton != null)
        {
            SetButtonText(createCraftButton, "КРАФТ");
            createCraftButton.interactable = false;
        }

        if (craftEnergyLabel != null)
        {
            craftEnergyLabel.text = "0";
        }

        if (!hasTwoPerks)
        {
            _currentCraftCost = 0;
            _craftEnergyPlaced = false;
            ClearChildren(craftEnergySlot);
            SetCraftStatus("Нужны два перка одного типа.");
            UpdateCraftButtonState();
            return;
        }

        if (!sameType)
        {
            _currentCraftCost = 0;
            _craftEnergyPlaced = false;
            ClearChildren(craftEnergySlot);
            SetCraftStatus("Нужны два перка одного типа.");
            UpdateCraftButtonState();
            return;
        }

        _currentCraftCost = GetCraftCost(_craftInputs[0], _craftInputs[1]);

        if (craftEnergyLabel != null)
        {
            craftEnergyLabel.text = _currentCraftCost.ToString();
        }

        if (_energy < _currentCraftCost)
        {
            _craftEnergyPlaced = false;
            ClearChildren(craftEnergySlot);
            SetCraftStatus($"В запасе: {_energy} · Не хватает {_currentCraftCost - _energy}");
            UpdateCraftButtonState();
            return;
        }

        if (!_craftEnergyPlaced)
        {
            SetCraftStatus("Перетащи энергию из счётчика");
            UpdateCraftButtonState();
            return;
        }

        CreateCraftEnergyVisual();
        SetCraftResultSlotDim(false);
        PerkItem previewResult = CreateUpgradedPerk(PreviewPerkInstanceId);
        _itemsById[previewResult.InstanceId] = previewResult;
        CreateCardVisual(craftResultSlot, previewResult.InstanceId, ElectrobastionPerkSource.Inventory, -1, true);

        if (createCraftButton != null)
        {
            createCraftButton.interactable = true;
        }

        SetCraftStatus("Нажми „Крафт“ справа");
        UpdateCraftButtonState();
    }

    private void SetCraftStatus(string message)
    {
        if (craftStatusLabel == null)
        {
            return;
        }

        craftStatusLabel.text = message;
        if (message.IndexOf("Не хватает", System.StringComparison.Ordinal) >= 0 ||
            message.IndexOf("Недостаточно", System.StringComparison.Ordinal) >= 0 ||
            message.IndexOf("Нужны", System.StringComparison.Ordinal) >= 0 ||
            message.IndexOf("Помести", System.StringComparison.Ordinal) >= 0)
        {
            craftStatusLabel.color = new Color(1f, 0.706f, 0.412f, 1f);
        }
        else if (message.IndexOf("готов", System.StringComparison.Ordinal) >= 0 ||
                 message.IndexOf("Нажми", System.StringComparison.Ordinal) >= 0)
        {
            craftStatusLabel.color = new Color(0.584f, 0.957f, 0.812f, 1f);
        }
        else
        {
            craftStatusLabel.color = new Color(0.835f, 0.965f, 1f, 1f);
        }
    }

    private void CreateCraftedPerk()
    {
        if (_craftInputs[0] == null || _craftInputs[1] == null)
        {
            ShowToast("Нет перков для крафта.");
            UpdateCraftState();
            return;
        }

        if (_craftInputs[0].Id != _craftInputs[1].Id)
        {
            ShowToast("Нужны два одинаковых перка.");
            UpdateCraftState();
            return;
        }


        if (!_craftEnergyPlaced)
        {
            ShowToast("Сначала помести энергию.");
            UpdateCraftState();
            return;
        }

        int cost = GetCraftCost(_craftInputs[0], _craftInputs[1]);

        if (_energy < cost)
        {
            ShowToast("Недостаточно энергии.");
            _craftEnergyPlaced = false;
            UpdateCraftState();
            return;
        }

        PerkItem firstInput = _craftInputs[0];
        PerkItem secondInput = _craftInputs[1];
        PerkItem result = CreateUpgradedPerk(_nextPerkInstanceId++);
        _itemsById[result.InstanceId] = result;

        _craftInputs[0] = null;
        _craftInputs[1] = null;
        _craftEnergyPlaced = false;
        _currentCraftCost = 0;
        _energy -= cost;

        _itemsById.Remove(firstInput.InstanceId);
        _itemsById.Remove(secondInput.InstanceId);

        if (_hudPerks.Length > 0)
        {
            if (_hudPerks[0] != null && _hudPerks[0] != firstInput && _hudPerks[0] != secondInput)
            {
                _inventory.Add(_hudPerks[0]);
            }

            _hudPerks[0] = result;
        }
        else
        {
            _inventory.Add(result);
        }

        UpdateHud();
        RebuildPerkViews();
        UpdateCraftState();
        ShowGame();
        ShowToast("Перк улучшен.");
    }

    private PerkItem CreateUpgradedPerk(int instanceId)
    {
        PerkItem source = _craftInputs[0];
        int tier = Mathf.Max(_craftInputs[0].Tier, _craftInputs[1].Tier) + 1;
        return new PerkItem(instanceId, source.Id, source.Name, tier);
    }

    private int FirstFreeHudSlot()
    {
        for (int i = 0; i < _hudPerks.Length; i++)
        {
            if (_hudPerks[i] == null)
            {
                return i;
            }
        }

        return 0;
    }

    private int FindSlot(IReadOnlyList<RectTransform> slots, Vector2 screenPosition)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && RectTransformUtility.RectangleContainsScreenPoint(slots[i], screenPosition, null))
            {
                return i;
            }
        }

        return -1;
    }

    private bool DropPerkToRightSideOfScene(PerkItem item)
    {
        if (item == null)
        {
            return false;
        }

        GameObject prefab = GetWorldPrefabForPerk(item.Id);
        if (prefab == null)
        {
            // Fallback so the perk is not lost if prefab is missing.
            if (!_inventory.Contains(item))
            {
                _inventory.Add(item);
            }

            ShowToast("Для заменённого перка не назначен 3D prefab.");
            return false;
        }

        Vector2 rightPanelScreenPosition = new Vector2(
            Screen.width - 300f,
            Screen.height * 0.5f);

        Vector3 spawnPosition = GetWorldDropPosition(rightPanelScreenPosition);

        GameObject spawned = SpawnGroundedPerk(prefab, spawnPosition, item);
        ConfigureSpawnedPerkPickup(spawned, item);

        return true;
    }

    private bool MoveToHudSlot(PerkItem item, ElectrobastionPerkSource source, int sourceIndex, int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= _hudPerks.Length)
        {
            return false;
        }

        if (source == ElectrobastionPerkSource.Craft)
        {
            return false;
        }

        // HUD slot -> HUD slot
        // If both slots are full, swap them.
        // If target slot is empty, just move there.
        if (source == ElectrobastionPerkSource.Hud)
        {
            if (sourceIndex < 0 || sourceIndex >= _hudPerks.Length)
            {
                return false;
            }

            if (sourceIndex == targetIndex)
            {
                return false;
            }

            PerkItem targetItem = _hudPerks[targetIndex];

            _hudPerks[targetIndex] = item;
            _hudPerks[sourceIndex] = targetItem;

            ShowToast(targetItem != null ? "Перки поменяны местами." : "Перк перемещён в другой слот.");
            return true;
        }

        // Inventory / Craft -> HUD slot
        // If target slot is full, drop the equipped perk into the world near the right panel.
        PerkItem replaced = _hudPerks[targetIndex];

        RemoveFromSource(item, source, sourceIndex);
        _hudPerks[targetIndex] = item;

        if (replaced != null)
        {
            DropPerkToRightSideOfScene(replaced);
            _itemsById.Remove(replaced.InstanceId);
            ShowToast("Старый перк выпал на поле.");
        }
        else
        {
            ShowToast("Перк добавлен в HUD.");
        }

        return true;
    }

    private bool MoveToCraftSlot(PerkItem item, ElectrobastionPerkSource source, int sourceIndex, int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= _craftInputs.Length)
        {
            return false;
        }

        if (source == ElectrobastionPerkSource.Craft)
        {
            return false;
        }

        PerkItem replaced = _craftInputs[targetIndex];
        RemoveFromSource(item, source, sourceIndex);

        if (replaced != null)
        {
            _inventory.Add(replaced);
        }

        _craftInputs[targetIndex] = item;
        _craftEnergyPlaced = false;
        _currentCraftCost = 0;
        ClearChildren(craftEnergySlot);
        ShowToast("Перк помещён в слот крафта.");
        return true;
    }

    private bool MoveToInventory(PerkItem item, ElectrobastionPerkSource source, int sourceIndex)
    {
        if (source == ElectrobastionPerkSource.Craft)
        {
            return false;
        }

        RemoveFromSource(item, source, sourceIndex);
        if (!_inventory.Contains(item))
        {
            _inventory.Add(item);
        }

        ShowToast("Перк возвращён в список.");
        return true;
    }

    private void RemoveFromSource(PerkItem item, ElectrobastionPerkSource source, int sourceIndex)
    {
        switch (source)
        {
            case ElectrobastionPerkSource.Inventory:
                _inventory.Remove(item);
                break;
            case ElectrobastionPerkSource.Hud:
                if (sourceIndex >= 0 && sourceIndex < _hudPerks.Length && _hudPerks[sourceIndex] == item)
                {
                    _hudPerks[sourceIndex] = null;
                }
                break;
            case ElectrobastionPerkSource.Craft:
                if (sourceIndex >= 0 && sourceIndex < _craftInputs.Length && _craftInputs[sourceIndex] == item)
                {
                    _craftInputs[sourceIndex] = null;
                }
                break;
        }
    }
    private bool TryDropHudPerkToScene(PerkItem item, int sourceIndex, Vector2 screenPosition)
    {
        if (item == null || sourceIndex < 0 || sourceIndex >= _hudPerks.Length)
        {
            return false;
        }

        GameObject prefab = GetWorldPrefabForPerk(item.Id);
        if (prefab == null)
        {
            ShowToast("Для этого перка не назначен 3D prefab.");
            return false;
        }

        Vector3 spawnPosition = GetWorldDropPosition(screenPosition);

        GameObject spawned = SpawnGroundedPerk(prefab, spawnPosition, item);
        ConfigureSpawnedPerkPickup(spawned, item);

        _hudPerks[sourceIndex] = null;
        _itemsById.Remove(item.InstanceId);

        ShowToast("Перк возвращён на поле.");
        return true;
    }

    private Vector3 GetWorldDropPosition(Vector2 screenPosition)
    {
        Transform ground = GameObject.Find("Ground")?.transform;
        Vector3 floorOrigin = ground != null ? ground.position : Vector3.zero;

        // Intersect the arena floor plane, not whatever collider sits under the cursor.
        // A raycast against the turret or another cube previously placed a perk in mid-air.
        Camera camera = worldCamera != null ? worldCamera : Camera.main;
        if (camera != null)
        {
            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane floor = new(Vector3.up, floorOrigin);
            if (floor.Raycast(ray, out float distance) && distance >= 0f && distance <= 1000f)
            {
                Vector3 point = ray.GetPoint(distance);
                point.y = floorOrigin.y + perkSpawnHeightAboveGround;
                return ClampToArena(point, floorOrigin);
            }

            Vector3 flatForward = camera.transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude > 0.001f)
            {
                flatForward.Normalize();
                Vector3 fallback = floorOrigin + flatForward * fallbackPerkSpawnDistance;
                fallback.y = floorOrigin.y + perkSpawnHeightAboveGround;
                return ClampToArena(fallback, floorOrigin);
            }
        }

        return floorOrigin + Vector3.up * perkSpawnHeightAboveGround;
    }

    private static Vector3 ClampToArena(Vector3 point, Vector3 floorOrigin)
    {
        const float arenaDropRadius = 17f;
        Vector3 offset = point - floorOrigin;
        float heightAboveFloor = offset.y;
        offset.y = 0f;
        if (offset.sqrMagnitude > arenaDropRadius * arenaDropRadius)
        {
            offset = offset.normalized * arenaDropRadius;
            point = floorOrigin + offset;
            point.y = floorOrigin.y + heightAboveFloor;
        }

        return point;
    }

    private static GameObject SpawnGroundedPerk(GameObject prefab, Vector3 groundPosition, PerkItem item)
    {
        GameObject spawned = Instantiate(prefab, groundPosition, Quaternion.identity);
        spawned.name = $"{item.DisplayName} World";
        // Perk cubes rest where they are placed. They are clickable through their collider,
        // not simulated bodies; tumbling and bouncing made them clip through the floor.
        Rigidbody rb = spawned.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Destroy(rb);
        }

        if (spawned.GetComponent<Collider>() == null)
        {
            spawned.AddComponent<BoxCollider>();
        }

        return spawned;
    }

    private GameObject GetWorldPrefabForPerk(string id)
    {
        return id switch
        {
            "perk1" => perk1WorldPrefab,
            "perk2" => perk2WorldPrefab,
            _ => null
        };
    }

    private RectTransform GetDragTemplateForPerk(string id)
    {
        return id switch
        {
            "perk1" => perk1DragTemplate,
            "perk2" => perk2DragTemplate,
            _ => null
        };
    }

    private void ConfigureSpawnedPerkPickup(GameObject spawned, PerkItem item)
    {
        if (spawned == null || item == null)
        {
            return;
        }

        ElectrobastionPerkPickup pickup = spawned.GetComponent<ElectrobastionPerkPickup>();
        if (pickup == null)
        {
            pickup = spawned.AddComponent<ElectrobastionPerkPickup>();
        }

        pickup.worldCamera = worldCamera != null ? worldCamera : Camera.main;
        pickup.uiController = this;
        pickup.uiDragTemplate = GetDragTemplateForPerk(item.Id);
        pickup.perkId = item.Id;
        pickup.perkDisplayName = item.Name;
        pickup.perkTier = item.Tier;
    }
    private Texture2D GetPerkTexture(string id)
    {
        return id switch
        {
            "perk1" => perk1Texture,
            "perk2" => perk2Texture,
            _ => null
        };
    }

    private static Color GetPerkColor(string id)
    {
        return id switch
        {
            "perk1" => Color.white,
            "perk2" => Color.white,
            _ => new Color(0.8f, 0.8f, 0.8f)
        };
    }

    private Text CreateText(Transform parent, string name, string value, int size, TextAnchor anchor, Color color)
    {
        GameObject textObject = new(name);
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.font = _font;
        text.text = value;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private void ShowToast(string message)
    {
        ShowToast(message, 2.4f);
    }

    private void ShowToast(string message, float duration)
    {
        if (toastLabel == null)
        {
            return;
        }

        toastLabel.text = message;
        SetTextVisible(toastLabel, true);
        _toastHideAt = Time.unscaledTime + Mathf.Max(0.1f, duration);
    }

    private static void SetTextVisible(Text text, bool visible)
    {
        if (text != null)
        {
            GameObject target = text.transform.parent == null ? text.gameObject : text.transform.parent.gameObject;
            target.SetActive(visible);
        }
    }

    private void SetPrototypeActionsVisible(bool visible)
    {
        SetGameObjectActive(completeWaveButton == null ? null : completeWaveButton.gameObject, visible);
        SetGameObjectActive(damageTowerButton == null ? null : damageTowerButton.gameObject, visible);
    }

    private void HandleBackAction()
    {
        switch (_currentScreen)
        {
            case ScreenState.Game:
                ShowPause();
                break;
            case ScreenState.Pause:
            case ScreenState.NextWave:
                ShowGame();
                break;
            case ScreenState.Craft:
                CloseCraftTable();
                break;
            case ScreenState.Settings:
                ShowScreen(_settingsReturnScreen);
                break;
            case ScreenState.ExitConfirm:
                ShowScreen(_exitReturnScreen);
                break;
            case ScreenState.EndGame:
                ShowMainMenu();
                break;
        }
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

public sealed class ElectrobastionCraftButtonHoverHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private ElectrobastionCanvasUIController _controller;

    public void Initialize(ElectrobastionCanvasUIController controller)
    {
        _controller = controller;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _controller?.HandleCraftButtonPointerEnter();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _controller?.HandleCraftButtonPointerExit();
    }

    private void OnDisable()
    {
        _controller?.HandleCraftButtonPointerExit();
    }
}

public sealed class ElectrobastionMenuButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private const string LightningIcon = "\u26A1";
    private const string BackIcon = "\u25C0";

    private static readonly Color NormalColor = new(0.945f, 0.965f, 1f, 1f);
    private static readonly Color HoverColor = new Color32(0x7A, 0xD9, 0xFF, 0xFF);

    private Button _button;
    private Image _background;
    private Sprite _backgroundSprite;
    private Sprite _backgroundHoverSprite;
    private Text _text;
    private string _baseText;
    private bool _hasPointer;
    private bool _pressed;
    private bool _activeHighlight;
    private Image _selectionMarker;
    public bool HasPointer => _hasPointer;
    private ElectrobastionMenuButtonVisualStyle _style;

    public void Initialize(
        ElectrobastionMenuButtonVisualStyle style,
        Sprite backgroundSprite = null,
        Sprite backgroundHoverSprite = null)
    {
        _style = style;
        _backgroundSprite = backgroundSprite;
        _backgroundHoverSprite = backgroundHoverSprite;
        _button = GetComponent<Button>();
        _background = _button == null ? GetComponent<Image>() : _button.targetGraphic as Image;
        if (_background == null)
        {
            _background = GetComponent<Image>();
        }

        _text = GetComponentInChildren<Text>(true);

        if (_button != null)
        {
            _button.transition = Selectable.Transition.None;
        }

        CaptureBaseText();
        ConfigureBackgroundSprite();
        ApplyVisual();
    }

    public void SetActiveHighlight(bool active)
    {
        if (_activeHighlight == active)
        {
            return;
        }

        _activeHighlight = active;
        ApplyVisual();
    }

    public void SetSelectionMarker(Sprite sprite)
    {
        if (sprite == null || _text == null)
        {
            return;
        }

        if (_selectionMarker == null)
        {
            Transform existing = transform.Find("Selection Bolt");
            _selectionMarker = existing != null ? existing.GetComponent<Image>() : null;
        }

        if (_selectionMarker == null)
        {
            _selectionMarker = new GameObject("Selection Bolt", typeof(Image)).GetComponent<Image>();
            RectTransform marker = _selectionMarker.rectTransform;
            marker.SetParent(transform, false);
            marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f);
            marker.pivot = new Vector2(0f, 0.5f);
            marker.anchoredPosition = new Vector2(1f, 0f);
            marker.sizeDelta = new Vector2(28f, 43f);
            _selectionMarker.raycastTarget = false;
        }

        _selectionMarker.sprite = sprite;
        ApplyVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _hasPointer = true;
        ApplyVisual();
    }

    public void ResetInteractionState()
    {
        _hasPointer = false;
        _pressed = false;
        _activeHighlight = false;
        ApplyVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        bool leftButton = _hasPointer;
        _hasPointer = false;
        _pressed = false;
        // A mouse click can leave the button selected after the pointer leaves it.
        // Drop that selection so the visual does not stay highlighted. Keyboard
        // selection never sets _hasPointer, so it is left intact.
        if (leftButton && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        ApplyVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _pressed = true;
        ApplyVisual();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _pressed = false;
        ApplyVisual();
    }

    private void OnEnable()
    {
        ApplyVisual();
    }

    private void OnDisable()
    {
        _hasPointer = false;
        _pressed = false;
        ApplyVisual();
    }

    private void CaptureBaseText()
    {
        if (_text == null)
        {
            return;
        }

        _baseText = StripStatePrefix(_text.text);
    }

    private void ApplyVisual()
    {
        if (_text == null)
        {
            ApplyBackgroundVisual();
            return;
        }

        bool spriteHover = _style == ElectrobastionMenuButtonVisualStyle.Framed && _backgroundSprite != null;
        bool hovered = !spriteHover && (_hasPointer || _pressed);
        bool selected = _activeHighlight || (_selectionMarker == null && hovered);
        _text.color = selected ? HoverColor : NormalColor;
        _text.text = _baseText;
        if (_selectionMarker != null)
        {
            _selectionMarker.enabled = selected;
            _text.rectTransform.offsetMin = new Vector2(selected ? 39f : 0f, _text.rectTransform.offsetMin.y);
        }

        ApplyBackgroundVisual();
    }

    private static string StripStatePrefix(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string trimmed = value.TrimStart();
        if (trimmed.StartsWith(LightningIcon + " ") || trimmed.StartsWith(BackIcon + " "))
        {
            return trimmed.Substring(2).TrimStart();
        }

        if (trimmed.StartsWith(LightningIcon) || trimmed.StartsWith(BackIcon))
        {
            return trimmed.Substring(1).TrimStart();
        }

        return value;
    }

    private void ConfigureBackgroundSprite()
    {
        if (_background == null || _backgroundSprite == null)
        {
            return;
        }

        _background.sprite = _backgroundSprite;
        _background.type = Image.Type.Simple;
        _background.preserveAspect = false;
        _background.color = Color.white;
    }

    private void ApplyBackgroundVisual()
    {
        if (_background == null || _backgroundSprite == null)
        {
            return;
        }

        bool hover = _hasPointer || _pressed;
        _background.sprite = hover && _backgroundHoverSprite != null ? _backgroundHoverSprite : _backgroundSprite;
        _background.color = hover && _backgroundHoverSprite == null ? HoverColor : Color.white;
    }
}

public sealed class ElectrobastionCanvasPerkDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private ElectrobastionCanvasUIController _controller;
    private Canvas _canvas;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Transform _originalParent;
    private int _itemInstanceId;
    private int _sourceIndex;
    private bool _dragging;
    private ElectrobastionPerkSource _source;

    public void Initialize(ElectrobastionCanvasUIController controller, Canvas canvas, int itemInstanceId, ElectrobastionPerkSource source, int sourceIndex)
    {
        _controller = controller;
        _canvas = canvas;
        _itemInstanceId = itemInstanceId;
        _source = source;
        _sourceIndex = sourceIndex;
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_dragging && _itemInstanceId != 0 && _source != ElectrobastionPerkSource.Craft)
        {
            _controller.HandlePerkClicked(_itemInstanceId, _source, _sourceIndex);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_itemInstanceId == 0 || _source == ElectrobastionPerkSource.Craft)
        {
            return;
        }

        _dragging = true;
        _controller.HidePerkTooltip();
        _controller.BeginBastionShootBlock();
        _originalParent = transform.parent;
        transform.SetParent(_canvas.transform, true);
        if (_canvasGroup != null)
        {
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.alpha = 0.92f;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging)
        {
            return;
        }

        float scaleFactor = _canvas == null ? 1f : _canvas.scaleFactor;
        _rectTransform.anchoredPosition += eventData.delta / Mathf.Max(0.01f, scaleFactor);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_dragging)
        {
            return;
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.alpha = 1f;
        }

        transform.SetParent(_originalParent, false);
        _controller.HandlePerkDropped(_itemInstanceId, _source, _sourceIndex, eventData.position);
        _dragging = false;
        _controller.EndBastionShootBlock();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _controller.ShowPerkTooltip(_itemInstanceId, _rectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _controller.HidePerkTooltip();
    }



}
