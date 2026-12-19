namespace RadPillThreshold
{
    /// <summary>
    /// Translatable strings. Keys are generated from the class path, e.g.
    /// "RadPillThreshold.STRINGS.OVERLAY.UNITS". Translations live in translations/&lt;code&gt;.po.
    /// </summary>
    public static class STRINGS
    {
        public static class OPTIONS
        {
            public static class INGESTTIME
            {
                public static LocString NAME = "Pill swallow time (s)";
                public static LocString TOOLTIP = "How many seconds a Duplicant spends swallowing a Rad Pill. The base game uses 10 seconds.";
            }
        }

        /// <summary>Threshold widget in the Radiation Overlay legend.</summary>
        public static class OVERLAY
        {
            public static LocString THRESHOLD_PREFIX = "Rad Pills At:";
            public static LocString UNITS = "Rads";
            public static LocString TOOLTIP = "Duplicants only take a Rad Pill once they have at least {Rads}.";
            public static LocString TOOLTIP_DISABLED = "Rad Pill threshold disabled: Duplicants take Rad Pills at any radiation level.";
        }

        public static class PRECONDITIONS
        {
            public static LocString BELOW_RAD_THRESHOLD = "Not enough rads for a Rad Pill (threshold set in the Radiation Overlay)";
        }
    }
}
