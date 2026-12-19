using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using PeterHan.PLib.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RadPillThreshold
{
    /// <summary>
    /// Per-save Rad Pill threshold, stored on the SaveGame object like the base game's
    /// disinfect threshold. Saves made without the mod simply lack this component; if the mod
    /// is removed, the game skips the unknown component when loading.
    /// </summary>
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class RadPillThresholdData : KMonoBehaviour
    {
        public const float MaxRads = 900f;
        private const float Unset = -1f;

        public static RadPillThresholdData Instance { get; private set; }

        [Serialize]
        private float threshold = Unset;

        [Serialize]
        private bool thresholdEnabled = true;

        public float Threshold
        {
            get => threshold;
            set => threshold = Mathf.Clamp(Mathf.Round(value), 0f, MaxRads);
        }

        public bool ThresholdEnabled
        {
            get => thresholdEnabled;
            set => thresholdEnabled = value;
        }

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Instance = this;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // First load of this save with the mod: seed from the old global setting.
            if (threshold < 0f)
                Threshold = BetterRadPills.Settings.Rads;
        }

        protected override void OnCleanUp()
        {
            if (Instance == this)
                Instance = null;
            base.OnCleanUp();
        }
    }

    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    public static class SaveGame_OnPrefabInit_Patch
    {
        public static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<RadPillThresholdData>();
    }

    /// <summary>
    /// Drives a copy of the germ overlay's disinfect threshold widget, wired to the Rad Pill
    /// threshold instead. The copied DisinfectThresholdDiagram stays disabled and is only used
    /// to reach its child widgets.
    /// </summary>
    public sealed class RadThresholdDiagram : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, KNumberInputField> InputField =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, KNumberInputField>("inputField");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, KSlider> Slider =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, KSlider>("slider");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, LocText> MinLabel =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, LocText>("minLabel");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, LocText> MaxLabel =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, LocText>("maxLabel");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, LocText> UnitsLabel =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, LocText>("unitsLabel");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, LocText> ThresholdPrefix =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, LocText>("thresholdPrefix");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, ToolTip> TooltipRef =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, ToolTip>("toolTip");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, KToggle> ToggleRef =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, KToggle>("toggle");
        private static readonly AccessTools.FieldRef<DisinfectThresholdDiagram, Image> DisabledImage =
            AccessTools.FieldRefAccess<DisinfectThresholdDiagram, Image>("disabledImage");

        private KNumberInputField inputField;
        private KSlider slider;
        private Image disabledImage;

        private void Start()
        {
            var source = GetComponent<DisinfectThresholdDiagram>();
            var data = RadPillThresholdData.Instance;
            if (source == null || data == null)
            {
                gameObject.SetActive(false);
                return;
            }
            source.enabled = false;

            inputField = InputField(source);
            slider = Slider(source);
            disabledImage = DisabledImage(source);
            var toolTip = TooltipRef(source);
            var toggle = ToggleRef(source);

            inputField.minValue = 0f;
            inputField.maxValue = RadPillThresholdData.MaxRads;
            inputField.decimalPlaces = 0;
            inputField.currentValue = data.Threshold;
            inputField.SetDisplayValue(data.Threshold.ToString());
            inputField.onEndEdit += () => SetThreshold(inputField.currentValue, updateSlider: true);
            inputField.Activate();

            slider.minValue = 0f;
            slider.maxValue = RadPillThresholdData.MaxRads;
            slider.wholeNumbers = true;
            slider.value = data.Threshold;
            slider.onDrag += FromSlider;
            slider.onPointerDown += FromSlider;
            slider.onMove += FromSlider;
            slider.onReleaseHandle += FromSlider;

            UnitsLabel(source).SetText(STRINGS.OVERLAY.UNITS);
            MinLabel(source).SetText("0");
            MaxLabel(source).SetText(RadPillThresholdData.MaxRads.ToString());
            ThresholdPrefix(source).SetText(STRINGS.OVERLAY.THRESHOLD_PREFIX);

            toolTip.OnToolTip = () =>
            {
                toolTip.ClearMultiStringTooltip();
                var current = RadPillThresholdData.Instance;
                string text = current != null && current.ThresholdEnabled
                    ? STRINGS.OVERLAY.TOOLTIP.ToString().Replace("{Rads}", GameUtil.GetFormattedRads(current.Threshold))
                    : STRINGS.OVERLAY.TOOLTIP_DISABLED.ToString();
                toolTip.AddMultiStringTooltip(text, null);
                return "";
            };

            toggle.isOn = data.ThresholdEnabled;
            disabledImage.gameObject.SetActive(!data.ThresholdEnabled);
            toggle.onValueChanged += OnToggle;
        }

        private void FromSlider() => SetThreshold(slider.value, updateSlider: false);

        private void SetThreshold(float value, bool updateSlider)
        {
            var data = RadPillThresholdData.Instance;
            if (data == null)
                return;
            data.Threshold = value;
            inputField.currentValue = data.Threshold;
            inputField.SetDisplayValue(data.Threshold.ToString());
            if (updateSlider)
                slider.value = data.Threshold;
        }

        private void OnToggle(bool on)
        {
            var data = RadPillThresholdData.Instance;
            if (data == null)
                return;
            data.ThresholdEnabled = on;
            disabledImage.gameObject.SetActive(!on);
        }
    }

    /// <summary>Never let the base game's logic run on our copy, or it would write the germ threshold.</summary>
    [HarmonyPatch(typeof(DisinfectThresholdDiagram), "Start")]
    public static class DisinfectThresholdDiagram_Start_Patch
    {
        public static bool Prefix(DisinfectThresholdDiagram __instance) =>
            __instance.GetComponent<RadThresholdDiagram>() == null;
    }

    /// <summary>Adds the threshold widget to the Radiation Overlay legend.</summary>
    [HarmonyPatch(typeof(OverlayLegend), "OnSpawn")]
    public static class OverlayLegend_OnSpawn_Patch
    {
        private static readonly AccessTools.FieldRef<OverlayLegend, List<OverlayLegend.OverlayInfo>> OverlayInfoList =
            AccessTools.FieldRefAccess<OverlayLegend, List<OverlayLegend.OverlayInfo>>("overlayInfoList");

        public static void Postfix(OverlayLegend __instance)
        {
            if (OverlayLegend.Instance != __instance)
                return;

            var infos = OverlayInfoList(__instance);
            if (infos == null)
            {
                PUtil.LogWarning("Better Rad Pill: overlay legend has no entries; the threshold will not appear in the Radiation Overlay.");
                return;
            }
            var disease = infos.Find(info => info.mode == OverlayModes.Disease.ID);
            var germDiagram = disease?.diagrams?.Find(d => d != null && d.GetComponent<DisinfectThresholdDiagram>() != null);
            if (germDiagram == null)
            {
                PUtil.LogWarning("Better Rad Pill: could not find the Germ Overlay threshold widget (germ legend found: {0}, diagrams: {1}); the threshold will not appear in the Radiation Overlay."
                    .F(disease != null, disease?.diagrams?.Count ?? 0));
                return;
            }

            // The base game has no legend for the Radiation Overlay: add one that only holds our widget.
            var radiation = infos.Find(info => info.mode == OverlayModes.Radiation.ID);
            if (radiation == null)
            {
                radiation = new OverlayLegend.OverlayInfo
                {
                    name = Strings.Get("STRINGS.UI.OVERLAYS.RADIATION.NAME"),
                    mode = OverlayModes.Radiation.ID,
                    infoUnits = new List<OverlayLegend.OverlayInfoUnit>(),
                    isProgrammaticallyPopulated = true,
                };
                infos.Add(radiation);
            }
            if (radiation.diagrams == null)
                radiation.diagrams = new List<GameObject>();
            if (radiation.diagrams.Exists(d => d != null && d.GetComponent<RadThresholdDiagram>() != null))
                return;

            // The template lives under an inactive holder so it never runs; copies made by the
            // legend are created active under the legend and run RadThresholdDiagram.Start.
            var holder = new GameObject("BetterRadPillTemplates");
            holder.SetActive(false);
            holder.transform.SetParent(__instance.transform, false);
            var template = Object.Instantiate(germDiagram, holder.transform, false);
            template.name = "RadPillThresholdDiagram";
            template.GetComponent<DisinfectThresholdDiagram>().enabled = false;
            template.AddComponent<RadThresholdDiagram>();
            radiation.diagrams.Add(template);
        }
    }
}
