using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>
    /// Every UI element the presenters touch. Serializable so a generated UI prefab can carry the references
    /// (see <see cref="UiLayout"/>); runtime-only helpers are marked NonSerialized and rebuilt on bind.
    /// </summary>
    [System.Serializable]
    public sealed class UiView
    {
        /// <summary>Canvas of the scene half bound most recently.</summary>
        public GameObject Root;
        public GameObject IntroScreen;
        public GameObject MainMenuScreen;
        public GameObject DifficultyScreen;
        public GameObject SessionScreen;
        public GameObject ResultScreen;
        public GameObject CatalogScreen;
        public GameObject SettingsScreen;
        public RawImage IntroVideoImage;
        public TMP_Text IntroSkipHint;
        public Button StartButton;
        public Button CatalogButton;
        public Button SettingsButton;
        public QuadrantMenu MainMenu;
        public Button DifficultyBackButton;
        public Button DifficultyStartButton;
        public Button[] DifficultyRows;
        public Image[] DifficultyRowBorders;
        public Image[] DifficultyRowFills;
        public Image[] DifficultyRowTags;
        public TMP_Text[] DifficultyRowNames;
        public Image DifficultyHeader;
        public TMP_Text DifficultyHeaderTitle;
        public TMP_Text DifficultyHeaderInfo;
        public TMP_Text DifficultyDetailText;
        public Image HealthFill;
        [System.NonSerialized] public MaskedFillBar HealthBar;
        public RectTransform HealthBarMask;
        public TMP_Text HealthText;
        public TMP_Text TimerText;
        public TMP_Text PhaseText;
        public TMP_Text InstructionText;
        public TMP_Text InstructionKeyText;
        public GameObject InstructionOverlay;
        public GameObject PauseOverlay;
        public Button PauseResumeButton;
        public Button PauseMenuButton;
        public GameObject[] SlotCovers;
        public RectTransform[] SlotAreas;
        public Image[] SlotPanels;
        public SlotPanelFlash[] SlotFlashes;
        public Color[] SlotBaseColors;
        public TMP_Text[] SlotTitles;
        public Image ResultBand;
        public TMP_Text ResultTitle;
        public TMP_Text ResultSummary;
        public Button RetryButton;
        public Button NewCombinationButton;
        public Button ResultMenuButton;
        public Button CatalogBackButton;
        public TMP_Text CatalogDetailText;
        public Button[] CatalogRows;
        public Image[] CatalogRowBorders;
        public Image[] CatalogRowFills;
        public Image[] CatalogRowTags;
        public TMP_Text[] CatalogRowNames;
        public Image CatalogHeader;
        // Control-group shapes: three per row (row * 3 + group) and three in the header; one is shown at a time.
        public GameObject[] CatalogRowShapes;
        public GameObject[] CatalogHeaderShapes;
        public TMP_Text CatalogHeaderTitle;
        public TMP_Text CatalogHeaderInfo;
        public RawImage CatalogVideoImage;
        public TMP_Text CatalogVideoFallback;
        public TMP_Text CombinationText;
        public TMP_Text SettingsSummary;
        public Button[] SettingsRows;
        public Image[] SettingsRowBorders;
        public Image[] SettingsRowFills;
        public Image[] SettingsRowTags;
        public TMP_Text[] SettingsRowNames;
        public GameObject[] SettingsPages;
        public Image SettingsHeader;
        public TMP_Text SettingsHeaderTitle;
        public TMP_Text SettingsHeaderInfo;
        public TMP_Text ActionKeyFeedback;
        public Button SettingsBackButton;
        public Button VolumeDownButton;
        public Button VolumeUpButton;
        public Button EffectsToggleButton;
        public TMP_Text MusicSummary;
        public Button MusicVolumeDownButton;
        public Button MusicVolumeUpButton;
        public Button FullscreenToggleButton;
        public Button ResolutionButton;
        public Button ActionRightShiftButton;
        public Button ActionSpaceButton;
        public TMP_InputField AccountCodeInput;
        public Button AccountCodeCopyButton;
        public Button AccountCodePasteButton;
        public Button AccountCodeApplyButton;
        public TMP_Text AccountCodeFeedback;
        public TMP_Text CloudAccountStatus;
        public TMP_InputField CloudEmailInput;
        public TMP_InputField CloudPasswordInput;
        public Button CloudLoginButton;
        public Button CloudLogoutButton;
        public Button CloudRememberSessionButton;
        public TMP_Text CloudAccountFeedback;
        public Button CatalogPracticeButton;
        public GameObject PracticeSetupPanel;
        public TMP_Text PracticeSetupTitle;
        public Button[] PracticeOptionButtons;
        public Button PracticeSetupBackButton;
        public GameObject PracticeScreen;
        public TMP_Text PracticeTitleText;
        public TMP_Text PracticeHealthText;
        public Image PracticeHealthFill;
        public RectTransform PracticeHealthBarMask;
        [System.NonSerialized] public MaskedFillBar PracticeHealthBar;
        public TMP_Text PracticeTimerText;
        public Image PracticeSlotPanel;
        public RectTransform PracticeArea;
        public SlotPanelFlash PracticeFlash;
        public Button PracticeQuitButton;
        public GameObject PracticeResultPanel;
        public TMP_Text PracticeResultText;
        public Button PracticeRetryButton;
        public Button PracticeResultBackButton;

        /// <summary>Copies every reference that is set in <paramref name="half"/>; fields it leaves empty keep their value.</summary>
        public void MergeFrom(UiView half)
        {
            if (half == null)
            {
                return;
            }

            foreach (System.Reflection.FieldInfo field in typeof(UiView).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                object value = field.GetValue(half);
                bool isSet = value switch
                {
                    Object unityObject => unityObject != null,
                    System.Array array => array.Length > 0,
                    null => false,
                    _ => true
                };
                if (isSet)
                {
                    field.SetValue(this, value);
                }
            }
        }
    }
}
