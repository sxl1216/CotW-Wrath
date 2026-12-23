// Spheres of Power (魔域体系) Native ServiceWindows UGUI Page + Metamagic-style Workbench Modal.
// Built by cloning native WotR UGUI prefabs (ServiceWindowMenuPCView, FeatureSelectorView,
// CharGenFeatureSelectorItemPCView, SmartItemButton, SpellbookMixerSlotPCView, SpellbookBorderEntityView)
// so every panel, parchment sheet, button, scrollbar, input box, and card matches the base game.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
using Kingmaker.UI.FullScreenUITypes;
using Kingmaker.UI.MVVM._PCView.CharGen.Phases.FeatureSelector;
using Kingmaker.UI.MVVM._PCView.ServiceWindows;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Menu;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.KnownSpells;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.Metamagic;
using Kingmaker.UI.MVVM._VM.ServiceWindows;
using Kingmaker.UI.MVVM._VM.ServiceWindows.Menu;
using Kingmaker.UnitLogic;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.VirtualListSystem;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class SpheresUI
    {
        internal const ServiceWindowsType SpheresWindowType = (ServiceWindowsType)51;

        private static GameObject holder;
        private static SpheresHotkeyBehaviour hotkeyBehaviour;
        private static Action<string> Log = _ => { };

        internal static ServiceWindowsVM ActiveServiceWindowsVM;
        internal static SpheresServicePagePCView ActivePageView;

        internal static void Install(Action<string> log)
        {
            if (log != null) Log = log;
            if (holder != null && hotkeyBehaviour != null) return;
            holder = new GameObject("CotW_SpheresUI");
            UnityEngine.Object.DontDestroyOnLoad(holder);
            holder.hideFlags = HideFlags.HideAndDontSave;
            hotkeyBehaviour = holder.AddComponent<SpheresHotkeyBehaviour>();
        }

        internal static void Open()
        {
            var vm = ActiveServiceWindowsVM;
            if (vm == null) return;
            if (vm.CurrentWindow != SpheresWindowType)
                vm.HandleOpenWindowOfType(SpheresWindowType);
            else
                ActivePageView?.Refresh();
        }

        internal static void Toggle()
        {
            var vm = ActiveServiceWindowsVM;
            if (vm == null) return;
            if (vm.CurrentWindow == SpheresWindowType)
                vm.HandleCloseAll();
            else
                vm.HandleOpenWindowOfType(SpheresWindowType);
        }

        internal static void LogInfo(string msg) => Log(msg);
        internal static void LogError(string msg) => Log(msg);
    }

    internal static class SpheresHotkeySettings
    {
        private const string FileName = "spheres-hotkey.json";
        private static readonly object Gate = new object();
        private static bool loaded;
        private static KeyCode key = KeyCode.P;
        private static bool ctrl;
        private static bool alt;
        private static bool shift;

        internal static bool IsCapturingHotkey;

        internal static readonly KeyCode[] CapturableKeys = BuildCapturableKeys();

        private static KeyCode[] BuildCapturableKeys()
        {
            var list = new List<KeyCode>();
            var seen = new HashSet<int>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                int code = (int)k;
                if (!seen.Add(code)) continue;
                if (k == KeyCode.None || k == KeyCode.Escape) continue;
                if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) continue;
                if (k >= KeyCode.JoystickButton0) continue;
                if (IsModifierKey(k)) continue;
                list.Add(k);
            }
            return list.ToArray();
        }

        internal static bool IsModifierKey(KeyCode k) =>
            k == KeyCode.LeftControl || k == KeyCode.RightControl ||
            k == KeyCode.LeftAlt || k == KeyCode.RightAlt || k == KeyCode.AltGr ||
            k == KeyCode.LeftShift || k == KeyCode.RightShift ||
            k == KeyCode.LeftCommand || k == KeyCode.RightCommand ||
            k == KeyCode.LeftWindows || k == KeyCode.RightWindows ||
            k == KeyCode.LeftApple || k == KeyCode.RightApple;

        internal static KeyCode Key { get { EnsureLoaded(); return key; } }
        internal static bool Ctrl { get { EnsureLoaded(); return ctrl; } }
        internal static bool Alt { get { EnsureLoaded(); return alt; } }
        internal static bool Shift { get { EnsureLoaded(); return shift; } }
        internal static bool IsDefault { get { EnsureLoaded(); return key == KeyCode.P && !ctrl && !alt && !shift; } }

        private static string FilePath
        {
            get
            {
                try
                {
                    var dir = Path.GetDirectoryName(typeof(SpheresHotkeySettings).Assembly.Location);
                    if (!string.IsNullOrEmpty(dir)) return Path.Combine(dir, FileName);
                }
                catch { }
                return null;
            }
        }

        private static void EnsureLoaded()
        {
            lock (Gate)
            {
                if (loaded) return;
                loaded = true;
                Load();
            }
        }

        private static void Load()
        {
            try
            {
                var path = FilePath;
                if (path == null || !File.Exists(path)) return;
                var text = File.ReadAllText(path);
                var keyMatch = Regex.Match(text, "\"key\"\\s*:\\s*\"([^\"]+)\"");
                if (keyMatch.Success && Enum.TryParse<KeyCode>(keyMatch.Groups[1].Value, true, out var parsed) &&
                    parsed != KeyCode.None && parsed != KeyCode.Escape && !IsModifierKey(parsed))
                {
                    key = parsed;
                }
                var ctrlMatch = Regex.Match(text, "\"ctrl\"\\s*:\\s*(true|false)");
                if (ctrlMatch.Success) ctrl = ctrlMatch.Groups[1].Value == "true";
                var altMatch = Regex.Match(text, "\"alt\"\\s*:\\s*(true|false)");
                if (altMatch.Success) alt = altMatch.Groups[1].Value == "true";
                var shiftMatch = Regex.Match(text, "\"shift\"\\s*:\\s*(true|false)");
                if (shiftMatch.Success) shift = shiftMatch.Groups[1].Value == "true";
            }
            catch { }
        }

        private static void Save()
        {
            try
            {
                var path = FilePath;
                if (path == null) return;
                File.WriteAllText(path,
                    "{\n" +
                    "  \"key\": \"" + key + "\",\n" +
                    "  \"ctrl\": " + (ctrl ? "true" : "false") + ",\n" +
                    "  \"alt\": " + (alt ? "true" : "false") + ",\n" +
                    "  \"shift\": " + (shift ? "true" : "false") + "\n" +
                    "}\n");
            }
            catch { }
        }

        internal static void Set(KeyCode newKey, bool newCtrl, bool newAlt, bool newShift)
        {
            lock (Gate)
            {
                loaded = true;
                key = newKey;
                ctrl = newCtrl;
                alt = newAlt;
                shift = newShift;
                Save();
            }
            SpheresSpellbookViewPatch.RefreshAllLabels();
        }

        internal static void ResetToDefault()
        {
            Set(KeyCode.P, false, false, false);
        }

        internal static bool IsTriggeredThisFrame()
        {
            EnsureLoaded();
            if (!Input.GetKeyDown(key)) return false;
            bool ctrlDown = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool altDown = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool shiftDown = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            return ctrlDown == ctrl && altDown == alt && shiftDown == shift;
        }

        internal static string FormatHotkey()
        {
            EnsureLoaded();
            var parts = new List<string>(4);
            if (ctrl) parts.Add("Ctrl");
            if (alt) parts.Add("Alt");
            if (shift) parts.Add("Shift");
            parts.Add(FormatKeyName(key));
            return string.Join("+", parts);
        }

        private static string FormatKeyName(KeyCode k)
        {
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9)
                return ((int)(k - KeyCode.Alpha0)).ToString();
            if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9)
                return "Num" + (int)(k - KeyCode.Keypad0);
            switch (k)
            {
                case KeyCode.BackQuote: return "`";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                default: return k.ToString();
            }
        }
    }

    internal sealed class SpheresHotkeyBehaviour : MonoBehaviour
    {
        private void Update()
        {
            if (SpheresHotkeySettings.IsCapturingHotkey) return;
            if (!SpheresHotkeySettings.IsTriggeredThisFrame()) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != null)
            {
                var tmpInput = selected.GetComponent<TMP_InputField>();
                if (tmpInput != null && tmpInput.isFocused) return;
                var uguiInput = selected.GetComponent<InputField>();
                if (uguiInput != null && uguiInput.isFocused) return;
            }
            SpheresUI.Toggle();
        }
    }

    // Drag-and-drop payload & handlers for the Metamagic-style customization modal
    internal sealed class SphereTalentDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        internal string Category; // "Template", "Group:<id>", "Flag:<id>"
        internal string ValueId;
        internal string DisplayTitle;
        internal Action<SphereTalentDragItem> OnQuickClick;
        internal Canvas RootCanvas;

        private GameObject dragGhost;
        private bool dragged;

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragged = true;
            if (RootCanvas == null) RootCanvas = GetComponentInParent<Canvas>();
            if (RootCanvas == null) return;

            dragGhost = new GameObject("CotW_TalentDragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            dragGhost.transform.SetParent(RootCanvas.transform, false);
            var rt = dragGhost.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(190f, 36f);
            rt.position = eventData.position;

            var img = dragGhost.GetComponent<Image>();
            img.color = new Color(0.22f, 0.16f, 0.10f, 0.94f);
            img.raycastTarget = false;

            var cg = dragGhost.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            var txtGo = new GameObject("Text", typeof(RectTransform));
            txtGo.transform.SetParent(dragGhost.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(6f, 2f);
            txtRt.offsetMax = new Vector2(-6f, -2f);
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.text = DisplayTitle ?? ValueId;
            tmp.fontSize = 13f;
            tmp.color = new Color(0.95f, 0.83f, 0.50f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
                dragGhost.transform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dragged)
            {
                dragged = false;
                return;
            }
            OnQuickClick?.Invoke(this);
        }
    }

    internal sealed class SphereTalentDropSlot : MonoBehaviour, IDropHandler, IPointerClickHandler
    {
        internal int SlotIndex;
        internal Action<int, SphereTalentDragItem> OnDropItem;
        internal Action<int> OnClickSlot;

        public void OnDrop(PointerEventData eventData)
        {
            var item = eventData?.pointerDrag?.GetComponent<SphereTalentDragItem>();
            if (item != null)
                OnDropItem?.Invoke(SlotIndex, item);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnClickSlot?.Invoke(SlotIndex);
        }
    }

    internal sealed class SphereModalSlotEntry
    {
        internal string Category;
        internal string ValueId;
        internal string Title;
        internal string Subtitle;
    }

    internal sealed class NativeUiTemplates
    {
        internal TMP_FontAsset BodyFont;            // Clean parchment-ink font (from CharInfoFeature / Spellbook / CharGen card)
        internal Material BodyFontMaterial;         // Clean SDF material without top-bar glow/outline
        internal TMP_FontAsset ButtonFont;          // Button label font
        internal Material ButtonFontMaterial;       // Button label SDF material
        internal GameObject MenuBarTemplate;        // ServiceWindowMenuPCView
        internal GameObject MenuButtonTemplate;     // ServiceWindowMenuPCView/Top/Inventory
        internal GameObject CloseButtonTemplate;    // ServiceWindowMenuPCView/Top/Close
        internal Sprite CloseButtonSprite;          // Extracted from CloseButtonTemplate
        internal GameObject SubTabButtonTemplate;   // CharInfoMenuEntityView
        internal Sprite SectionHeaderSprite;        // Native parchment ribbon banner sprite
        internal Color SectionHeaderColor = Color.white;
        internal GameObject ScrollRectTemplate;     // Native ScrollRectExtended with WotR scrollbar
        internal GameObject FramedButtonTemplate;   // InventoryPCView/Inventory/SmartItemButton/FrameImage
        internal Sprite NativeButtonSprite;         // Extracted 9-sliced button sprite (Metamagic / WriteSpell)
        internal Color NativeButtonColor = Color.white;
        internal GameObject SelectedGlowTemplate;   // InventoryPCView/.../SwitchBar/All/Selected
        internal GameObject FeatureSelectorPrefab;  // ChargenPCView/.../FeatureSelectorView
        internal GameObject FeatureCardPrefab;      // CharGenFeatureSelectorPCView.SlotPrefabs[0]
        internal GameObject SearchInputPrefab;      // FeatureSelectorView/.../FeatureSearchView
        internal GameObject HeaderH2Prefab;         // FeatureSelectorView/HeaderH2
        internal GameObject MixerSlotPrefab;        // SpellbookMetamagicSelectorPCView.m_MixerSlotView
        internal Sprite CardBgSprite;               // Extracted from CharInfoFeature / SpellbookKnownSpell / FeatureCardPrefab
        internal Sprite IconFrameSprite;            // Extracted from SpellbookKnownSpell.m_StandardFrame / CharInfoFeature.m_SquareBorder
        internal Sprite ModalWindowSprite;          // Extracted from ServiceWindowsPCView/Background or VisualSettings
        internal Sprite ParchmentBgSprite;          // Opaque parchment background from ServiceWindowsPCView
        internal Sprite[] BorderSprites;            // UIRoot.SpellBookColors.Borders
        internal Color32[] BorderColors;            // UIRoot.SpellBookColors.Colors
        internal Color NativeButtonTextColor = new Color(0.94f, 0.90f, 0.82f, 1f);
        internal string LastDiagSummary;
    }

    // Native UGUI Page hosted inside ServiceWindowsPCView/Background/Windows
    internal sealed class SpheresServicePagePCView : MonoBehaviour
    {
        private Transform windowsRoot;
        private NativeUiTemplates templates;

        // Main window cloned from FeatureSelectorView (or native parchment container)
        private GameObject mainWindowGo;
        private TextMeshProUGUI mainHeaderLabel;
        private RectTransform contentRoot;
        private ScrollRectExtended mainScrollRectExt;
        private ScrollRect mainScrollRect;
        private readonly List<GameObject> subTabSelectedOverlays = new List<GameObject>();
        private readonly List<GameObject> subTabButtons = new List<GameObject>();

        // Modal window + pinned footer
        private GameObject modalOverlay;
        private GameObject modalWindowGo;
        private TextMeshProUGUI modalHeaderLabel;
        private RectTransform modalBodyRoot;
        private RectTransform modalFooterRoot;
        private ScrollRectExtended modalScrollRectExt;
        private ScrollRect modalScrollRect;
        private TMP_InputField modalNameInput;

        private TextMeshProUGUI statusText;

        private int activeTab; // 0 = 总览与准备, 1 = 魔道源流, 2 = 能力工作台
        private string statusMessage = "";

        // Modal editing state
        private bool modalOpen;
        private ISphereWorkbenchProvider modalProvider;
        private SphereAbilityRecipe modalRecipe;
        private RegisteredSphereSpell modalEditingEntry;
        private string modalDraftName = "自定义破坏轰击";
        private int modalDraftCircle = 1;
        private readonly SphereModalSlotEntry[] modalSlots = new SphereModalSlotEntry[10];
        private readonly HashSet<string> modalExplicitSlots = new HashSet<string>(StringComparer.Ordinal);

        private static readonly string[] TabNames = { "总览与准备", "魔道源流", "能力工作台" };

        // Dark ink colors for native parchment background (matches WotR Chargen/Journal/Spellbook)
        private static readonly Color InkPrimary = new Color(0.14f, 0.10f, 0.06f, 1f);
        private static readonly Color InkAccent = new Color(0.45f, 0.12f, 0.08f, 1f);
        private static readonly Color LightGold = new Color(0.94f, 0.82f, 0.50f, 1f);
        private static readonly Color LightIvory = new Color(0.94f, 0.90f, 0.82f, 1f);

        private static readonly Color[] FallbackBorderColors =
        {
            new Color(0.55f, 0.46f, 0.28f, 1f),
            new Color(0.88f, 0.72f, 0.41f, 1f),
            new Color(0.42f, 0.71f, 0.88f, 1f),
            new Color(0.85f, 0.36f, 0.26f, 1f),
            new Color(0.50f, 0.79f, 0.42f, 1f),
            new Color(0.71f, 0.48f, 0.88f, 1f)
        };

        // Reflection fields for extracting native templates cleanly
        private static readonly FieldInfo CardNameField = AccessTools.Field(typeof(CharGenFeatureSelectorItemPCView), "m_FeatureNameText");
        private static readonly FieldInfo CardImageField = AccessTools.Field(typeof(CharGenFeatureSelectorItemPCView), "m_FeatureImage");
        private static readonly FieldInfo CardAcronymField = AccessTools.Field(typeof(CharGenFeatureSelectorItemPCView), "m_FeatureAcronymText");
        private static readonly FieldInfo CardNotAvailField = AccessTools.Field(typeof(CharGenFeatureSelectorItemPCView), "m_NotAvailableLabel");
        private static readonly FieldInfo CardRecField = AccessTools.Field(typeof(CharGenFeatureSelectorItemPCView), "m_RecommendationObject");
        private static readonly FieldInfo MenuEntityLabelField = AccessTools.Field(typeof(ServiceWindowsMenuEntityPCView), "m_Label");

        internal void Initialize(Transform winRoot, NativeUiTemplates initialTemplates)
        {
            windowsRoot = winRoot;
            templates = initialTemplates;

            var rootRt = gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Leave ServiceWindowsPCView's native background untouched!
            BuildSubTabBar();
            BuildMainContentWindow();
            BuildStatusFooter();
            BuildModalShell();

            gameObject.SetActive(false);
        }

        private void EnsureLazyTemplates()
        {
            if (templates == null) templates = new NativeUiTemplates();
            if (templates.BodyFont != null && templates.SubTabButtonTemplate != null && templates.NativeButtonSprite != null)
                return;

            var prevWindow = mainWindowGo;
            SpheresTemplateResolver.PopulateFromScene(windowsRoot, templates);
            if (templates.FeatureSelectorPrefab != null && (prevWindow == null || prevWindow.name == "FallbackWindow" || prevWindow.name == "CotW_SpheresNativeMainWindow"))
            {
                if (prevWindow != null) Destroy(prevWindow);
                BuildMainContentWindow();
                if (modalOverlay != null) Destroy(modalOverlay);
                BuildModalShell();
            }
        }

        private void BuildSubTabBar()
        {
            var rowGo = new GameObject("CotW_SpheresSubTabBar", typeof(RectTransform));
            rowGo.transform.SetParent(transform, false);
            var rt = rowGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.16f, 0.855f);
            rt.anchorMax = new Vector2(0.84f, 0.905f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            subTabSelectedOverlays.Clear();
            subTabButtons.Clear();
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tabIdx = i;
                GameObject btnGo = null;
                if (templates?.SubTabButtonTemplate != null)
                {
                    btnGo = Instantiate(templates.SubTabButtonTemplate, rowGo.transform, false);
                    btnGo.name = "SubTab_" + TabNames[i];
                    btnGo.SetActive(true);
                    btnGo.transform.localScale = Vector3.one;

                    foreach (var c in btnGo.GetComponents<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Menu.CharInfoMenuEntityView>())
                        DestroyImmediate(c);

                    var le = btnGo.GetComponent<LayoutElement>() ?? btnGo.AddComponent<LayoutElement>();
                    le.minHeight = 36f;
                    le.preferredHeight = 36f;
                    le.flexibleWidth = 1f;

                    var lbl = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (lbl != null)
                    {
                        lbl.text = TabNames[i];
                        lbl.enableAutoSizing = false;
                        lbl.fontSize = 15f;
                    }

                    var multiBtn = btnGo.GetComponent<OwlcatMultiButton>() ?? btnGo.GetComponentInChildren<OwlcatMultiButton>(true);
                    if (multiBtn != null)
                    {
                        multiBtn.OnLeftClick.RemoveAllListeners();
                        multiBtn.Interactable = true;
                        multiBtn.OnLeftClick.AddListener(() =>
                        {
                            activeTab = tabIdx;
                            statusMessage = "";
                            Refresh(resetScroll: true);
                        });
                        multiBtn.SetActiveLayer(i == activeTab ? "Selected" : "Normal");
                    }
                    else
                    {
                        var ob = btnGo.GetComponent<OwlcatButton>() ?? btnGo.GetComponentInChildren<OwlcatButton>(true) ?? btnGo.AddComponent<OwlcatButton>();
                        ob.OnLeftClick.RemoveAllListeners();
                        ob.Interactable = true;
                        ob.OnLeftClick.AddListener(() =>
                        {
                            activeTab = tabIdx;
                            statusMessage = "";
                            Refresh(resetScroll: true);
                        });
                    }

                    subTabSelectedOverlays.Add(null);
                    subTabButtons.Add(btnGo);
                }
                else
                {
                    btnGo = CreateNativeButton(rowGo.transform, TabNames[i], () =>
                    {
                        activeTab = tabIdx;
                        statusMessage = "";
                        Refresh(resetScroll: true);
                    }, width: 0f, height: 38f, selected: i == activeTab, interactable: true, flexW: 1f, out var glow);
                    subTabSelectedOverlays.Add(glow);
                    subTabButtons.Add(btnGo);
                }
            }
        }

        private void BuildMainContentWindow()
        {
            contentRoot = null;
            if (templates?.FeatureSelectorPrefab != null)
            {
                mainWindowGo = Instantiate(templates.FeatureSelectorPrefab, transform, false);
                mainWindowGo.name = "CotW_SpheresMainWindow";
                mainWindowGo.SetActive(true);

                var rt = mainWindowGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.06f, 0.140f);
                rt.anchorMax = new Vector2(0.94f, 0.845f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                var searchTr = mainWindowGo.transform.Find("FeatureSearchView")
                    ?? mainWindowGo.GetComponentInChildren<CharGenFeatureSearchPCView>(true)?.transform;
                if (searchTr != null) searchTr.gameObject.SetActive(false);

                foreach (var c in mainWindowGo.GetComponents<CharGenFeatureSelectorPCView>()) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponentsInChildren<CharGenFeatureSearchPCView>(true)) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponentsInChildren<VirtualListVertical>(true)) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponents<ContentSizeFitter>()) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponents<VerticalLayoutGroup>()) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponents<HorizontalLayoutGroup>()) DestroyImmediate(c);
                foreach (var c in mainWindowGo.GetComponents<GridLayoutGroup>()) DestroyImmediate(c);

                var headerTr = mainWindowGo.transform.Find("HeaderH2");
                if (headerTr != null)
                {
                    var hRt = headerTr.GetComponent<RectTransform>();
                    if (hRt != null)
                    {
                        hRt.anchorMin = new Vector2(0f, 1f);
                        hRt.anchorMax = new Vector2(1f, 1f);
                        hRt.pivot = new Vector2(0.5f, 1f);
                        hRt.anchoredPosition = new Vector2(0f, -6f);
                        hRt.sizeDelta = new Vector2(-48f, 44f);
                    }
                    var hLe = headerTr.GetComponent<LayoutElement>() ?? headerTr.gameObject.AddComponent<LayoutElement>();
                    hLe.minHeight = 44f;
                    hLe.preferredHeight = 44f;
                    hLe.flexibleHeight = 0f;
                }
                mainHeaderLabel = headerTr?.Find("Label")?.GetComponent<TextMeshProUGUI>();
                if (mainHeaderLabel != null)
                {
                    if (templates?.BodyFont != null) mainHeaderLabel.font = templates.BodyFont;
                    if (templates?.BodyFontMaterial != null) mainHeaderLabel.fontSharedMaterial = templates.BodyFontMaterial;
                    mainHeaderLabel.enableAutoSizing = false;
                    mainHeaderLabel.fontSize = 17f;
                    mainHeaderLabel.text = "魔域";
                }

                // Hide any leftover "Entities Not Found$" or empty-state labels from FeatureSelectorView
                foreach (var tmp in mainWindowGo.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp != mainHeaderLabel && !tmp.transform.IsChildOf(mainWindowGo.transform.Find("StandardScrollView/Viewport/Content")))
                        tmp.gameObject.SetActive(false);
                }

                var oldScrollTr = mainWindowGo.transform.Find("StandardScrollView");
                if (oldScrollTr != null)
                    DestroyImmediate(oldScrollTr.gameObject);

                foreach (var cg in mainWindowGo.GetComponentsInChildren<CanvasGroup>(true))
                {
                    cg.alpha = 1f;
                    cg.interactable = true;
                    cg.blocksRaycasts = true;
                }

                var scrollGo = BuildScrollableContainer(mainWindowGo.transform, "NativeScrollView", out var vpRt, out contentRoot, out mainScrollRectExt, out mainScrollRect);
                var sRt = scrollGo.GetComponent<RectTransform>();
                sRt.anchorMin = Vector2.zero;
                sRt.anchorMax = Vector2.one;
                sRt.offsetMin = new Vector2(24f, 20f);
                sRt.offsetMax = new Vector2(-24f, -66f);
                ConfigureScrollView(scrollGo, vpRt, contentRoot, mainScrollRectExt, mainScrollRect);
            }

            if (contentRoot == null)
            {
                mainWindowGo = new GameObject("CotW_SpheresNativeMainWindow", typeof(RectTransform));
                mainWindowGo.transform.SetParent(transform, false);
                var rt = mainWindowGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.06f, 0.140f);
                rt.anchorMax = new Vector2(0.94f, 0.845f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                // Native parchment ribbon header bar at top of page
                var headerGo = new GameObject("HeaderBar", typeof(RectTransform), typeof(Image));
                headerGo.transform.SetParent(mainWindowGo.transform, false);
                var hRt = headerGo.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(1f, 1f);
                hRt.pivot = new Vector2(0.5f, 1f);
                hRt.anchoredPosition = new Vector2(0f, -4f);
                hRt.sizeDelta = new Vector2(0f, 40f);

                var hImg = headerGo.GetComponent<Image>();
                if (templates?.SectionHeaderSprite != null)
                {
                    hImg.sprite = templates.SectionHeaderSprite;
                    hImg.type = templates.SectionHeaderSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    hImg.color = templates.SectionHeaderColor;
                }
                else
                {
                    hImg.color = new Color(0.76f, 0.67f, 0.52f, 0.65f);
                }

                mainHeaderLabel = CreateText("Label", headerGo.transform, "魔域", 17, InkPrimary, FontStyles.Bold);
                mainHeaderLabel.alignment = TextAlignmentOptions.MidlineLeft;
                mainHeaderLabel.enableAutoSizing = false;
                var hlRt = mainHeaderLabel.rectTransform;
                hlRt.anchorMin = Vector2.zero;
                hlRt.anchorMax = Vector2.one;
                hlRt.offsetMin = new Vector2(16f, 0f);
                hlRt.offsetMax = new Vector2(-16f, 0f);

                // Scrollable body
                var scrollGo = BuildScrollableContainer(mainWindowGo.transform, "NativeScrollView", out var vpRt, out contentRoot, out mainScrollRectExt, out mainScrollRect);
                var sRt = scrollGo.GetComponent<RectTransform>();
                sRt.anchorMin = Vector2.zero;
                sRt.anchorMax = Vector2.one;
                sRt.offsetMin = new Vector2(0f, 4f);
                sRt.offsetMax = new Vector2(0f, -50f);
                ConfigureScrollView(scrollGo, vpRt, contentRoot, mainScrollRectExt, mainScrollRect, new RectOffset(8, 12, 8, 14));
            }
        }

        private GameObject BuildScrollableContainer(
            Transform parent,
            string name,
            out RectTransform vpRt,
            out RectTransform bodyRt,
            out ScrollRectExtended sreOut,
            out ScrollRect srOut)
        {
            sreOut = null;

            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            scrollGo.transform.SetParent(parent, false);
            var scrollImg = scrollGo.GetComponent<Image>();
            scrollImg.color = new Color(0f, 0f, 0f, 0f);
            scrollImg.raycastTarget = true;

            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 42f;

            var vp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            vp.transform.SetParent(scrollGo.transform, false);
            var vpImg = vp.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            vpImg.raycastTarget = true;

            vpRt = vp.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = new Vector2(-18f, 0f);

            var cg = new GameObject("Content", typeof(RectTransform));
            cg.transform.SetParent(vp.transform, false);
            bodyRt = cg.GetComponent<RectTransform>();

            // Clean parchment-toned vertical scrollbar
            var sbGo = new GameObject("ScrollbarVertical", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(scrollGo.transform, false);
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = new Vector2(-2f, 0f);
            sbRt.sizeDelta = new Vector2(12f, -4f);

            var sbBg = sbGo.GetComponent<Image>();
            sbBg.color = new Color(0.28f, 0.21f, 0.14f, 0.45f);

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            slidingArea.transform.SetParent(sbGo.transform, false);
            var saRt = slidingArea.GetComponent<RectTransform>();
            saRt.anchorMin = Vector2.zero;
            saRt.anchorMax = Vector2.one;
            saRt.offsetMin = new Vector2(1f, 2f);
            saRt.offsetMax = new Vector2(-1f, -2f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(slidingArea.transform, false);
            var handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.color = new Color(0.62f, 0.45f, 0.22f, 0.92f);

            var scrollbar = sbGo.GetComponent<Scrollbar>();
            scrollbar.interactable = true;
            scrollbar.targetGraphic = handleImg;
            scrollbar.handleRect = handleRt;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            sr.viewport = vpRt;
            sr.content = bodyRt;
            sr.verticalScrollbar = scrollbar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            sr.verticalScrollbarSpacing = 4f;

            srOut = sr;
            return scrollGo;
        }

        private void OnDisable()
        {
            SpheresHotkeySettings.IsCapturingHotkey = false;
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            if (SpheresHotkeySettings.IsCapturingHotkey)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    SpheresHotkeySettings.IsCapturingHotkey = false;
                    statusMessage = "已取消修改快捷键。";
                    Refresh();
                    return;
                }

                var keys = SpheresHotkeySettings.CapturableKeys;
                for (int i = 0; i < keys.Length; i++)
                {
                    var k = keys[i];
                    if (!Input.GetKeyDown(k)) continue;
                    bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                    bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
                    bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    SpheresHotkeySettings.IsCapturingHotkey = false;
                    SpheresHotkeySettings.Set(k, ctrl, alt, shift);
                    statusMessage = $"魔域快捷键已修改为：{SpheresHotkeySettings.FormatHotkey()}（立即生效并已保存）";
                    Refresh();
                    return;
                }
                return;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) < 0.001f) return;

            var targetSre = modalOpen ? modalScrollRectExt : mainScrollRectExt;
            var targetSr = modalOpen ? modalScrollRect : mainScrollRect;
            RectTransform vp = targetSre != null ? targetSre.viewport : targetSr?.viewport;
            RectTransform content = targetSre != null ? targetSre.content : targetSr?.content;
            if (vp == null || content == null) return;

            float contentH = content.rect.height;
            float vpH = vp.rect.height;
            if (contentH <= vpH + 1f) return;

            var canvas = GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.RectangleContainsScreenPoint(vp, Input.mousePosition, cam))
                return;

            float scrollable = contentH - vpH;
            float deltaNorm = (wheel * 54f) / scrollable;
            if (targetSre != null)
                targetSre.verticalNormalizedPosition = Mathf.Clamp01(targetSre.verticalNormalizedPosition + deltaNorm);
            else if (targetSr != null)
                targetSr.verticalNormalizedPosition = Mathf.Clamp01(targetSr.verticalNormalizedPosition + deltaNorm);
        }

        private static void ConfigureScrollView(
            GameObject scrollGo,
            RectTransform vpRt,
            RectTransform bodyRt,
            ScrollRectExtended sre,
            ScrollRect sr,
            RectOffset padding = null)
        {
            if (scrollGo == null || bodyRt == null) return;

            foreach (var scrollCsf in scrollGo.GetComponents<ContentSizeFitter>()) DestroyImmediate(scrollCsf);

            var scrollImg = scrollGo.GetComponent<Image>() ?? scrollGo.AddComponent<Image>();
            if (scrollImg.sprite == null)
                scrollImg.color = new Color(0f, 0f, 0f, 0f);
            scrollImg.raycastTarget = true;

            var cg = scrollGo.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }

            if (vpRt != null)
            {
                vpRt.gameObject.SetActive(true);
                vpRt.anchorMin = Vector2.zero;
                vpRt.anchorMax = Vector2.one;
                bool hasSb = (sre != null && sre.verticalScrollbar != null) || (sr != null && sr.verticalScrollbar != null);
                vpRt.offsetMin = new Vector2(2f, 2f);
                vpRt.offsetMax = new Vector2(hasSb ? -20f : -2f, -2f);
                foreach (var vpVlg in vpRt.GetComponents<VerticalLayoutGroup>()) DestroyImmediate(vpVlg);
                foreach (var vpGlg in vpRt.GetComponents<GridLayoutGroup>()) DestroyImmediate(vpGlg);
                foreach (var vpCsf in vpRt.GetComponents<ContentSizeFitter>()) DestroyImmediate(vpCsf);

                bool hasMask = vpRt.GetComponent<Mask>() != null;
                if (!hasMask && vpRt.GetComponent<RectMask2D>() == null)
                    vpRt.gameObject.AddComponent<RectMask2D>();
                var vpImg = vpRt.GetComponent<Image>();
                if (vpImg == null && !hasMask)
                {
                    vpImg = vpRt.gameObject.AddComponent<Image>();
                    vpImg.color = new Color(0f, 0f, 0f, 0f);
                }
                if (vpImg != null)
                    vpImg.raycastTarget = true;
            }

            bodyRt.gameObject.SetActive(true);
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = Vector2.zero;
            bodyRt.anchoredPosition = Vector2.zero;

            var vlg = bodyRt.GetComponent<VerticalLayoutGroup>() ?? bodyRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.enabled = true;
            vlg.padding = padding ?? new RectOffset(16, 16, 12, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = bodyRt.GetComponent<ContentSizeFitter>() ?? bodyRt.gameObject.AddComponent<ContentSizeFitter>();
            csf.enabled = true;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            if (sre != null)
            {
                sre.enabled = true;
                sre.horizontal = false;
                sre.vertical = true;
                sre.isDraggable = true;
                sre.movementType = ScrollRectExtended.MovementType.Clamped;
                sre.verticalScrollbarVisibility = ScrollRectExtended.ScrollbarVisibility.Permanent;
                if (sre.scrollSensitivity < 20f) sre.scrollSensitivity = 36f;
                if (vpRt != null) sre.viewport = vpRt;
                sre.content = bodyRt;
                if (sre.verticalScrollbar != null)
                {
                    sre.verticalScrollbar.interactable = true;
                    sre.verticalScrollbar.gameObject.SetActive(true);
                }
            }
            if (sr != null)
            {
                sr.enabled = true;
                sr.horizontal = false;
                sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Clamped;
                if (sr.scrollSensitivity < 20f) sr.scrollSensitivity = 36f;
                if (vpRt != null) sr.viewport = vpRt;
                sr.content = bodyRt;
                if (sr.verticalScrollbar != null)
                    sr.verticalScrollbar.gameObject.SetActive(true);
            }
        }

        private void BuildStatusFooter()
        {
            var statusGo = new GameObject("CotW_SpheresStatusFooter", typeof(RectTransform));
            statusGo.transform.SetParent(transform, false);
            var rt = statusGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, 0.114f);
            rt.anchorMax = new Vector2(0.94f, 0.138f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            statusText = CreateText("StatusText", statusGo.transform, "", 14, InkAccent, FontStyles.Bold);
            statusText.alignment = TextAlignmentOptions.Center;
            var srt = statusText.rectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;
        }

        internal void ShowAndRefresh()
        {
            gameObject.SetActive(true);
            EnsureLazyTemplates();
            Refresh(resetScroll: true);
        }

        internal void HidePage()
        {
            SpheresHotkeySettings.IsCapturingHotkey = false;
            CloseModal();
            gameObject.SetActive(false);
        }

        internal void Refresh(bool resetScroll = false)
        {
            if (contentRoot == null) return;

            for (int i = 0; i < subTabSelectedOverlays.Count; i++)
            {
                if (subTabSelectedOverlays[i] != null)
                    subTabSelectedOverlays[i].SetActive(i == activeTab);
            }
            for (int i = 0; i < subTabButtons.Count; i++)
            {
                if (subTabButtons[i] == null) continue;
                var multiBtn = subTabButtons[i].GetComponent<OwlcatMultiButton>() ?? subTabButtons[i].GetComponentInChildren<OwlcatMultiButton>(true);
                if (multiBtn != null)
                {
                    multiBtn.Interactable = true;
                    multiBtn.SetActiveLayer(i == activeTab ? "Selected" : "Normal");
                }
                else
                {
                    UpdateButtonVisual(subTabButtons[i], i == activeTab, true);
                }
            }

            ClearChildren(contentRoot);

            var unit = GetSelectedSphereUnit();
            if (unit == null)
            {
                CloseModal();
                if (mainHeaderLabel != null) mainHeaderLabel.text = $"魔域 ({SpheresHotkeySettings.FormatHotkey()})  —  未选中域法师";
                if (statusText != null) statusText.text = statusMessage ?? "";
                AddNativeInfoCard("未选中域法师",
                    "当前未选中具备「魔域施法」能力的角色。\n请在队伍头像栏切换到咒术使（Incanter）或其他域法师。");
                AddHotkeySettingsSection();
                ForceRebuild();
                return;
            }

            var desc = unit.Descriptor;
            var part = unit.Ensure<UnitPartSpheres>();
            part.EnsurePresets();

            int baseCl = SpheresRules.GetBaseCasterLevel(desc);
            int msb = SpheresRules.GetMSB(desc);
            int msd = SpheresRules.GetMSD(desc);
            int spCur = SpheresRules.GetCurrentSpellPoints(desc);
            int spMax = SpheresRules.GetSpellPoolMax(desc);

            if (mainHeaderLabel != null)
            {
                mainHeaderLabel.text =
                    $"{unit.CharacterName}   |   CL: {baseCl}   |   MSB: +{msb}   |   MSD: {msd}   |   魔力池: {spCur}/{spMax}";
            }

            if (activeTab == 0) BuildOverviewTab(unit, part);
            else if (activeTab == 1) BuildTraditionTab(unit, part);
            else BuildWorkbenchTab(unit, part);

            if (modalOpen)
                RefreshModalContent(unit);

            if (statusText != null) statusText.text = statusMessage ?? "";
            ForceRebuild(resetScroll: resetScroll);
        }

        private void ForceRebuild(bool resetScroll = false)
        {
            if (mainScrollRectExt != null && mainScrollRectExt.viewport != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(mainScrollRectExt.viewport);
            if (mainScrollRect != null && mainScrollRect.viewport != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(mainScrollRect.viewport);
            if (contentRoot != null) LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
            if (modalScrollRectExt != null && modalScrollRectExt.viewport != null && modalOpen)
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalScrollRectExt.viewport);
            if (modalScrollRect != null && modalScrollRect.viewport != null && modalOpen)
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalScrollRect.viewport);
            if (modalBodyRoot != null && modalOpen) LayoutRebuilder.ForceRebuildLayoutImmediate(modalBodyRoot);
            Canvas.ForceUpdateCanvases();
            if (mainScrollRectExt != null) mainScrollRectExt.Rebuild(CanvasUpdate.PostLayout);
            if (modalScrollRectExt != null && modalOpen) modalScrollRectExt.Rebuild(CanvasUpdate.PostLayout);
            if (resetScroll)
            {
                if (mainScrollRectExt != null) mainScrollRectExt.verticalNormalizedPosition = 1f;
                if (mainScrollRect != null) mainScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private static UnitEntityData GetSelectedSphereUnit()
        {
            try
            {
                var prop = Game.Instance?.SelectionCharacter?.SelectedUnit;
                var unit = prop != null ? prop.Value.Value : null;
                if (unit?.Descriptor == null) return null;
                if (!SpheresRules.IsSpherecaster(unit.Descriptor)) return null;
                return unit;
            }
            catch
            {
                return null;
            }
        }

        // ---------- Tab 0: Overview & Prepared SP Allocation ----------
        private void BuildOverviewTab(UnitEntityData unit, UnitPartSpheres part)
        {
            var desc = unit.Descriptor;
            int totalLv = SpheresRules.GetTotalSphereClassLevel(desc);
            int baseCl = SpheresRules.GetBaseCasterLevel(desc);
            int msb = SpheresRules.GetMSB(desc);
            int msd = SpheresRules.GetMSD(desc);
            int cam = SpheresRules.GetCastingModifier(desc);
            int spCur = SpheresRules.GetCurrentSpellPoints(desc);
            int spMax = SpheresRules.GetSpellPoolMax(desc);

            string camName = part.CastingAbility == StatType.Intelligence ? "智力"
                           : part.CastingAbility == StatType.Wisdom ? "感知" : "魅力";
            var castType = part.GetCastingType();
            string castTypeName = castType == SphereCastingType.Arcane ? "奥术"
                                : castType == SphereCastingType.Divine ? "神术" : "异能";

            AddSectionHeader("基础施法数值");
            AddNativeInfoCard("施法核心属性与魔力池",
                $"• 魔道源流：{(part.TraditionLocked ? "已锁定" : "未锁定（请在「魔道源流」页确认；锁定前无法施法且无魔力点）")}  |  {castTypeName}  |  {(part.IsPreparedCaster ? "准备施法" : "自发施法")}\n" +
                $"• 施法主属性（CAM）：{camName}（调整值 {(cam >= 0 ? "+" + cam : cam.ToString())}）\n" +
                $"• 域法职业总等级：{totalLv}    基础施法者等级（CL）：{baseCl}\n" +
                $"• 魔术加值（MSB）：+{msb}    魔术防御（MSD）：{msd}\n" +
                $"• 魔力池（Spell Pool）：{spCur} / {spMax}\n" +
                "• 魔域天赋：在角色升级与「额外魔域天赋」专长界面直接选取；已学天赋会自动出现在能力工作台弹窗中。");

            AddSectionHeader("已掌握魔域与天赋");
            bool hasAnySphere = false;
            if (SpheresCore.HasDestructionSphere(desc))
            {
                hasAnySphere = true;
                int destCl = SpheresRules.GetSphereCasterLevel(desc, SphereIds.Destruction);
                int dc = SpheresRules.GetSphereDC(desc, SphereIds.Destruction);
                var learned = new List<string>();
                foreach (var typeId in SphereDestruction.BlastTypes)
                {
                    if (typeId != "Bludgeoning" && SphereDestruction.HasBlastType(desc, typeId))
                        learned.Add(SphereDestruction.BlastTypeLabel(typeId));
                }
                if (SphereDestruction.SculptBlastTalent != null && unit.HasFact(SphereDestruction.SculptBlastTalent)) learned.Add("雕刻轰击");
                if (SphereDestruction.ExplosiveOrbTalent != null && unit.HasFact(SphereDestruction.ExplosiveOrbTalent)) learned.Add("爆裂球体");
                if (SphereDestruction.ExtendedRangeTalent != null && unit.HasFact(SphereDestruction.ExtendedRangeTalent))
                {
                    int r = unit.GetFact(SphereDestruction.ExtendedRangeTalent)?.GetRank() ?? 1;
                    learned.Add($"轰击及远×{r}");
                }
                if (SphereDestruction.GatherEnergyTalent != null && unit.HasFact(SphereDestruction.GatherEnergyTalent)) learned.Add("聚集能量");
                if (SphereDestruction.AdmixtureTalent != null && unit.HasFact(SphereDestruction.AdmixtureTalent)) learned.Add("混合轰击");

                AddNativeInfoCard($"破坏魔域（Destruction） — CL {destCl} / 豁免 DC {dc}",
                    "已学破坏天赋：" + (learned.Count > 0 ? string.Join("、", learned) : "无（仅基础破坏轰击）"),
                    SphereDestruction.BlastParent?.Icon);
            }
            if (SpheresCore.HasEnhancementSphere(desc))
            {
                hasAnySphere = true;
                int enhCl = SpheresRules.GetSphereCasterLevel(desc, SphereIds.Enhancement);
                int enhDc = SpheresRules.GetSphereDC(desc, SphereIds.Enhancement);
                var learned = new List<string>();
                if (SphereEnhancement.MassTalent != null && unit.HasFact(SphereEnhancement.MassTalent)) learned.Add("群体附魔");
                if (SphereEnhancement.GreaterTalent != null && unit.HasFact(SphereEnhancement.GreaterTalent)) learned.Add("高等附魔");
                if (SphereEnhancement.DualTalent != null && unit.HasFact(SphereEnhancement.DualTalent)) learned.Add("双重附魔");
                if (SphereEnhancement.DeepTalent != null && unit.HasFact(SphereEnhancement.DeepTalent)) learned.Add("深度附魔");
                if (SphereEnhancement.AlterMovementTalent != null && unit.HasFact(SphereEnhancement.AlterMovementTalent)) learned.Add("变速结附");
                if (SphereEnhancement.MentalTalent != null && unit.HasFact(SphereEnhancement.MentalTalent)) learned.Add("强化精神");
                if (SphereEnhancement.PhysicalTalent != null && unit.HasFact(SphereEnhancement.PhysicalTalent)) learned.Add("强化肉体");

                AddNativeInfoCard($"附魔魔域（Enhancement） — CL {enhCl} / 豁免 DC {enhDc}",
                    "已学附魔天赋：" + (learned.Count > 0 ? string.Join("、", learned) : "无（仅强化装备）"),
                    SphereEnhancement.EnhanceParent?.Icon);
            }
            if (!hasAnySphere)
            {
                AddNativeInfoCard("尚未掌握魔域", "请在角色升级或专长选择中学习基础魔域天赋。");
            }

            if (part.TraditionLocked && part.IsPreparedCaster)
            {
                part.EnsurePendingAllocations();
                int totalAlloc = part.GetTotalAllocated();
                int totalPending = part.GetTotalPendingAllocated();
                int pendingUnallocated = Math.Max(0, spMax - totalPending);
                bool hasPending = part.HasPendingAllocationChanges();

                AddSectionHeader("准备魔法魔力点分配（Prepared Caster）");
                string allocSummary =
                    $"休息后须将魔力点分配至各魔域；当天用于某魔域的魔力点不能超过当前生效的分配数量。\n" +
                    $"总魔力池：{spCur} / {spMax}    当前生效：{totalAlloc} / {spMax}    休息后待生效：{totalPending} / {spMax}（可分配余量：{pendingUnallocated}）";
                if (hasPending)
                    allocSummary += "\n<color=#6E3C14>提示：已修改待分配方案，须在休息后才会应用新的魔力点分配。</color>";
                AddNativeInfoCard("魔力池分配总览", allocSummary);

                foreach (var sphereId in SphereIds.AllSpheres)
                {
                    string sid = sphereId;
                    int alloc = part.GetAllocated(sid);
                    int spent = part.GetSpent(sid);
                    int remain = part.GetRemainingPrepared(sid);
                    int pending = part.GetPendingAllocated(sid);

                    string pendingTag = pending != alloc ? $"   |   休息后: {pending}" : $"   |   下轮: {pending}";
                    var card = AddNativeActionCard(
                        SphereIds.DisplayName(sid),
                        $"今日已分配: {alloc}   |   已用: {spent}   |   剩余: {remain}{pendingTag}",
                        null,
                        null);

                    CreateNativeButton(card.ActionParent, "-1", () =>
                    {
                        if (pending > 0) { part.SetPendingAllocation(sid, pending - 1, spMax); Refresh(); }
                    }, width: 64f, height: 32f, interactable: pending > 0);

                    CreateNativeButton(card.ActionParent, "+1", () =>
                    {
                        if (pendingUnallocated > 0) { part.SetPendingAllocation(sid, pending + 1, spMax); Refresh(); }
                    }, width: 64f, height: 32f, interactable: pendingUnallocated > 0);

                    CreateNativeButton(card.ActionParent, "全满", () =>
                    {
                        if (pendingUnallocated > 0) { part.SetPendingAllocation(sid, pending + pendingUnallocated, spMax); Refresh(); }
                    }, width: 76f, height: 32f, interactable: pendingUnallocated > 0);
                }
            }

            AddHotkeySettingsSection();
        }

        private void AddHotkeySettingsSection()
        {
            AddSectionHeader("界面与快捷键设置");
            string hotkeyText = SpheresHotkeySettings.FormatHotkey();
            string desc = SpheresHotkeySettings.IsCapturingHotkey
                ? "请按下新的快捷键组合（支持 Ctrl / Alt / Shift + 主键，按 Esc 取消）..."
                : $"当前快捷键：{hotkeyText}    |    用于在游戏内快速开关魔域界面，修改后立即生效并自动保存。";

            var card = AddNativeActionCard("魔域界面快捷键", desc, null, null);
            CreateNativeButton(card.ActionParent,
                SpheresHotkeySettings.IsCapturingHotkey ? "等待按键..." : "修改快捷键",
                () =>
                {
                    SpheresHotkeySettings.IsCapturingHotkey = !SpheresHotkeySettings.IsCapturingHotkey;
                    statusMessage = SpheresHotkeySettings.IsCapturingHotkey
                        ? "请按下新的快捷键组合（可搭配 Ctrl / Alt / Shift，按 Esc 取消）"
                        : "已取消修改快捷键。";
                    Refresh();
                },
                width: 112f,
                height: 32f,
                selected: SpheresHotkeySettings.IsCapturingHotkey);

            CreateNativeButton(card.ActionParent,
                "恢复默认 (P)",
                () =>
                {
                    SpheresHotkeySettings.IsCapturingHotkey = false;
                    SpheresHotkeySettings.ResetToDefault();
                    statusMessage = "已恢复默认快捷键：P";
                    Refresh();
                },
                width: 112f,
                height: 32f,
                interactable: !SpheresHotkeySettings.IsDefault || SpheresHotkeySettings.IsCapturingHotkey);
        }

        // ---------- Tab 1: Casting Tradition (Drawbacks & Boons) ----------
        private void BuildTraditionTab(UnitEntityData unit, UnitPartSpheres part)
        {
            var desc = unit.Descriptor;
            int totalLv = SpheresRules.GetTotalSphereClassLevel(desc);
            int drawbacks = part.GetDrawbackCount();
            int boons = part.GetBoonCount();
            int requiredDrawbacks = boons * 2;
            int unspent = part.GetUnspentDrawbackCount();
            int bonusSp = SpheresRules.GetUnspentDrawbackPoolBonus(unspent, totalLv);
            int previewSp = SpheresRules.GetPreviewSpellPoolMax(desc);
            bool valid = drawbacks >= requiredDrawbacks;
            bool editable = !part.TraditionLocked;

            AddSectionHeader("自定义魔道源流（优势与缺陷）");
            string summaryBody =
                $"规则：每取得 1 项「优势」须消耗 2 项「通用缺陷」；未用于交换优势的缺陷按等级表提供额外魔力点。\n" +
                $"当前统计：通用缺陷 {drawbacks} 项 | 优势 {boons} 项（需 {requiredDrawbacks} 项缺陷）| 剩余未兑换缺陷 {unspent} 项 → 额外魔力点 +{bonusSp}（预计总魔力池：{previewSp}）";
            if (!valid)
                summaryBody += "\n<color=#8B1E14>注意：当前通用缺陷不足以支付所选优势，请勾选更多缺陷或取消部分优势后再锁定。</color>";
            if (part.TraditionLocked)
                summaryBody += "\n<color=#6E3C14>状态：当前魔道源流已锁定（洗点时可重新构筑）。</color>";
            else
                summaryBody += "\n<color=#8B1E14>提示：锁定魔道源流前无法施放魔域能力，且魔力池为 0；请配置完成后点击下方「确认并锁定魔道源流」。</color>";
            AddNativeInfoCard("源流总览", summaryBody);

            AddSectionHeader("1. 施法主属性（CAM）与施法类型");
            var camRow = CreateRow(contentRoot, 40f, 10f);
            CreateNativeButton(camRow.transform, "智力 (INT)", () => { part.CastingAbility = StatType.Intelligence; Refresh(); },
                height: 36f, selected: part.CastingAbility == StatType.Intelligence, interactable: editable, flexW: 1f);
            CreateNativeButton(camRow.transform, "感知 (WIS)", () => { part.CastingAbility = StatType.Wisdom; Refresh(); },
                height: 36f, selected: part.CastingAbility == StatType.Wisdom, interactable: editable, flexW: 1f);
            CreateNativeButton(camRow.transform, "魅力 (CHA)", () => { part.CastingAbility = StatType.Charisma; Refresh(); },
                height: 36f, selected: part.CastingAbility == StatType.Charisma, interactable: editable, flexW: 1f);

            var castType = part.GetCastingType();
            var typeRow = CreateRow(contentRoot, 40f, 10f);
            CreateNativeButton(typeRow.transform, "奥术施法", () => { part.SetCastingType(SphereCastingType.Arcane); Refresh(); },
                height: 36f, selected: castType == SphereCastingType.Arcane, interactable: editable, flexW: 1f);
            CreateNativeButton(typeRow.transform, "神术施法", () => { part.SetCastingType(SphereCastingType.Divine); Refresh(); },
                height: 36f, selected: castType == SphereCastingType.Divine, interactable: editable, flexW: 1f);
            CreateNativeButton(typeRow.transform, "异能施法", () => { part.SetCastingType(SphereCastingType.Psychic); Refresh(); },
                height: 36f, selected: castType == SphereCastingType.Psychic, interactable: editable, flexW: 1f);

            AddSectionHeader("2. 通用缺陷（General Drawbacks）");
            AddTraditionToggleRow("语言成分 (Verbal Casting, +1)",
                "施法打破潜行，且在魔法沉默区域无法施法",
                part.VerbalCasting, editable, () => { part.VerbalCasting = !part.VerbalCasting; Refresh(); });

            AddTraditionToggleRow("准备魔法 (Prepared Caster, +1)",
                "休息后必须将魔力点预先分配到各魔域",
                part.PreparedCaster, editable, () => { part.PreparedCaster = !part.PreparedCaster; Refresh(); });

            AddTraditionToggleRow("情绪成分 (Emotional Casting, +1)",
                "受恐惧/负面情绪影响时无法施法（可用逻辑超魔克服）",
                part.EmotionalCasting, editable, () => { part.EmotionalCasting = !part.EmotionalCasting; Refresh(); });

            var somCard = AddNativeActionCard("姿势成分 (Somatic Casting)", $"当前选择：{part.SomaticRank} 阶", null, null);
            CreateNativeButton(somCard.ActionParent, "0 阶", () => { part.SomaticRank = 0; Refresh(); },
                width: 72f, height: 32f, selected: part.SomaticRank == 0, interactable: editable);
            CreateNativeButton(somCard.ActionParent, "1 阶 (中/重甲)", () => { part.SomaticRank = 1; Refresh(); },
                width: 118f, height: 32f, selected: part.SomaticRank == 1, interactable: editable);
            CreateNativeButton(somCard.ActionParent, "2 阶 (任意甲盾)", () => { part.SomaticRank = 2; Refresh(); },
                width: 118f, height: 32f, selected: part.SomaticRank == 2, interactable: editable);

            AddSectionHeader("3. 优势（Boons，每项消耗 2 项通用缺陷）");
            AddTraditionToggleRow("愈战愈勇 (Empowered Abilities)",
                "SP <= 50% 时 CL +1（表现），SP = 0 时 CL +2",
                part.BoonEmpowered, editable, () => { part.BoonEmpowered = !part.BoonEmpowered; Refresh(); });

            AddTraditionToggleRow("濒死顽强 (Deathful Magic)",
                "HP <= 50% 时 CL +1（表现），HP <= 25% 时 CL +2",
                part.BoonDeathful, editable, () => { part.BoonDeathful = !part.BoonDeathful; Refresh(); });

            var actionRow = CreateRow(contentRoot, 44f, 12f);
            CreateNativeButton(actionRow.transform, "套用「标准法师」预设", () =>
            {
                part.ApplyWizardStandardPreset();
                statusMessage = "已套用标准法师源流预设（智力/准备/语言/姿势×2）。";
                Refresh();
            }, height: 38f, interactable: editable, flexW: 1f);

            CreateNativeButton(actionRow.transform, "确认并锁定魔道源流", () =>
            {
                part.TraditionLocked = true;
                part.ResetOnRest(SpheresRules.GetSpellPoolMax(desc));
                if (SpheresCore.SpellPoolResource != null && desc.Resources != null)
                    desc.Resources.Restore(SpheresCore.SpellPoolResource);
                statusMessage = "魔道源流已锁定并生效！";
                Refresh();
            }, height: 38f, selected: !part.TraditionLocked && valid, interactable: editable && valid, flexW: 1f);

            AddSectionHeader("4. 未兑换缺陷额外魔力点对照表");
            AddNativeInfoCard($"当前域法总等级 {totalLv} 级 | 未兑换缺陷 {unspent} 项 → 当前加成 +{bonusSp} SP",
                "未用于兑换「优势」的通用缺陷，按以下规则随域法职业总等级（L）提供额外魔力点：\n" +
                "• 1 项缺陷：1 + L/6    （1级 +1 | 6级 +2 | 12级 +3 | 18级 +4）\n" +
                "• 2 项缺陷：1 + L/3    （1级 +1 | 3级 +2 | 6级 +3 | 9级 +4 | 12级 +5 | 15级 +6 | 18级 +7）\n" +
                "• 3 项缺陷：(L+1)/2   （1级 +1 | 3级 +2 | 5级 +3 | 7级 +4 | 9级 +5 | 11级 +6 | 15级 +8 | 19级 +10）\n" +
                "• 4 项缺陷：1 + 2L/3  （1级 +1 | 3级 +3 | 6级 +5 | 9级 +7 | 12级 +9 | 15级 +11 | 18级 +13 | 20级 +14）\n" +
                "• 5+ 项缺陷：L          （每 1 域法职业等级 +1 点，20 级 +20）");
        }

        private void AddTraditionToggleRow(string title, string desc, bool isOn, bool editable, Action onToggle)
        {
            var card = AddNativeActionCard(title, desc, null, null);
            CreateNativeButton(card.ActionParent, isOn ? "已选择" : "未选择", onToggle,
                width: 100f, height: 32f, selected: isOn, interactable: editable);
        }

        // ---------- Tab 2: Capability Workbench (Categorized list -> opens Metamagic-style Modal) ----------
        private void BuildWorkbenchTab(UnitEntityData unit, UnitPartSpheres part)
        {
            var desc = unit.Descriptor;
            var unlockedProviders = SphereWorkbenchRegistry.GetUnlockedProviders(desc);

            if (unlockedProviders.Count == 0)
            {
                AddNativeInfoCard("尚未掌握可定制魔域",
                    "当前角色尚未掌握任何支持工作台定制的魔域。\n请在角色升级或专长选择中学习基础魔域（如「破坏魔域（基础）」）。");
                return;
            }

            foreach (var provider in unlockedProviders)
            {
                var capturedProvider = provider;
                AddSectionHeader($"{capturedProvider.DisplayName}  —  点击能力打开自定义窗口");

                var defaultRecipe = capturedProvider.CreateDefaultRecipe();
                capturedProvider.NormalizeRecipe(desc, defaultRecipe);
                var baseCard = AddNativeActionCard(
                    $"{capturedProvider.DisplayName} · 基础能力（可自定义）",
                    "点击右侧「自定义」组合魔域天赋并登录至法术书（0~10 环）",
                    capturedProvider.GetIcon(defaultRecipe),
                    () => OpenModal(unit, capturedProvider, null));
                CreateNativeButton(baseCard.ActionParent, "自定义", () => OpenModal(unit, capturedProvider, null),
                    width: 104f, height: 34f, selected: true);

                var regList = part.RegisteredSpells
                    .Where(r => r.GetEffectiveRecipe().SphereId == capturedProvider.SphereId)
                    .OrderBy(r => r.Circle)
                    .ToArray();

                foreach (var reg in regList)
                {
                    var capturedReg = reg;
                    var effRecipe = capturedReg.GetEffectiveRecipe();
                    int cost = capturedProvider.CalculateCost(desc, effRecipe);

                    var regCard = AddNativeActionCard(
                        $"[{capturedReg.Circle} 环] {capturedReg.CustomName}",
                        $"模板：{effRecipe.TemplateKey}  |  消耗：{cost} SP  |  已登录法术书",
                        capturedProvider.GetIcon(effRecipe),
                        () => OpenModal(unit, capturedProvider, capturedReg),
                        effRecipe.BorderIndex,
                        effRecipe.BorderColorIndex);

                    CreateNativeButton(regCard.ActionParent, "编辑", () =>
                    {
                        OpenModal(unit, capturedProvider, capturedReg);
                    }, width: 80f, height: 32f);

                    CreateNativeButton(regCard.ActionParent, "移除", () =>
                    {
                        SpheresRules.UnregisterCustomSpellFromBook(unit, capturedReg);
                        statusMessage = $"已从法术书移除「{capturedReg.CustomName}」。";
                        Refresh();
                    }, width: 80f, height: 32f);
                }
            }
        }

        // ---------- Metamagic-Style Customization Modal (Native WotR Window) ----------

        private void BuildModalShell()
        {
            modalOverlay = new GameObject("CotW_SpheresMetamagicOverlay", typeof(RectTransform), typeof(Image));
            modalOverlay.transform.SetParent(transform, false);
            var ovLe = modalOverlay.AddComponent<LayoutElement>();
            ovLe.ignoreLayout = true;

            var ovRt = modalOverlay.GetComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            modalOverlay.GetComponent<Image>().color = new Color(0.02f, 0.015f, 0.01f, 0.80f);

            modalWindowGo = new GameObject("CotW_SpheresMetamagicWindow", typeof(RectTransform), typeof(Image));
            modalWindowGo.transform.SetParent(modalOverlay.transform, false);
            var winImg = modalWindowGo.GetComponent<Image>();
            // Guaranteed opaque warm parchment base (never rely on potentially black/transparent external background sprites)
            winImg.color = new Color(0.86f, 0.80f, 0.68f, 1f);
            var winOutline = modalWindowGo.AddComponent<Outline>();
            winOutline.effectColor = new Color(0.30f, 0.20f, 0.09f, 1f);
            winOutline.effectDistance = new Vector2(2f, -2f);

            if (templates?.CardBgSprite != null)
            {
                var texGo = new GameObject("ParchmentTexture", typeof(RectTransform), typeof(Image));
                texGo.transform.SetParent(modalWindowGo.transform, false);
                var texRt = texGo.GetComponent<RectTransform>();
                texRt.anchorMin = Vector2.zero;
                texRt.anchorMax = Vector2.one;
                texRt.offsetMin = Vector2.zero;
                texRt.offsetMax = Vector2.zero;
                var texImg = texGo.GetComponent<Image>();
                texImg.sprite = templates.CardBgSprite;
                texImg.type = templates.CardBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                texImg.color = new Color(0.96f, 0.92f, 0.84f, 0.72f);
                texImg.raycastTarget = false;
            }

            var mRt = modalWindowGo.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.11f, 0.145f);
            mRt.anchorMax = new Vector2(0.89f, 0.92f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;

            // Header Bar (native parchment ribbon if available, else dark wood)
            var headerGo = new GameObject("ModalHeaderBar", typeof(RectTransform), typeof(Image));
            headerGo.transform.SetParent(modalWindowGo.transform, false);
            var hImg = headerGo.GetComponent<Image>();
            bool useLightHeader = templates?.SectionHeaderSprite != null;
            if (useLightHeader)
            {
                hImg.sprite = templates.SectionHeaderSprite;
                hImg.type = templates.SectionHeaderSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                hImg.color = templates.SectionHeaderColor;
            }
            else
            {
                hImg.color = new Color(0.18f, 0.13f, 0.085f, 0.98f);
                var hOutline = headerGo.AddComponent<Outline>();
                hOutline.effectColor = new Color(0.55f, 0.42f, 0.21f, 0.90f);
                hOutline.effectDistance = new Vector2(1f, -1f);
            }
            var hRt = headerGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -10f);
            hRt.sizeDelta = new Vector2(-24f, 42f);

            modalHeaderLabel = CreateText("Label", headerGo.transform, "魔域超魔自定义", 18,
                useLightHeader ? InkPrimary : LightGold, FontStyles.Bold);
            modalHeaderLabel.alignment = TextAlignmentOptions.MidlineLeft;
            modalHeaderLabel.enableAutoSizing = false;
            var hlRt = modalHeaderLabel.rectTransform;
            hlRt.anchorMin = Vector2.zero;
            hlRt.anchorMax = Vector2.one;
            hlRt.offsetMin = new Vector2(16f, 0f);
            hlRt.offsetMax = new Vector2(-50f, 0f);

            GameObject closeBtn;
            if (templates?.CloseButtonSprite != null)
            {
                closeBtn = new GameObject("CloseButton", typeof(RectTransform), typeof(Image));
                closeBtn.transform.SetParent(headerGo.transform, false);
                var cbImg = closeBtn.GetComponent<Image>();
                cbImg.sprite = templates.CloseButtonSprite;
                cbImg.preserveAspect = true;
                var ob = closeBtn.AddComponent<OwlcatButton>();
                ob.Interactable = true;
                ob.OnLeftClick.AddListener(CloseModal);
            }
            else
            {
                closeBtn = CreateNativeButton(headerGo.transform, "×", CloseModal, width: 34f, height: 32f);
            }
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0.5f);
            cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.anchoredPosition = new Vector2(-6f, 0f);
            cRt.sizeDelta = new Vector2(34f, 34f);

            // ScrollRect Body (between header and pinned footer)
            var scrollGo = BuildScrollableContainer(modalWindowGo.transform, "ModalScroll", out var vpRt, out modalBodyRoot, out modalScrollRectExt, out modalScrollRect);
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(16f, 68f);
            sRt.offsetMax = new Vector2(-16f, -60f);
            ConfigureScrollView(scrollGo, vpRt, modalBodyRoot, modalScrollRectExt, modalScrollRect, new RectOffset(8, 12, 6, 12));

            // Pinned Modal Footer Bar
            var footerGo = new GameObject("ModalFooterBar", typeof(RectTransform), typeof(Image));
            footerGo.transform.SetParent(modalWindowGo.transform, false);
            var fImg = footerGo.GetComponent<Image>();
            fImg.color = new Color(0.76f, 0.68f, 0.54f, 0.45f);
            var fRt = footerGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = new Vector2(0f, 10f);
            fRt.sizeDelta = new Vector2(-32f, 48f);

            var fHlg = footerGo.AddComponent<HorizontalLayoutGroup>();
            fHlg.padding = new RectOffset(10, 10, 4, 4);
            fHlg.spacing = 10f;
            fHlg.childAlignment = TextAnchor.MiddleLeft;
            fHlg.childControlWidth = true;
            fHlg.childControlHeight = true;
            fHlg.childForceExpandWidth = false;
            fHlg.childForceExpandHeight = true;
            modalFooterRoot = fRt;

            modalOverlay.SetActive(false);
        }

        private void OpenModal(UnitEntityData unit, ISphereWorkbenchProvider provider, RegisteredSphereSpell editingEntry)
        {
            modalProvider = provider;
            modalEditingEntry = editingEntry;
            modalExplicitSlots.Clear();
            if (editingEntry != null)
            {
                modalRecipe = editingEntry.GetEffectiveRecipe().Clone();
                modalDraftName = editingEntry.CustomName;
                modalDraftCircle = editingEntry.Circle;
                string defTmpl = provider.CreateDefaultRecipe().TemplateKey;
                if (modalRecipe.TemplateKey != defTmpl)
                    modalExplicitSlots.Add("Template");
                foreach (var grp in provider.GetChoiceGroups(unit.Descriptor, modalRecipe))
                {
                    string val = modalRecipe.GetSelection(grp.GroupId, "");
                    if (!string.IsNullOrEmpty(val) && !(grp.GroupId == "BlastType1" && val == "Bludgeoning"))
                        modalExplicitSlots.Add("Group:" + grp.GroupId);
                }
            }
            else
            {
                modalRecipe = provider.CreateDefaultRecipe();
                modalDraftName = $"自定义{provider.DisplayName}";
                modalDraftCircle = 1;
            }
            provider.NormalizeRecipe(unit.Descriptor, modalRecipe);
            SyncSlotsFromRecipe(unit.Descriptor);
            modalOpen = true;
            modalOverlay.transform.SetAsLastSibling();
            modalOverlay.SetActive(true);
            RefreshModalContent(unit);
            ForceRebuild(resetScroll: true);
        }

        private void CloseModal()
        {
            modalOpen = false;
            modalEditingEntry = null;
            if (modalOverlay != null) modalOverlay.SetActive(false);
        }

        private void SyncSlotsFromRecipe(UnitDescriptor desc)
        {
            for (int i = 0; i < modalSlots.Length; i++) modalSlots[i] = null;
            if (modalProvider == null || modalRecipe == null) return;

            int idx = 0;
            var templatesList = modalProvider.GetTemplates(desc);
            var curTmpl = templatesList.FirstOrDefault(t => t.Key == modalRecipe.TemplateKey);
            string defTmplKey = modalProvider.CreateDefaultRecipe().TemplateKey;
            if (curTmpl != null && idx < modalSlots.Length && (modalExplicitSlots.Contains("Template") || curTmpl.Key != defTmplKey))
            {
                modalSlots[idx++] = new SphereModalSlotEntry
                {
                    Category = "Template",
                    ValueId = curTmpl.Key,
                    Title = curTmpl.Label,
                    Subtitle = "形态模板"
                };
            }

            var groups = modalProvider.GetChoiceGroups(desc, modalRecipe);
            foreach (var grp in groups)
            {
                string val = modalRecipe.GetSelection(grp.GroupId, "");
                if (string.IsNullOrEmpty(val)) continue;
                bool isDefaultBludgeon = grp.GroupId == "BlastType1" && val == "Bludgeoning";
                if (isDefaultBludgeon && !modalExplicitSlots.Contains("Group:" + grp.GroupId))
                    continue;
                var item = grp.Items.FirstOrDefault(x => x.Id == val);
                if (item != null && idx < modalSlots.Length)
                {
                    modalSlots[idx++] = new SphereModalSlotEntry
                    {
                        Category = "Group:" + grp.GroupId,
                        ValueId = item.Id,
                        Title = item.Label,
                        Subtitle = grp.Title
                    };
                }
            }

            var toggles = modalProvider.GetToggleOptions(desc, modalRecipe);
            foreach (var tog in toggles)
            {
                if (tog.ExtraSpCost < 0 && modalRecipe.HasFlag(tog.Id) && idx < modalSlots.Length)
                {
                    modalSlots[idx++] = new SphereModalSlotEntry
                    {
                        Category = "Flag:" + tog.Id,
                        ValueId = tog.Id,
                        Title = tog.Label,
                        Subtitle = "天赋修饰"
                    };
                }
            }
        }

        private void ApplySlotTalent(UnitEntityData unit, int targetSlot, SphereTalentDragItem item)
        {
            if (unit?.Descriptor == null || modalProvider == null || modalRecipe == null || item == null) return;
            var desc = unit.Descriptor;

            for (int i = 0; i < modalSlots.Length; i++)
            {
                if (modalSlots[i] == null) continue;
                if (modalSlots[i].Category == item.Category ||
                    (modalSlots[i].Category == item.Category && modalSlots[i].ValueId == item.ValueId))
                {
                    modalSlots[i] = null;
                }
            }

            if (item.Category == "Template")
            {
                modalExplicitSlots.Add("Template");
                modalRecipe.TemplateKey = item.ValueId;
            }
            else if (item.Category.StartsWith("Group:", StringComparison.Ordinal))
            {
                modalExplicitSlots.Add(item.Category);
                modalRecipe.SetSelection(item.Category.Substring(6), item.ValueId);
            }
            else if (item.Category.StartsWith("Flag:", StringComparison.Ordinal))
                modalRecipe.SetFlag(item.ValueId, true);

            modalProvider.NormalizeRecipe(desc, modalRecipe);
            SyncSlotsFromRecipe(desc);
            RefreshModalContent(unit);
        }

        private void RemoveSlotTalent(UnitEntityData unit, int slotIndex)
        {
            if (unit?.Descriptor == null || modalProvider == null || modalRecipe == null) return;
            if (slotIndex < 0 || slotIndex >= modalSlots.Length) return;
            var entry = modalSlots[slotIndex];
            if (entry == null) return;

            if (entry.Category == "Template")
            {
                modalExplicitSlots.Remove("Template");
                modalRecipe.TemplateKey = modalProvider.CreateDefaultRecipe().TemplateKey;
            }
            else if (entry.Category.StartsWith("Group:", StringComparison.Ordinal))
            {
                modalExplicitSlots.Remove(entry.Category);
                string gid = entry.Category.Substring(6);
                modalRecipe.SetSelection(gid, gid == "BlastType1" ? "Bludgeoning" : "");
            }
            else if (entry.Category.StartsWith("Flag:", StringComparison.Ordinal))
                modalRecipe.SetFlag(entry.ValueId, false);

            modalProvider.NormalizeRecipe(unit.Descriptor, modalRecipe);
            SyncSlotsFromRecipe(unit.Descriptor);
            RefreshModalContent(unit);
        }

        private void RefreshModalContent(UnitEntityData unit)
        {
            if (modalBodyRoot == null || modalProvider == null || modalRecipe == null) return;
            ClearChildren(modalBodyRoot);
            modalNameInput = null;

            var desc = unit.Descriptor;
            var rootCanvas = GetComponentInParent<Canvas>();

            if (modalHeaderLabel != null)
                modalHeaderLabel.text = $"{modalProvider.DisplayName} — 魔域超魔自定义";

            // 1. Topmost: Custom Name + Circle (0..10)
            var nameRow = CreateRow(modalBodyRoot, 44f, 8f);
            var nLbl = CreateText("NameLbl", nameRow.transform, "法术名称：", 15, InkAccent, FontStyles.Bold);
            AddLayoutElement(nLbl.gameObject, minW: 80f, prefW: 82f);
            modalNameInput = CreateNativeInputField(nameRow.transform, modalDraftName ?? "", val => modalDraftName = val);
            AddLayoutElement(modalNameInput.gameObject, minW: 180f, flexW: 1f, minH: 36f, prefH: 36f);

            var cLbl = CreateText("CircleLbl", nameRow.transform, "环位：", 15, InkAccent, FontStyles.Bold);
            AddLayoutElement(cLbl.gameObject, minW: 48f, prefW: 50f);
            CreateNativeButton(nameRow.transform, "-", () =>
            {
                if (modalDraftCircle > 0) { modalDraftCircle--; RefreshModalContent(unit); }
            }, width: 40f, height: 34f, interactable: modalDraftCircle > 0);
            var cVal = CreateText("CircleVal", nameRow.transform, $"{modalDraftCircle} 环", 15, InkAccent, FontStyles.Bold);
            cVal.alignment = TextAlignmentOptions.Center;
            AddLayoutElement(cVal.gameObject, minW: 52f, prefW: 56f);
            CreateNativeButton(nameRow.transform, "+", () =>
            {
                if (modalDraftCircle < 10) { modalDraftCircle++; RefreshModalContent(unit); }
            }, width: 40f, height: 34f, interactable: modalDraftCircle < 10);

            // 2. Upper: Available Talent Bars (2-column auto-sizing rows, no GridLayoutGroup overflow)
            AddModalSectionHeader("可用魔域天赋（拖动到下方空白槽位，或点击填入）");

            var talentBars = CollectAvailableTalentBars(desc);
            for (int i = 0; i < talentBars.Count; i += 2)
            {
                var pairRow = CreateAutoRow(modalBodyRoot, 10f);
                for (int j = 0; j < 2; j++)
                {
                    if (i + j < talentBars.Count)
                    {
                        var capturedBar = talentBars[i + j];
                        bool isUsed = modalSlots.Any(s => s != null && s.Category == capturedBar.Category && s.ValueId == capturedBar.ValueId);
                        var barGo = CreateNativeCardItem(pairRow.transform, capturedBar.Title, capturedBar.Desc,
                            modalProvider.GetIcon(modalRecipe), null, isUsed ? modalRecipe.BorderIndex : 0, isUsed, compact: true,
                            borderColorIndex: modalRecipe.BorderColorIndex);
                        AddLayoutElement(barGo, flexW: 1f);

                        var dragComp = barGo.AddComponent<SphereTalentDragItem>();
                        dragComp.Category = capturedBar.Category;
                        dragComp.ValueId = capturedBar.ValueId;
                        dragComp.DisplayTitle = capturedBar.Title;
                        dragComp.RootCanvas = rootCanvas;
                        dragComp.OnQuickClick = item =>
                        {
                            int emptyIdx = Array.FindIndex(modalSlots, s => s == null);
                            if (emptyIdx < 0) emptyIdx = 0;
                            ApplySlotTalent(unit, emptyIdx, item);
                        };
                    }
                    else
                    {
                        var emptyCol = new GameObject("SpacerCol", typeof(RectTransform));
                        emptyCol.transform.SetParent(pairRow.transform, false);
                        AddLayoutElement(emptyCol, flexW: 1f, minH: 1f);
                    }
                }
            }

            // 3. Middle: Center Native Mixer Slot surrounded by 10 talent slots (5 left, center icon, 5 right)
            AddModalSectionHeader("能力定制槽位（拖入天赋，或点击已填入槽位移除；默认远程接触+基础钝击）");

            var ringRow = CreateAutoRow(modalBodyRoot, 14f);
            var leftCol = CreateSlotColumn(ringRow.transform, "LeftSlots", new[] { 0, 1, 2, 3, 4 }, unit);
            AddLayoutElement(leftCol, flexW: 1f);

            var centerCol = new GameObject("CenterAbilityCol", typeof(RectTransform));
            centerCol.transform.SetParent(ringRow.transform, false);
            var centerVlg = centerCol.AddComponent<VerticalLayoutGroup>();
            centerVlg.spacing = 6f;
            centerVlg.childAlignment = TextAnchor.MiddleCenter;
            centerVlg.childControlWidth = false;
            centerVlg.childControlHeight = false;
            AddLayoutElement(centerCol, minW: 116f, prefW: 116f);
            CreateAbilitySlotPreview(centerCol.transform, modalProvider.GetIcon(modalRecipe), modalRecipe.BorderIndex, 84f, modalRecipe.BorderColorIndex);
            var centerName = CreateText("CenterName", centerCol.transform, modalProvider.DisplayName, 14, InkAccent, FontStyles.Bold);
            centerName.alignment = TextAlignmentOptions.Center;

            var rightCol = CreateSlotColumn(ringRow.transform, "RightSlots", new[] { 5, 6, 7, 8, 9 }, unit);
            AddLayoutElement(rightCol, flexW: 1f);

            // 4. Lower: Extra SP Enhancement Toggles + Live Preview
            AddModalSectionHeader("能力自带强化选项（额外消耗魔力点）");
            var toggles = modalProvider.GetToggleOptions(desc, modalRecipe);
            foreach (var tog in toggles)
            {
                if (tog.ExtraSpCost < 0) continue; // GatherEnergy is in talent bar pool
                string flagId = tog.Id;
                bool on = modalRecipe.HasFlag(flagId);
                var card = AddNativeCardItemTo(modalBodyRoot, tog.Label,
                    string.IsNullOrEmpty(tog.Description) ? "额外消耗魔力点强化本次能力" : tog.Description,
                    null, null, 0, on);
                CreateNativeButton(card.ActionParent, on ? "已开启" : "开启", () =>
                {
                    modalRecipe.SetFlag(flagId, !on);
                    modalProvider.NormalizeRecipe(desc, modalRecipe);
                    SyncSlotsFromRecipe(desc);
                    RefreshModalContent(unit);
                }, width: 88f, height: 32f, selected: on);
            }

            AddNativeCardItemTo(modalBodyRoot, "实时效果与消耗预览",
                modalProvider.DescribeRecipe(desc, modalRecipe),
                modalProvider.GetIcon(modalRecipe), null, modalRecipe.BorderIndex, false, modalRecipe.BorderColorIndex);

            // 5. Bottom: Metamagic-style Icon Border Style & Color Selector (UIRoot.SpellBookColors)
            AddModalSectionHeader("图标边框样式与颜色（原版超魔边框）");
            var borderRow = CreateRow(modalBodyRoot, 52f, 8f);
            int spriteCount = templates?.BorderSprites != null ? templates.BorderSprites.Length : 0;
            int borderCount = spriteCount > 0 ? Math.Min(9, spriteCount + 1) : 6;
            for (int bIdx = 0; bIdx < borderCount; bIdx++)
            {
                int capturedIdx = bIdx;
                bool isSel = modalRecipe.BorderIndex == capturedIdx;
                var borderBtn = CreateNativeButton(borderRow.transform, capturedIdx == 0 ? "默认" : $"样式{capturedIdx}", () =>
                {
                    modalRecipe.BorderIndex = capturedIdx;
                    RefreshModalContent(unit);
                }, width: 88f, height: 40f, selected: isSel);

                var previewSprite = GetBorderSprite(capturedIdx);
                if (previewSprite != null)
                {
                    var previewImgGo = new GameObject("BorderPreview", typeof(RectTransform), typeof(Image));
                    previewImgGo.transform.SetParent(borderBtn.transform, false);
                    var prt = previewImgGo.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0f, 0.5f);
                    prt.anchorMax = new Vector2(0f, 0.5f);
                    prt.pivot = new Vector2(0f, 0.5f);
                    prt.anchoredPosition = new Vector2(6f, 0f);
                    prt.sizeDelta = new Vector2(24f, 24f);
                    var pImg = previewImgGo.GetComponent<Image>();
                    pImg.sprite = previewSprite;
                    pImg.color = GetBorderColor(modalRecipe.BorderColorIndex);
                    pImg.raycastTarget = false;
                }
            }

            int colorCount = templates?.BorderColors != null && templates.BorderColors.Length > 0
                ? Math.Min(10, templates.BorderColors.Length)
                : FallbackBorderColors.Length;
            var colorRow = CreateRow(modalBodyRoot, 38f, 8f);
            var colorLbl = CreateText("BorderColorLbl", colorRow.transform, "边框颜色：", 14, InkAccent, FontStyles.Bold);
            AddLayoutElement(colorLbl.gameObject, minW: 78f, prefW: 80f);
            for (int cIdx = 0; cIdx < colorCount; cIdx++)
            {
                int capturedColorIdx = cIdx;
                bool isSel = modalRecipe.BorderColorIndex == capturedColorIdx;
                var swatchBtn = new GameObject($"ColorSwatch_{cIdx}", typeof(RectTransform), typeof(Image));
                swatchBtn.transform.SetParent(colorRow.transform, false);
                var sImg = swatchBtn.GetComponent<Image>();
                sImg.color = GetBorderColor(capturedColorIdx);
                AddLayoutElement(swatchBtn, minW: 32f, prefW: 32f, minH: 30f, prefH: 30f);

                var outline = swatchBtn.AddComponent<Outline>();
                outline.effectColor = isSel ? LightGold : new Color(0.25f, 0.18f, 0.10f, 0.9f);
                outline.effectDistance = isSel ? new Vector2(2.5f, -2.5f) : new Vector2(1f, -1f);

                var ob = swatchBtn.AddComponent<OwlcatButton>();
                ob.Interactable = true;
                ob.OnLeftClick.AddListener(() =>
                {
                    modalRecipe.BorderColorIndex = capturedColorIdx;
                    RefreshModalContent(unit);
                });
            }

            // 6. Pinned Modal Footer Actions
            Transform footerTarget = modalFooterRoot != null ? (Transform)modalFooterRoot : modalBodyRoot;
            if (modalFooterRoot != null)
                ClearChildren(modalFooterRoot);

            CreateNativeButton(footerTarget, "清空槽位", () =>
            {
                modalExplicitSlots.Clear();
                modalRecipe = modalProvider.CreateDefaultRecipe();
                modalProvider.NormalizeRecipe(desc, modalRecipe);
                SyncSlotsFromRecipe(desc);
                RefreshModalContent(unit);
            }, width: 120f, height: 36f);

            var spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(footerTarget, false);
            AddLayoutElement(spacer, flexW: 1f);

            CreateNativeButton(footerTarget, "取消", CloseModal, width: 100f, height: 36f);

            string submitLabel = modalEditingEntry != null ? "保存修改" : "登录至法术书";
            CreateNativeButton(footerTarget, submitLabel, () =>
            {
                string finalName = modalNameInput != null ? modalNameInput.text : modalDraftName;
                modalDraftName = finalName;
                bool ok = modalEditingEntry != null
                    ? SpheresRules.UpdateCustomSpellInBook(unit, modalEditingEntry, modalDraftCircle, finalName, modalProvider, modalRecipe)
                    : SpheresRules.RegisterCustomSpellToBook(unit, modalDraftCircle, finalName, modalProvider, modalRecipe);

                if (ok)
                {
                    statusMessage = $"已将「{finalName}」登录至魔域法术书 {modalDraftCircle} 环！";
                    CloseModal();
                }
                else
                {
                    statusMessage = $"登录失败：该模板（{modalRecipe.TemplateKey}）已达到最大槽位上限（{modalProvider.GetCustomSlotCount(modalRecipe.TemplateKey)} 个）。";
                }
                Refresh();
            }, width: 156f, height: 36f, selected: true);

            ForceRebuild();
        }

        private GameObject CreateSlotColumn(Transform parent, string name, int[] indices, UnitEntityData unit)
        {
            var col = new GameObject(name, typeof(RectTransform));
            col.transform.SetParent(parent, false);
            var vlg = col.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            foreach (int slotIdx in indices)
            {
                var entry = modalSlots[slotIdx];
                var box = CreateNativeCardItem(
                    col.transform,
                    entry != null ? $"{entry.Title}  ×" : $"空白天赋槽 #{slotIdx + 1}",
                    entry != null ? entry.Subtitle : "拖入上方天赋或点击填入",
                    null,
                    null,
                    0,
                    entry != null,
                    compact: true);

                var drop = box.AddComponent<SphereTalentDropSlot>();
                drop.SlotIndex = slotIdx;
                drop.OnDropItem = (idx, item) => ApplySlotTalent(unit, idx, item);
                drop.OnClickSlot = idx => RemoveSlotTalent(unit, idx);
            }
            return col;
        }

        private sealed class TalentBarDesc
        {
            internal string Category;
            internal string ValueId;
            internal string Title;
            internal string Desc;
        }

        private List<TalentBarDesc> CollectAvailableTalentBars(UnitDescriptor desc)
        {
            var result = new List<TalentBarDesc>();
            if (modalProvider == null) return result;

            var templatesList = modalProvider.GetTemplates(desc);
            if (templatesList.Count > 1)
            {
                foreach (var tmpl in templatesList)
                {
                    result.Add(new TalentBarDesc
                    {
                        Category = "Template",
                        ValueId = tmpl.Key,
                        Title = $"[形状] {tmpl.Label}",
                        Desc = string.IsNullOrEmpty(tmpl.Description) ? "切换能力释放形态" : tmpl.Description
                    });
                }
            }

            foreach (var grp in modalProvider.GetChoiceGroups(desc, modalRecipe))
            {
                foreach (var item in grp.Items)
                {
                    string costTag = item.ExtraSpCost > 0 ? $" (+{item.ExtraSpCost} SP)" : "";
                    result.Add(new TalentBarDesc
                    {
                        Category = "Group:" + grp.GroupId,
                        ValueId = item.Id,
                        Title = $"[{grp.Title}] {item.Label}{costTag}",
                        Desc = string.IsNullOrEmpty(item.Description) ? grp.Title : item.Description
                    });
                }
            }

            foreach (var tog in modalProvider.GetToggleOptions(desc, modalRecipe))
            {
                if (tog.ExtraSpCost >= 0) continue;
                result.Add(new TalentBarDesc
                {
                    Category = "Flag:" + tog.Id,
                    ValueId = tog.Id,
                    Title = $"[修饰] {tog.Label}",
                    Desc = string.IsNullOrEmpty(tog.Description) ? "天赋修饰" : tog.Description
                });
            }

            return result;
        }

        // ---------- Native Prefab Instantiation Helpers ----------

        private void AddSectionHeader(string title) => AddSectionHeaderTo(contentRoot, title);
        private void AddModalSectionHeader(string title) => AddSectionHeaderTo(modalBodyRoot, title);

        private void AddSectionHeaderTo(Transform parent, string title)
        {
            if (templates?.HeaderH2Prefab != null)
            {
                var hGo = Instantiate(templates.HeaderH2Prefab, parent, false);
                hGo.name = "Header_" + title;
                hGo.SetActive(true);
                hGo.transform.localScale = Vector3.one;
                foreach (var csf in hGo.GetComponents<ContentSizeFitter>()) DestroyImmediate(csf);
                var lbl = hGo.transform.Find("Label")?.GetComponent<TextMeshProUGUI>() ?? hGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lbl != null)
                {
                    if (templates.BodyFont != null) lbl.font = templates.BodyFont;
                    if (templates.BodyFontMaterial != null) lbl.fontSharedMaterial = templates.BodyFontMaterial;
                    lbl.enableAutoSizing = false;
                    lbl.fontSize = 16f;
                    lbl.color = InkPrimary;
                    lbl.text = title;
                }
                AddLayoutElement(hGo, minH: 38f, prefH: 38f, flexW: 1f);
                return;
            }
            if (templates?.SectionHeaderSprite != null)
            {
                var hGo = new GameObject("Header_" + title, typeof(RectTransform), typeof(Image));
                hGo.transform.SetParent(parent, false);
                hGo.transform.localScale = Vector3.one;
                var hImg = hGo.GetComponent<Image>();
                hImg.sprite = templates.SectionHeaderSprite;
                hImg.type = templates.SectionHeaderSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                hImg.color = templates.SectionHeaderColor;

                var lbl = CreateText("Label", hGo.transform, title, 16, InkPrimary, FontStyles.Bold);
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                lbl.enableAutoSizing = false;
                var lRt = lbl.rectTransform;
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = new Vector2(14f, 0f);
                lRt.offsetMax = new Vector2(-14f, 0f);

                AddLayoutElement(hGo, minH: 36f, prefH: 36f, flexW: 1f);
                return;
            }
            var txt = CreateText("Header_" + title, parent, title, 16, InkAccent, FontStyles.Bold);
            AddLayoutElement(txt.gameObject, minH: 28f, prefH: 28f, flexW: 1f);
        }

        private sealed class NativeCardHandle
        {
            internal GameObject Root;
            internal Transform ActionParent;
        }

        private void AddNativeInfoCard(string title, string body, Sprite icon = null)
        {
            AddNativeCardItemTo(contentRoot, title, body, icon, null, 0, false);
        }

        private NativeCardHandle AddNativeActionCard(string title, string desc, Sprite icon, Action onClick, int borderIndex = 0, int borderColorIndex = 0)
        {
            return AddNativeCardItemTo(contentRoot, title, desc, icon, onClick, borderIndex, false, borderColorIndex);
        }

        private Sprite GetBorderSprite(int borderIndex)
        {
            if (borderIndex <= 0 || templates?.BorderSprites == null) return null;
            int idx = borderIndex - 1;
            if (idx < 0 || idx >= templates.BorderSprites.Length) return null;
            return templates.BorderSprites[idx];
        }

        private Color GetBorderColor(int colorIndex)
        {
            if (templates?.BorderColors != null && templates.BorderColors.Length > 0)
            {
                int idx = Math.Max(0, Math.Min(colorIndex, templates.BorderColors.Length - 1));
                Color c = templates.BorderColors[idx];
                if (c.a < 0.1f) c.a = 1f;
                return c;
            }
            int fbIdx = Math.Max(0, Math.Min(colorIndex, FallbackBorderColors.Length - 1));
            return FallbackBorderColors[fbIdx];
        }

        private void EnsureOpaqueParchmentBackdrop(GameObject windowGo, string name)
        {
            if (windowGo == null) return;
            var existing = windowGo.transform.Find(name);
            if (existing != null) return;

            var bgGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(windowGo.transform, false);
            bgGo.transform.SetAsFirstSibling();

            var bgLe = bgGo.AddComponent<LayoutElement>();
            bgLe.ignoreLayout = true;

            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var bgImg = bgGo.GetComponent<Image>();
            if (templates?.CardBgSprite != null)
            {
                bgImg.sprite = templates.CardBgSprite;
                bgImg.type = templates.CardBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                bgImg.color = new Color(0.95f, 0.91f, 0.83f, 0.99f);
            }
            else
            {
                bgImg.color = new Color(0.84f, 0.77f, 0.65f, 0.99f);
            }

            var outer = bgGo.AddComponent<Outline>();
            outer.effectColor = new Color(0.32f, 0.22f, 0.10f, 0.95f);
            outer.effectDistance = new Vector2(2f, -2f);
        }

        private void UpdateButtonVisual(GameObject btnGo, bool selected, bool interactable)
        {
            if (btnGo == null) return;
            bool useLightNativeBtn = templates?.NativeButtonSprite != null
                && !(templates.NativeButtonSprite.name ?? "").Contains("HudLog");
            var img = btnGo.GetComponent<Image>();
            if (img != null)
            {
                if (!useLightNativeBtn || img.sprite == null)
                {
                    img.color = !interactable
                        ? new Color(0.70f, 0.64f, 0.54f, 0.72f)
                        : (selected ? new Color(0.86f, 0.72f, 0.44f, 1f) : new Color(0.78f, 0.68f, 0.52f, 0.96f));
                }
                else
                {
                    Color baseCol = templates.NativeButtonColor;
                    if (baseCol.r < 0.25f && baseCol.g < 0.25f && baseCol.b < 0.25f)
                        baseCol = Color.white;
                    img.color = !interactable
                        ? new Color(baseCol.r * 0.70f, baseCol.g * 0.70f, baseCol.b * 0.70f, 0.75f)
                        : (selected ? new Color(1f, 0.92f, 0.70f, 1f) : baseCol);
                }
            }
            var tmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                if (!useLightNativeBtn)
                {
                    tmp.color = !interactable
                        ? new Color(0.38f, 0.31f, 0.23f, 1f)
                        : (selected ? new Color(0.32f, 0.08f, 0.04f, 1f) : InkPrimary);
                }
                else
                {
                    Color txtCol = templates.NativeButtonTextColor;
                    if (txtCol.a < 0.2f) txtCol = LightIvory;
                    tmp.color = !interactable
                        ? new Color(txtCol.r * 0.65f, txtCol.g * 0.65f, txtCol.b * 0.65f, 1f)
                        : (selected ? LightGold : txtCol);
                }
            }
        }

        private NativeCardHandle AddNativeCardItemTo(Transform parent, string title, string body, Sprite icon, Action onClick, int borderIndex, bool selected, int borderColorIndex = 0)
        {
            var go = CreateNativeCardItem(parent, title, body, icon, onClick, borderIndex, selected, compact: false, borderColorIndex: borderColorIndex);
            var actionTr = go.transform.Find("ActionContainer") ?? go.transform;
            return new NativeCardHandle
            {
                Root = go,
                ActionParent = actionTr
            };
        }

        private GameObject CreateNativeCardItem(
            Transform parent,
            string title,
            string desc,
            Sprite icon,
            Action onClick,
            int borderIndex,
            bool selected,
            bool compact = false,
            int borderColorIndex = 0)
        {
            var go = new GameObject("Card_" + title, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one;

            var bgImg = go.GetComponent<Image>();
            if (templates?.CardBgSprite != null)
            {
                bgImg.sprite = templates.CardBgSprite;
                bgImg.type = templates.CardBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                bgImg.color = selected
                    ? new Color(0.98f, 0.90f, 0.72f, 0.92f)
                    : new Color(0.94f, 0.89f, 0.80f, 0.78f);
            }
            else
            {
                bgImg.color = selected
                    ? new Color(0.95f, 0.87f, 0.67f, 0.90f)
                    : new Color(0.91f, 0.85f, 0.73f, 0.62f);

                var outline = go.AddComponent<Outline>();
                outline.effectColor = selected ? new Color(0.66f, 0.44f, 0.14f, 0.95f) : new Color(0.45f, 0.34f, 0.19f, 0.55f);
                outline.effectDistance = new Vector2(1f, -1f);
            }

            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = compact ? new RectOffset(10, 10, 6, 6) : new RectOffset(12, 12, 8, 8);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (icon != null)
            {
                float iconSize = compact ? 38f : 44f;
                var iconBox = new GameObject("IconPlace", typeof(RectTransform), typeof(Image));
                iconBox.transform.SetParent(go.transform, false);
                var boxImg = iconBox.GetComponent<Image>();
                boxImg.color = new Color(0.22f, 0.15f, 0.09f, 1f);
                AddLayoutElement(iconBox, minW: iconSize, prefW: iconSize, minH: iconSize, prefH: iconSize);

                var spriteGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                spriteGo.transform.SetParent(iconBox.transform, false);
                var sRt = spriteGo.GetComponent<RectTransform>();
                sRt.anchorMin = Vector2.zero;
                sRt.anchorMax = Vector2.one;
                sRt.offsetMin = new Vector2(2f, 2f);
                sRt.offsetMax = new Vector2(-2f, -2f);
                var sImg = spriteGo.GetComponent<Image>();
                sImg.sprite = icon;
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;

                if (borderIndex > 0)
                {
                    AttachNativeBorderOverlay(iconBox.transform, borderIndex, borderColorIndex);
                }
                else if (templates?.IconFrameSprite != null)
                {
                    var frameGo = new GameObject("NativeFrame", typeof(RectTransform), typeof(Image));
                    frameGo.transform.SetParent(iconBox.transform, false);
                    var frt = frameGo.GetComponent<RectTransform>();
                    frt.anchorMin = Vector2.zero;
                    frt.anchorMax = Vector2.one;
                    frt.offsetMin = Vector2.zero;
                    frt.offsetMax = Vector2.zero;
                    var fImg = frameGo.GetComponent<Image>();
                    fImg.sprite = templates.IconFrameSprite;
                    fImg.type = templates.IconFrameSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                    fImg.raycastTarget = false;
                }
            }

            var textCol = new GameObject("TextColumn", typeof(RectTransform));
            textCol.transform.SetParent(go.transform, false);
            var textVlg = textCol.AddComponent<VerticalLayoutGroup>();
            textVlg.spacing = 2f;
            textVlg.childControlWidth = true;
            textVlg.childControlHeight = true;
            textVlg.childForceExpandWidth = true;
            textVlg.childForceExpandHeight = false;
            AddLayoutElement(textCol, flexW: 1f);

            var titleTmp = CreateText("Title", textCol.transform, title, compact ? 13 : 14, InkAccent, FontStyles.Bold);
            titleTmp.raycastTarget = false;

            if (!string.IsNullOrEmpty(desc))
            {
                var descTmp = CreateText("Description", textCol.transform, desc, compact ? 12 : 13, InkPrimary);
                descTmp.raycastTarget = false;
            }

            var actionContainer = new GameObject("ActionContainer", typeof(RectTransform));
            actionContainer.transform.SetParent(go.transform, false);
            var actHlg = actionContainer.AddComponent<HorizontalLayoutGroup>();
            actHlg.spacing = 6f;
            actHlg.childAlignment = TextAnchor.MiddleRight;
            actHlg.childControlWidth = true;
            actHlg.childControlHeight = true;
            actHlg.childForceExpandWidth = false;
            actHlg.childForceExpandHeight = false;

            var cardLe = go.AddComponent<LayoutElement>();
            cardLe.minHeight = compact ? 52f : 58f;
            cardLe.flexibleWidth = 1f;

            if (onClick != null)
            {
                var btn = go.AddComponent<OwlcatButton>();
                btn.Interactable = true;
                btn.OnLeftClick.AddListener(() => onClick());
            }

            return go;
        }

        private void AttachNativeBorderOverlay(Transform parent, int borderIndex, int borderColorIndex = 0)
        {
            if (parent == null || borderIndex <= 0) return;
            var borderSprite = GetBorderSprite(borderIndex);
            if (borderSprite == null) return;
            var bGo = new GameObject("NativeBorder", typeof(RectTransform), typeof(Image));
            bGo.transform.SetParent(parent, false);
            var brt = bGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            var bImg = bGo.GetComponent<Image>();
            bImg.sprite = borderSprite;
            bImg.color = GetBorderColor(borderColorIndex);
            bImg.raycastTarget = false;
        }

        private void CreateAbilitySlotPreview(Transform parent, Sprite icon, int borderIndex, float size, int borderColorIndex = 0)
        {
            if (templates?.MixerSlotPrefab != null)
            {
                var go = Instantiate(templates.MixerSlotPrefab, parent, false);
                go.name = "CenterAbilitySlot";
                go.SetActive(true);
                foreach (var c in go.GetComponents<SpellbookMixerSlotPCView>()) DestroyImmediate(c);
                AddLayoutElement(go, minW: size, prefW: size, minH: size, prefH: size);

                var iconTr = go.transform.Find("Icon") ?? go.transform.Find("Mask/Icon");
                var iconImg = iconTr?.GetComponent<Image>() ?? go.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.gameObject.name.Contains("Icon"));
                if (iconImg != null && icon != null)
                {
                    iconImg.sprite = icon;
                    iconImg.color = Color.white;
                }
                var borderTr = go.transform.Find("DecorationBorder");
                var borderImg = borderTr?.GetComponent<Image>();
                var borderSprite = GetBorderSprite(borderIndex);
                if (borderImg != null)
                {
                    borderImg.gameObject.SetActive(borderSprite != null);
                    if (borderSprite != null)
                    {
                        borderImg.sprite = borderSprite;
                        borderImg.color = GetBorderColor(borderColorIndex);
                    }
                }
                return;
            }

            var box = new GameObject("IconBox", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            box.GetComponent<Image>().color = new Color(0.22f, 0.14f, 0.09f, 1f);
            AddLayoutElement(box, minW: size, prefW: size, minH: size, prefH: size);
            if (icon != null)
            {
                var iconGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(box.transform, false);
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(4f, 4f);
                irt.offsetMax = new Vector2(-4f, -4f);
                var img = iconGo.GetComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
            }
            AttachNativeBorderOverlay(box.transform, borderIndex, borderColorIndex);
        }

        private static float EstimateCardHeight(string desc)
        {
            if (string.IsNullOrEmpty(desc)) return 56f;
            int lines = 1;
            for (int i = 0; i < desc.Length; i++)
                if (desc[i] == '\n') lines++;
            lines += desc.Length / 48;
            return Math.Max(68f, 34f + lines * 20f);
        }

        private GameObject CreateNativeButton(
            Transform parent,
            string label,
            Action onClick,
            float width = 0f,
            float height = 34f,
            bool selected = false,
            bool interactable = true,
            float flexW = 0f)
        {
            return CreateNativeButton(parent, label, onClick, width, height, selected, interactable, flexW, out _);
        }

        private GameObject CreateNativeButton(
            Transform parent,
            string label,
            Action onClick,
            float width,
            float height,
            bool selected,
            bool interactable,
            float flexW,
            out GameObject selectedGlowOut)
        {
            selectedGlowOut = null;

            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one;

            var bgImg = go.GetComponent<Image>();
            bool useNativeBtnSprite = templates?.NativeButtonSprite != null
                && !(templates.NativeButtonSprite.name ?? "").Contains("HudLog");
            Color btnTxtColor;
            if (useNativeBtnSprite)
            {
                bgImg.sprite = templates.NativeButtonSprite;
                bgImg.type = templates.NativeButtonSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                Color baseCol = templates.NativeButtonColor;
                if (baseCol.r < 0.25f && baseCol.g < 0.25f && baseCol.b < 0.25f)
                    baseCol = Color.white;
                bgImg.color = !interactable
                    ? new Color(baseCol.r * 0.70f, baseCol.g * 0.70f, baseCol.b * 0.70f, 0.75f)
                    : (selected ? new Color(1f, 0.92f, 0.70f, 1f) : baseCol);
                Color txtCol = templates.NativeButtonTextColor;
                if (txtCol.a < 0.2f) txtCol = LightIvory;
                btnTxtColor = !interactable
                    ? new Color(txtCol.r * 0.65f, txtCol.g * 0.65f, txtCol.b * 0.65f, 1f)
                    : (selected ? LightGold : txtCol);
            }
            else
            {
                if (templates?.CardBgSprite != null)
                {
                    bgImg.sprite = templates.CardBgSprite;
                    bgImg.type = templates.CardBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                }
                bgImg.color = !interactable
                    ? new Color(0.70f, 0.64f, 0.54f, 0.72f)
                    : (selected ? new Color(0.86f, 0.72f, 0.44f, 1f) : new Color(0.78f, 0.68f, 0.52f, 0.96f));

                var outline = go.AddComponent<Outline>();
                outline.effectColor = selected ? new Color(0.58f, 0.36f, 0.10f, 1f) : new Color(0.45f, 0.33f, 0.18f, 0.85f);
                outline.effectDistance = new Vector2(1f, -1f);
                btnTxtColor = !interactable
                    ? new Color(0.38f, 0.31f, 0.23f, 1f)
                    : (selected ? new Color(0.32f, 0.08f, 0.04f, 1f) : InkPrimary);
            }

            var ob = go.AddComponent<OwlcatButton>();
            ob.Interactable = interactable;
            if (onClick != null) ob.OnLeftClick.AddListener(() => onClick());

            var tmp = CreateText("Label", go.transform, label, 14, btnTxtColor, selected ? FontStyles.Bold : FontStyles.Normal);
            if (templates?.ButtonFont != null) tmp.font = templates.ButtonFont;
            if (templates?.ButtonFontMaterial != null) tmp.fontSharedMaterial = templates.ButtonFontMaterial;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;

            var tRt = tmp.rectTransform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(6f, 2f);
            tRt.offsetMax = new Vector2(-6f, -2f);

            var le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = false;
            le.minHeight = height;
            le.preferredHeight = height;
            if (width > 0f)
            {
                le.minWidth = width;
                le.preferredWidth = width;
                le.flexibleWidth = 0f;
            }
            else if (flexW > 0f)
            {
                le.flexibleWidth = flexW;
            }
            return go;
        }

        private TMP_InputField CreateNativeInputField(Transform parent, string initialText, Action<string> onChanged)
        {
            var fbGo = new GameObject("InputField", typeof(RectTransform), typeof(Image));
            fbGo.transform.SetParent(parent, false);
            var fbImg = fbGo.GetComponent<Image>();
            if (templates?.CardBgSprite != null)
            {
                fbImg.sprite = templates.CardBgSprite;
                fbImg.type = templates.CardBgSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                fbImg.color = new Color(0.97f, 0.94f, 0.87f, 0.98f);
            }
            else
            {
                fbImg.color = new Color(0.95f, 0.91f, 0.82f, 0.98f);
                var outline = fbGo.AddComponent<Outline>();
                outline.effectColor = new Color(0.45f, 0.34f, 0.19f, 0.90f);
                outline.effectDistance = new Vector2(1f, -1f);
            }

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(fbGo.transform, false);
            var taRt = textArea.GetComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(8f, 4f);
            taRt.offsetMax = new Vector2(-8f, -4f);

            var textTmp = CreateText("Text", textArea.transform, "", 14, InkPrimary);
            textTmp.enableWordWrapping = false;
            textTmp.alignment = TextAlignmentOptions.MidlineLeft;
            var textRt = textTmp.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var fbInput = fbGo.AddComponent<TMP_InputField>();
            fbInput.textViewport = taRt;
            fbInput.textComponent = textTmp;
            if (templates?.BodyFont != null) fbInput.fontAsset = templates.BodyFont;
            fbInput.characterLimit = 32;
            fbInput.text = initialText ?? "";
            fbInput.onValueChanged.AddListener(val => onChanged?.Invoke(val));
            return fbInput;
        }

        private GameObject CreateAutoRow(Transform parent, float spacing)
        {
            var go = new GameObject("AutoRow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.UpperLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return go;
        }

        private GameObject CreateRow(Transform parent, float height, float spacing)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            AddLayoutElement(go, minH: height, prefH: height);
            return go;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (templates?.BodyFont != null) tmp.font = templates.BodyFont;
            if (templates?.BodyFontMaterial != null) tmp.fontSharedMaterial = templates.BodyFontMaterial;
            tmp.text = text ?? "";
            tmp.fontSize = Mathf.Round(fontSize);
            tmp.enableAutoSizing = false;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.enableWordWrapping = true;
            tmp.richText = true;
            return tmp;
        }

        private static void AddLayoutElement(GameObject go, float minW = -1f, float prefW = -1f, float flexW = -1f, float minH = -1f, float prefH = -1f)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minW >= 0f) le.minWidth = minW;
            if (prefW >= 0f) le.preferredWidth = prefW;
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (minH >= 0f) le.minHeight = minH;
            if (prefH >= 0f) le.preferredHeight = prefH;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(child);
            }
        }

        private static void ClearChildrenImmediate(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }

    internal static class SpheresTemplateResolver
    {
        private static readonly FieldInfo SpellbookField = AccessTools.Field(typeof(ServiceWindowsPCView), "m_SpellbookPCView");
        private static readonly FieldInfo CharInfoField = AccessTools.Field(typeof(ServiceWindowsPCView), "m_CharacterInfoPCView");
        private static readonly FieldInfo BorderSpritesField = AccessTools.Field(typeof(SpellbookBorderEntityView), "m_Sprites");
        private static readonly FieldInfo MixerSlotField = AccessTools.Field(typeof(SpellbookMetamagicSelectorPCView), "m_MixerSlotView");
        private static readonly FieldInfo WriteSpellButtonField = AccessTools.Field(typeof(SpellbookMetamagicMixerPCView), "m_WriteSpellButton");
        private static readonly FieldInfo MetamagicButtonField = AccessTools.Field(typeof(SpellbookPCView), "m_MetamagicButton");
        private static readonly FieldInfo MetamagicContainerField = AccessTools.Field(typeof(SpellbookPCView), "m_MetamagicContainer");
        private static readonly FieldInfo KnownSpellsViewField = AccessTools.Field(typeof(SpellbookPCView), "m_KnownSpellsView");
        private static readonly FieldInfo KnownSpellItemField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._ConsoleView.ServiceWindows.Spellbook.SpellbookKnownSpellsView<SpellbookKnownSpellPCView, SpellbookSpellPCView>), "m_KnownSpellView");
        private static readonly FieldInfo KnownSpellBgField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.KnownSpells.SpellbookKnownSpellView), "m_BackgroundImage");
        private static readonly FieldInfo KnownSpellFrameField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.KnownSpells.SpellbookKnownSpellView), "m_StandardFrame");
        private static readonly FieldInfo KnownSpellLabelField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.KnownSpells.SpellbookKnownSpellView), "m_SpellNameLabel");
        private static readonly FieldInfo CharInfoAbilitiesField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.CharacterInfoPCView), "m_AbilitiesView");
        private static readonly FieldInfo CharInfoSkillsField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.CharacterInfoPCView), "m_SkillsBlockView");
        private static readonly FieldInfo SkillsLabelField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Skills.CharInfoSkillsBlockView<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Skills.CharInfoSkillPCView>), "m_Label");
        private static readonly FieldInfo FeatureDisplayNameField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Abilities.CharInfoFeatureView), "m_DisplayName");
        private static readonly FieldInfo FeatureSquareBorderField = AccessTools.Field(typeof(Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Abilities.CharInfoFeatureView), "m_SquareBorder");

        private static bool IsCleanParchmentMaterial(Material mat)
        {
            if (mat == null) return false;
            string n = mat.name ?? "";
            return !n.Contains("Outline") && !n.Contains("Glow") && !n.Contains("Shadow") && !n.Contains("Underlay");
        }

        private static void TrySetBodyFont(NativeUiTemplates t, TextMeshProUGUI tmp)
        {
            if (tmp == null || tmp.font == null) return;
            if (t.BodyFont == null) t.BodyFont = tmp.font;
            if (t.BodyFontMaterial == null)
            {
                if (IsCleanParchmentMaterial(tmp.fontSharedMaterial))
                    t.BodyFontMaterial = tmp.fontSharedMaterial;
                else if (tmp.font.material != null)
                    t.BodyFontMaterial = tmp.font.material;
            }
        }

        internal static void PopulateFromScene(Transform windowsRoot, NativeUiTemplates t)
        {
            if (windowsRoot == null || t == null) return;

            var top = windowsRoot.Find("ServiceWindowMenuPCView/Top");
            if (t.MenuBarTemplate == null)
                t.MenuBarTemplate = windowsRoot.Find("ServiceWindowMenuPCView")?.gameObject;
            if (t.MenuButtonTemplate == null)
                t.MenuButtonTemplate = (top?.Find("Spellbook") ?? top?.Find("Map"))?.gameObject;
            if (t.CloseButtonTemplate == null)
                t.CloseButtonTemplate = top?.Find("Close")?.gameObject;
            if (t.CloseButtonSprite == null && t.CloseButtonTemplate != null)
            {
                var closeImg = t.CloseButtonTemplate.GetComponent<Image>()
                    ?? t.CloseButtonTemplate.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null);
                t.CloseButtonSprite = closeImg?.sprite;
            }

            if (t.FramedButtonTemplate == null)
                t.FramedButtonTemplate = windowsRoot.Find("InventoryPCView/Inventory/SmartItemButton/FrameImage")?.gameObject;

            if (t.SelectedGlowTemplate == null)
                t.SelectedGlowTemplate = windowsRoot.Find("InventoryPCView/Inventory/Stash/StashContainer/PC_FilterBlock/FilterPCView/SwitchBar/All/Selected")?.gameObject;

            // 0. Extract native Metamagic Borders & Colors directly from BlueprintRoot.Instance.UIRoot.SpellBookColors
            var spellBookColors = BlueprintRoot.Instance?.UIRoot?.SpellBookColors;
            if (spellBookColors != null)
            {
                if (t.BorderSprites == null && spellBookColors.Borders != null && spellBookColors.Borders.Length > 0)
                    t.BorderSprites = spellBookColors.Borders;
                if (t.BorderColors == null && spellBookColors.Colors != null && spellBookColors.Colors.Length > 0)
                    t.BorderColors = spellBookColors.Colors;
            }

            // 0b. Extract opaque parchment background from ServiceWindowsPCView/Background
            if (t.ParchmentBgSprite == null && windowsRoot.parent != null)
            {
                var bgImg = windowsRoot.parent.GetComponentsInChildren<Image>(true)
                    .FirstOrDefault(i => i.sprite != null &&
                        (i.gameObject.name.Contains("Background") || i.gameObject.name.Contains("Parchment") || i.sprite.name.Contains("Parchment") || i.sprite.name.Contains("Book")) &&
                        !i.sprite.name.Contains("FrameIcon") && !i.sprite.name.Contains("IconSpell"));
                if (bgImg != null)
                    t.ParchmentBgSprite = bgImg.sprite;
            }

            var swPcView = windowsRoot.GetComponentInParent<ServiceWindowsPCView>();

            // 1. Extract from CharacterInfoPCView (always present inside ServiceWindowsPCView)
            var charInfoView = swPcView != null
                ? CharInfoField?.GetValue(swPcView) as Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.CharacterInfoPCView
                : windowsRoot.GetComponentInChildren<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.CharacterInfoPCView>(true);
            if (charInfoView != null)
            {
                if (t.SubTabButtonTemplate == null)
                {
                    var menuEntity = charInfoView.GetComponentInChildren<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Menu.CharInfoMenuEntityView>(true);
                    if (menuEntity != null)
                        t.SubTabButtonTemplate = menuEntity.gameObject;
                }

                // Clean body font & material from CharInfoFeatureView / CharInfoSkillPCView
                var featureView = charInfoView.GetComponentInChildren<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Abilities.CharInfoFeatureView>(true);
                if (featureView != null)
                {
                    TrySetBodyFont(t, FeatureDisplayNameField?.GetValue(featureView) as TextMeshProUGUI);
                    if (t.CardBgSprite == null)
                    {
                        var fImg = featureView.GetComponent<Image>()
                            ?? featureView.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null && (i.gameObject.name.Contains("Back") || i.gameObject.name.Contains("BG") || i.type == Image.Type.Sliced));
                        t.CardBgSprite = fImg?.sprite;
                    }
                    if (t.IconFrameSprite == null)
                        t.IconFrameSprite = (FeatureSquareBorderField?.GetValue(featureView) as Image)?.sprite;
                }

                if (t.BodyFont == null)
                {
                    var skillView = charInfoView.GetComponentInChildren<Kingmaker.UI.MVVM._PCView.ServiceWindows.CharacterInfo.Sections.Skills.CharInfoSkillView>(true);
                    if (skillView != null)
                        TrySetBodyFont(t, skillView.GetComponentInChildren<TextMeshProUGUI>(true));
                }

                // Native parchment ribbon section header (e.g. Skills / Abilities header)
                if (t.SectionHeaderSprite == null)
                {
                    var skillsBlock = CharInfoSkillsField?.GetValue(charInfoView) as MonoBehaviour;
                    var skillsLbl = skillsBlock != null ? SkillsLabelField?.GetValue(skillsBlock) as TextMeshProUGUI : null;
                    if (skillsLbl != null)
                    {
                        var hdrImg = skillsLbl.transform.parent?.GetComponent<Image>()
                            ?? skillsLbl.transform.parent?.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null);
                        if (hdrImg != null && hdrImg.sprite != null)
                        {
                            t.SectionHeaderSprite = hdrImg.sprite;
                            t.SectionHeaderColor = hdrImg.color;
                        }
                    }
                }

                // Native ScrollRectExtended with WotR scrollbar
                if (t.ScrollRectTemplate == null)
                {
                    var abilitiesView = CharInfoAbilitiesField?.GetValue(charInfoView) as MonoBehaviour;
                    var sr = abilitiesView?.GetComponentInChildren<ScrollRectExtended>(true)
                        ?? charInfoView.GetComponentInChildren<ScrollRectExtended>(true);
                    if (sr != null)
                        t.ScrollRectTemplate = sr.gameObject;
                }
            }

            // 2. Extract from SpellbookPCView (always present inside ServiceWindowsPCView)
            var sbView = swPcView != null ? SpellbookField?.GetValue(swPcView) as SpellbookPCView : windowsRoot.GetComponentInChildren<SpellbookPCView>(true);
            if (sbView != null)
            {
                if (t.BorderSprites == null && BorderSpritesField != null)
                {
                    var borderView = sbView.GetComponentInChildren<SpellbookBorderEntityView>(true);
                    if (borderView != null)
                        t.BorderSprites = BorderSpritesField.GetValue(borderView) as Sprite[];
                }
                if (t.MixerSlotPrefab == null && MixerSlotField != null)
                {
                    var selector = sbView.GetComponentInChildren<SpellbookMetamagicSelectorPCView>(true);
                    if (selector != null)
                        t.MixerSlotPrefab = (MixerSlotField.GetValue(selector) as SpellbookMixerSlotPCView)?.gameObject;
                }

                // Prefer SpellbookMetamagicMixerPCView.m_WriteSpellButton for native metamagic button styling
                if (t.NativeButtonSprite == null && WriteSpellButtonField != null)
                {
                    var mixerView = sbView.GetComponentInChildren<SpellbookMetamagicMixerPCView>(true);
                    var writeBtn = mixerView != null ? WriteSpellButtonField.GetValue(mixerView) as OwlcatButton : null;
                    if (writeBtn != null)
                    {
                        var btnImg = writeBtn.GetComponent<Image>()
                            ?? writeBtn.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null);
                        if (btnImg?.sprite != null && !(btnImg.sprite.name ?? "").Contains("HudLog"))
                        {
                            t.NativeButtonSprite = btnImg.sprite;
                            t.NativeButtonColor = btnImg.color;
                        }
                        var btnTmp = writeBtn.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (btnTmp != null)
                        {
                            t.ButtonFont = btnTmp.font;
                            t.ButtonFontMaterial = IsCleanParchmentMaterial(btnTmp.fontSharedMaterial)
                                ? btnTmp.fontSharedMaterial
                                : btnTmp.font?.material;
                            t.NativeButtonTextColor = btnTmp.color;
                        }
                    }
                }

                if (t.NativeButtonSprite == null && MetamagicButtonField != null)
                {
                    var metaBtn = MetamagicButtonField.GetValue(sbView) as OwlcatButton;
                    if (metaBtn != null)
                    {
                        var btnImg = metaBtn.GetComponent<Image>()
                            ?? metaBtn.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null);
                        if (btnImg?.sprite != null && !(btnImg.sprite.name ?? "").Contains("HudLog"))
                        {
                            t.NativeButtonSprite = btnImg.sprite;
                            t.NativeButtonColor = btnImg.color;
                        }
                        var btnTmp = metaBtn.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (btnTmp != null)
                        {
                            if (t.ButtonFont == null) t.ButtonFont = btnTmp.font;
                            if (t.ButtonFontMaterial == null)
                                t.ButtonFontMaterial = IsCleanParchmentMaterial(btnTmp.fontSharedMaterial)
                                    ? btnTmp.fontSharedMaterial
                                    : btnTmp.font?.material;
                            if (t.NativeButtonSprite != null)
                                t.NativeButtonTextColor = btnTmp.color;
                        }
                    }
                }
                if (t.ModalWindowSprite == null && MetamagicContainerField != null)
                {
                    var metaContainer = MetamagicContainerField.GetValue(sbView) as FadeAnimator;
                    if (metaContainer != null)
                    {
                        var bgImg = metaContainer.GetComponent<Image>()
                            ?? metaContainer.GetComponentsInChildren<Image>(true).FirstOrDefault(i =>
                                i.sprite != null && i.type == Image.Type.Sliced &&
                                !i.sprite.name.Contains("FrameIcon") && !i.sprite.name.Contains("IconSpell"));
                        t.ModalWindowSprite = bgImg?.sprite;
                    }
                }
                if (KnownSpellsViewField != null && KnownSpellItemField != null)
                {
                    var knownView = KnownSpellsViewField.GetValue(sbView) as SpellbookKnownSpellsPCView;
                    var knownItem = knownView != null ? KnownSpellItemField.GetValue(knownView) as SpellbookKnownSpellPCView : null;
                    if (knownItem != null)
                    {
                        TrySetBodyFont(t, KnownSpellLabelField?.GetValue(knownItem) as TextMeshProUGUI);
                        if (t.CardBgSprite == null)
                            t.CardBgSprite = (KnownSpellBgField?.GetValue(knownItem) as Image)?.sprite;
                        if (t.IconFrameSprite == null)
                            t.IconFrameSprite = (KnownSpellFrameField?.GetValue(knownItem) as Image)?.sprite;
                    }
                }
                if (t.ScrollRectTemplate == null)
                {
                    var sr = sbView.GetComponentInChildren<ScrollRectExtended>(true);
                    if (sr != null)
                        t.ScrollRectTemplate = sr.gameObject;
                }
            }

            // 3. Extract WindowContainer from CharacterVisualSettingsAdvancedPCView (inside InventoryPCView)
            if (t.ModalWindowSprite == null)
            {
                var vsView = windowsRoot.GetComponentInChildren<Kingmaker.UI.MVVM._PCView.ServiceWindows.Inventory.VisualSettings.CharacterVisualSettingsAdvancedPCView>(true);
                var winTr = vsView?.transform.Find("WindowContainer");
                if (winTr != null)
                {
                    var winImg = winTr.GetComponent<Image>()
                        ?? winTr.GetComponentsInChildren<Image>(true).FirstOrDefault(i =>
                            i.sprite != null && i.type == Image.Type.Sliced &&
                            !i.sprite.name.Contains("FrameIcon") && !i.sprite.name.Contains("IconSpell"));
                    t.ModalWindowSprite = winImg?.sprite;
                }
            }

            // 4. Optional: Chargen FeatureSelectorView if present
            if (t.FeatureSelectorPrefab == null)
            {
                Transform fsTr =
                    Game.Instance?.UI?.Canvas?.transform.Find("ChargenPCView/ContentWrapper/DetailedViewZone/ChargenFeaturesDetailedPCView/FeatureSelectorPlace/FeatureSelectorView")
                    ?? Game.Instance?.UI?.GlobalMapCanvas?.transform.Find("ChargenPCView/ContentWrapper/DetailedViewZone/ChargenFeaturesDetailedPCView/FeatureSelectorPlace/FeatureSelectorView");

                if (fsTr != null)
                {
                    t.FeatureSelectorPrefab = fsTr.gameObject;
                    var selectorComp = fsTr.GetComponent<CharGenFeatureSelectorPCView>();
                    if (selectorComp != null && selectorComp.SlotPrefabs != null && selectorComp.SlotPrefabs.Count > 0)
                    {
                        t.FeatureCardPrefab = selectorComp.SlotPrefabs[0]?.gameObject;
                        if (t.FeatureCardPrefab != null)
                        {
                            if (t.CardBgSprite == null)
                            {
                                var cardImg = t.FeatureCardPrefab.GetComponent<Image>()
                                    ?? t.FeatureCardPrefab.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.sprite != null && i.gameObject.name.Contains("Back"));
                                t.CardBgSprite = cardImg?.sprite;
                            }
                            var cardTmp = t.FeatureCardPrefab.GetComponentInChildren<TextMeshProUGUI>(true);
                            TrySetBodyFont(t, cardTmp);
                        }
                    }

                    t.HeaderH2Prefab = fsTr.Find("HeaderH2")?.gameObject;
                    t.SearchInputPrefab = fsTr.Find("FeatureSearchView")?.gameObject
                        ?? fsTr.GetComponentInChildren<CharGenFeatureSearchPCView>(true)?.gameObject;
                }
            }

            // 5. Fallback for fonts (never use MenuButtonTemplate's glow/outline material for body text)
            if (t.BodyFont == null && t.MenuButtonTemplate != null)
            {
                var sampleTmp = t.MenuButtonTemplate.GetComponentInChildren<TextMeshProUGUI>(true);
                if (sampleTmp?.font != null)
                {
                    t.BodyFont = sampleTmp.font;
                    t.BodyFontMaterial = sampleTmp.font.material;
                }
            }
            if (t.BodyFont == null && TMP_Settings.defaultFontAsset != null)
            {
                t.BodyFont = TMP_Settings.defaultFontAsset;
                t.BodyFontMaterial = TMP_Settings.defaultFontAsset.material;
            }
            if (t.ButtonFont == null)
            {
                t.ButtonFont = t.BodyFont;
                t.ButtonFontMaterial = t.BodyFontMaterial;
            }

            LogDiagnostics(windowsRoot, t);
        }

        private static void LogDiagnostics(Transform windowsRoot, NativeUiTemplates t)
        {
            static string ObjName(UnityEngine.Object obj) => obj != null ? obj.name : "NULL";
            static string SpriteInfo(Sprite s) => s != null ? $"{s.name}(border={s.border})" : "NULL";

            string summary =
                $"[SpheresUI] TemplateDiag root={windowsRoot.name} | " +
                $"BodyFont={ObjName(t.BodyFont)}, BodyMat={ObjName(t.BodyFontMaterial)}(clean={IsCleanParchmentMaterial(t.BodyFontMaterial)}) | " +
                $"ButtonFont={ObjName(t.ButtonFont)}, ButtonMat={ObjName(t.ButtonFontMaterial)} | " +
                $"SubTab={ObjName(t.SubTabButtonTemplate)}, SectionHdr={SpriteInfo(t.SectionHeaderSprite)}, Scroll={ObjName(t.ScrollRectTemplate)} | " +
                $"BtnSprite={SpriteInfo(t.NativeButtonSprite)}, BtnColor={t.NativeButtonColor}, CloseSprite={SpriteInfo(t.CloseButtonSprite)} | " +
                $"CardBg={SpriteInfo(t.CardBgSprite)}, IconFrame={SpriteInfo(t.IconFrameSprite)}, ModalWin={SpriteInfo(t.ModalWindowSprite)}, ParchmentBg={SpriteInfo(t.ParchmentBgSprite)} | " +
                $"MixerSlot={ObjName(t.MixerSlotPrefab)}, Borders={(t.BorderSprites != null ? t.BorderSprites.Length.ToString() : "NULL")}, Colors={(t.BorderColors != null ? t.BorderColors.Length.ToString() : "NULL")} | " +
                $"FeatureSelector={ObjName(t.FeatureSelectorPrefab)}, FeatureCard={ObjName(t.FeatureCardPrefab)}, HeaderH2={ObjName(t.HeaderH2Prefab)}";

            if (summary == t.LastDiagSummary) return;
            t.LastDiagSummary = summary;
            SpheresUI.LogInfo(summary);
        }
    }

    // ---------- Native ServiceWindows Integration (VA2-style) ----------

    [HarmonyPatch(typeof(ServiceWindowsPCView))]
    internal static class SpheresServiceWindowsViewPatch
    {
        private static readonly FieldInfo MenuSelectorField = AccessTools.Field(typeof(ServiceWindowMenuPCView), "m_MenuSelector");
        private static readonly FieldInfo MenuEntitiesField = AccessTools.Field(typeof(ServiceWindowMenuSelectorPCView), "m_MenuEntities");
        private static readonly FieldInfo IsInitField = AccessTools.Field(typeof(ServiceWindowsPCView), "m_IsInit");
        private static readonly MethodInfo AddDisposableMethod = AccessTools.Method(typeof(ServiceWindowsPCView), "AddDisposable", new[] { typeof(IDisposable) });

        private static readonly ConditionalWeakTable<ServiceWindowsPCView, SpheresServicePagePCView> Pages =
            new ConditionalWeakTable<ServiceWindowsPCView, SpheresServicePagePCView>();

        [HarmonyPatch(nameof(ServiceWindowsPCView.Initialize))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void InitializePostfix(ServiceWindowsPCView __instance)
        {
            try
            {
                if (__instance == null) return;
                if (Pages.TryGetValue(__instance, out _)) return;

                var top = __instance.transform.Find("Background/Windows/ServiceWindowMenuPCView/Top");
                var templateBtn = top?.Find("Spellbook") ?? top?.Find("Map");
                if (top == null || templateBtn == null) return;

                // Clone top menu entity button for "魔域" AFTER VA2 clones oldbar -> newselectionbar,
                // so VA2's secondary bar never inherits an orphaned Spheres button.
                if (top.Find("Spheres") == null)
                {
                    var cloneBtn = UnityEngine.Object.Instantiate(templateBtn.gameObject, top);
                    cloneBtn.name = "Spheres";
                    cloneBtn.transform.localScale = Vector3.one;

                    // Keep "Spheres" before VA2's "Map(Clone)" ("Visual") button so m_MenuEntities indices
                    // match EntitiesCollection ([..., Spheres(51), Visual(50)] -> VA2's .Last() stays Visual).
                    var vaBtn = top.Find("Map(Clone)");
                    if (vaBtn != null)
                        cloneBtn.transform.SetSiblingIndex(vaBtn.GetSiblingIndex());

                    var closeTr = top.Find("Close");
                    if (closeTr != null) closeTr.SetAsLastSibling();

                    var labelTmp = cloneBtn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (labelTmp != null) labelTmp.text = "魔域";

                    var entityView = cloneBtn.GetComponent<ServiceWindowsMenuEntityPCView>();
                    var menuPcView = __instance.transform.Find("Background/Windows/ServiceWindowMenuPCView")?.GetComponent<ServiceWindowMenuPCView>();
                    var selector = menuPcView != null ? MenuSelectorField?.GetValue(menuPcView) as ServiceWindowMenuSelectorPCView : null;
                    var list = selector != null ? MenuEntitiesField?.GetValue(selector) as List<ServiceWindowsMenuEntityPCView> : null;
                    if (entityView != null && list != null && list.Count > 0 && !list.Contains(entityView))
                    {
                        int vaIdx = list.FindIndex(e => e != null && e.name == "Map(Clone)");
                        if (vaIdx >= 0)
                            list.Insert(vaIdx, entityView);
                        else
                            list.Add(entityView);
                    }

                    if (top is RectTransform topRt)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(topRt);
                }

                var windowsRoot = __instance.transform.Find("Background/Windows");
                if (windowsRoot == null) return;

                var t = new NativeUiTemplates();
                SpheresTemplateResolver.PopulateFromScene(windowsRoot, t);

                var pageGo = new GameObject("CotW_SpheresServicePage", typeof(RectTransform));
                pageGo.transform.SetParent(windowsRoot, false);
                var page = pageGo.AddComponent<SpheresServicePagePCView>();
                page.Initialize(windowsRoot, t);
                Pages.Add(__instance, page);
                SpheresUI.ActivePageView = page;
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresServiceWindowsViewPatch.Initialize failed: " + ex);
            }
        }

        [HarmonyPatch("BindViewImplementation")]
        [HarmonyPostfix]
        private static void BindPostfix(ServiceWindowsPCView __instance)
        {
            try
            {
                if (__instance == null || !Pages.TryGetValue(__instance, out var page)) return;
                SpheresUI.ActivePageView = page;

                var selectedUnitProp = Game.Instance?.SelectionCharacter?.SelectedUnit;
                if (selectedUnitProp != null)
                {
                    var disp = ObservableExtensions.Subscribe(selectedUnitProp, _ =>
                    {
                        if (page != null && page.gameObject.activeSelf)
                            page.Refresh();
                    });
                    AddDisposableMethod?.Invoke(__instance, new object[] { disp });
                }
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresServiceWindowsViewPatch.Bind failed: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(ServiceWindowsMenuVM), "CreateEntities")]
    internal static class SpheresMenuCreateEntitiesPatch
    {
        private static readonly FieldInfo EntitiesListField = AccessTools.Field(typeof(ServiceWindowsMenuVM), "m_EntitiesList");
        private static readonly MethodInfo AddDisposableMethod = AccessTools.Method(typeof(ServiceWindowsMenuVM), "AddDisposable", new[] { typeof(IDisposable) });

        [HarmonyPriority(Priority.First)]
        private static void Postfix(ServiceWindowsMenuVM __instance)
        {
            try
            {
                var list = EntitiesListField?.GetValue(__instance) as List<ServiceWindowsMenuEntityVM>;
                if (list == null) return;
                if (list.Any(e => e.ServiceWindowsType == SpheresUI.SpheresWindowType)) return;

                var entity = new ServiceWindowsMenuEntityVM(SpheresUI.SpheresWindowType);
                AddDisposableMethod?.Invoke(__instance, new object[] { entity });
                list.Add(entity);

                var prop = Game.Instance?.SelectionCharacter?.SelectedUnit;
                var unit = prop != null ? prop.Value.Value : null;
                entity.SetAvailable(unit?.Descriptor != null && SpheresRules.IsSpherecaster(unit.Descriptor));
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresMenuCreateEntitiesPatch failed: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(ServiceWindowsMenuVM), "OnUnitChanged")]
    internal static class SpheresMenuUnitChangedPatch
    {
        private static readonly FieldInfo EntitiesListField = AccessTools.Field(typeof(ServiceWindowsMenuVM), "m_EntitiesList");

        private static void Postfix(ServiceWindowsMenuVM __instance, UnitReference unitReference)
        {
            try
            {
                var list = EntitiesListField?.GetValue(__instance) as List<ServiceWindowsMenuEntityVM>;
                var entity = list?.FirstOrDefault(e => e.ServiceWindowsType == SpheresUI.SpheresWindowType);
                if (entity == null) return;
                var unit = unitReference.Value;
                entity.SetAvailable(unit?.Descriptor != null && SpheresRules.IsSpherecaster(unit.Descriptor));
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresMenuUnitChangedPatch failed: " + ex);
            }
        }
    }

    [HarmonyPatch(typeof(UIUtility), nameof(UIUtility.GetServiceWindowsLabel))]
    internal static class SpheresServiceWindowsLabelPatch
    {
        private static void Postfix(ServiceWindowsType type, ref string __result)
        {
            if (type == SpheresUI.SpheresWindowType)
                __result = "魔域";
        }
    }

    [HarmonyPatch(typeof(ServiceWindowsVM))]
    internal static class SpheresServiceWindowsVMPatch
    {
        [HarmonyPatch(MethodType.Constructor)]
        [HarmonyPostfix]
        private static void CtorPostfix(ServiceWindowsVM __instance)
        {
            SpheresUI.ActiveServiceWindowsVM = __instance;
        }

        [HarmonyPatch("DisposeImplementation")]
        [HarmonyPostfix]
        private static void DisposePostfix(ServiceWindowsVM __instance)
        {
            if (ReferenceEquals(SpheresUI.ActiveServiceWindowsVM, __instance))
                SpheresUI.ActiveServiceWindowsVM = null;
        }

        [HarmonyPatch("ShowWindow")]
        [HarmonyPostfix]
        private static void ShowWindowPostfix(ServiceWindowsVM __instance, ServiceWindowsType type)
        {
            SpheresUI.ActiveServiceWindowsVM = __instance;
            if (type == SpheresUI.SpheresWindowType)
                SpheresUI.ActivePageView?.ShowAndRefresh();
        }

        [HarmonyPatch("HideWindow")]
        [HarmonyPostfix]
        private static void HideWindowPostfix(ServiceWindowsType type)
        {
            if (type == SpheresUI.SpheresWindowType)
                SpheresUI.ActivePageView?.HidePage();
        }

        [HarmonyPatch("GetFullScreenUIType")]
        [HarmonyPostfix]
        private static void GetFullScreenUITypePostfix(ServiceWindowsType type, ref FullScreenUIType __result)
        {
            if (type == SpheresUI.SpheresWindowType)
                __result = FullScreenUIType.SpellBook;
        }
    }

    // Native SpellbookPCView integration: keep quick jump button "魔域工作台 (<hotkey>)"
    [HarmonyPatch(typeof(SpellbookPCView))]
    internal static class SpheresSpellbookViewPatch
    {
        private static readonly FieldInfo MetamagicButtonField = AccessTools.Field(typeof(SpellbookPCView), "m_MetamagicButton");
        private static readonly PropertyInfo ViewModelProp = AccessTools.Property(typeof(SpellbookPCView), "ViewModel");
        private static readonly MethodInfo AddDisposableMethod = AccessTools.Method(typeof(SpellbookPCView), "AddDisposable", new[] { typeof(IDisposable) });
        private static readonly ConditionalWeakTable<SpellbookPCView, OwlcatButton> WorkbenchButtons =
            new ConditionalWeakTable<SpellbookPCView, OwlcatButton>();
        private static readonly List<OwlcatButton> TrackedButtons = new List<OwlcatButton>();

        internal static void RefreshAllLabels()
        {
            string text = $"魔域工作台 ({SpheresHotkeySettings.FormatHotkey()})";
            for (int i = TrackedButtons.Count - 1; i >= 0; i--)
            {
                var btn = TrackedButtons[i];
                if (btn == null)
                {
                    TrackedButtons.RemoveAt(i);
                    continue;
                }
                var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = text;
            }
        }

        [HarmonyPatch(nameof(SpellbookPCView.Initialize))]
        [HarmonyPostfix]
        private static void InitializePostfix(SpellbookPCView __instance)
        {
            try
            {
                if (__instance == null || MetamagicButtonField == null) return;
                if (WorkbenchButtons.TryGetValue(__instance, out _)) return;

                var template = MetamagicButtonField.GetValue(__instance) as OwlcatButton;
                if (template == null) return;

                var cloneGo = UnityEngine.Object.Instantiate(template.gameObject, __instance.transform);
                cloneGo.name = "CotW_SpheresWorkbenchButton";

                if (cloneGo.transform is RectTransform rt)
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-90f, -24f);
                }

                var label = cloneGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = $"魔域工作台 ({SpheresHotkeySettings.FormatHotkey()})";

                var btn = cloneGo.GetComponent<OwlcatButton>();
                if (btn == null)
                {
                    UnityEngine.Object.Destroy(cloneGo);
                    return;
                }

                btn.OnLeftClick.RemoveAllListeners();
                ObservableExtensions.Subscribe(btn.OnLeftClickAsObservable(), _ => SpheresUI.Open());
                cloneGo.SetActive(false);
                WorkbenchButtons.Add(__instance, btn);
                TrackedButtons.Add(btn);
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresSpellbookViewPatch.Initialize failed: " + ex);
            }
        }

        [HarmonyPatch("BindViewImplementation")]
        [HarmonyPostfix]
        private static void BindPostfix(SpellbookPCView __instance)
        {
            try
            {
                if (__instance == null || !WorkbenchButtons.TryGetValue(__instance, out var btn) || btn == null) return;
                var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = $"魔域工作台 ({SpheresHotkeySettings.FormatHotkey()})";
                var vmObj = ViewModelProp?.GetValue(__instance);
                var unitDescObj = vmObj?.GetType().GetProperty("UnitDescriptor")?.GetValue(vmObj) as IObservable<UnitDescriptor>;
                if (unitDescObj == null)
                {
                    btn.gameObject.SetActive(false);
                    return;
                }

                var disp = ObservableExtensions.Subscribe(unitDescObj, desc =>
                {
                    bool show = desc != null && SpheresRules.IsSpherecaster(desc);
                    btn.gameObject.SetActive(show);
                });
                AddDisposableMethod?.Invoke(__instance, new object[] { disp });
            }
            catch (Exception ex)
            {
                SpheresUI.LogError("SpheresSpellbookViewPatch.Bind failed: " + ex);
            }
        }
    }
}
