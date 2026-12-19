using HarmonyLib;
using KMod;
using Newtonsoft.Json;
using PeterHan.PLib.Core;
using PeterHan.PLib.Database;
using PeterHan.PLib.Options;
using UnityEngine;

namespace RadPillThreshold
{
    [JsonObject(MemberSerialization.OptIn)]
    [ModInfo("https://github.com/amelia-fresse/oni-better-rad-pill")]
    public class BetterRadPillsModSettings
    {
        public const float VanillaIngestTime = 10f;

        // No longer shown in the options dialog: the threshold is now set per save in the
        // Radiation Overlay. Kept as the starting value for saves that don't have one yet.
        [JsonProperty]
        public float Rads { get; set; } = 75f;

        [Option("RadPillThreshold.STRINGS.OPTIONS.INGESTTIME.NAME", "RadPillThreshold.STRINGS.OPTIONS.INGESTTIME.TOOLTIP")]
        [Limit(1, 10)]
        [JsonProperty]
        public float IngestTime { get; set; } = 1f;

        // Settings from v1.0 had an on/off "FasterAnim" switch (1s vs 10s). Read it once to migrate, never write it back.
        [JsonProperty("FasterAnim", NullValueHandling = NullValueHandling.Ignore)]
        private bool? legacyFasterAnim;

        /// <summary>Converts a v1.0 config in place. Returns true if anything changed.</summary>
        internal bool MigrateLegacy()
        {
            if (legacyFasterAnim == null)
                return false;
            IngestTime = legacyFasterAnim.Value ? 1f : VanillaIngestTime;
            legacyFasterAnim = null;
            return true;
        }
    }

    public sealed class BetterRadPills : UserMod2
    {
        public static BetterRadPillsModSettings Settings { get; private set; } = new BetterRadPillsModSettings();

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            PUtil.InitLibrary(false);
            new PLocalization().RegisterFromCallingClass();
            new POptions().RegisterOptions(this, typeof(BetterRadPillsModSettings));
            ReloadSettings();
        }

        /// <summary>Options are edited from the main menu, so re-read them each time a game is loaded.</summary>
        internal static void ReloadSettings()
        {
            var settings = POptions.ReadSettings<BetterRadPillsModSettings>() ?? new BetterRadPillsModSettings();
            if (settings.MigrateLegacy())
                POptions.WriteSettings(settings);
            Settings = settings;
        }
    }

    internal static class RadPill
    {
        public static bool Is(MedicinalPillWorkable workable) =>
            workable != null && workable.pill != null && workable.pill.info.id == BasicRadPillConfig.ID;

        public static bool IsBelowThreshold(GameObject dupe)
        {
            var data = RadPillThresholdData.Instance;
            if (dupe == null || data == null || !data.ThresholdEnabled)
                return false;
            var rads = Db.Get().Amounts.RadiationBalance.Lookup(dupe);
            return rads != null && rads.value < data.Threshold;
        }
    }

    [HarmonyPatch(typeof(Game), "OnPrefabInit")]
    public static class Game_OnPrefabInit_Patch
    {
        public static void Postfix() => BetterRadPills.ReloadSettings();
    }

    /// <summary>
    /// Adds a dedicated chore precondition, so the errand list and hover text explain why a
    /// Duplicant is not taking a Rad Pill.
    /// </summary>
    [HarmonyPatch(typeof(TakeMedicineChore), MethodType.Constructor, typeof(MedicinalPillWorkable))]
    public static class TakeMedicineChore_Constructor_Patch
    {
        private static readonly Chore.PreconditionFn AboveThreshold =
            (ref Chore.Precondition.Context context, object data) => !RadPill.IsBelowThreshold(context.consumerState.gameObject);

        public static void Postfix(TakeMedicineChore __instance, MedicinalPillWorkable master)
        {
            if (!RadPill.Is(master))
                return;

            __instance.AddPrecondition(new Chore.Precondition
            {
                id = "BetterRadPill.AboveRadThreshold",
                description = STRINGS.PRECONDITIONS.BELOW_RAD_THRESHOLD.ToString(),
                fn = AboveThreshold,
            }, master);
        }
    }

    [HarmonyPatch(typeof(MedicinalPillWorkable), "OnSpawn")]
    public static class MedicinalPillWorkable_OnSpawn_Patch
    {
        public static void Postfix(MedicinalPillWorkable __instance)
        {
            if (RadPill.Is(__instance))
                __instance.SetWorkTime(BetterRadPills.Settings.IngestTime);
        }
    }
}
