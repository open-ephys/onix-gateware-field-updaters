namespace OnixHubUpdater
{
    /// <summary>
    /// Command-line switches for recovery and development. None is needed for a
    /// normal update.
    /// </summary>
    /// <param name="PoweredExternally">--external-power: the headstage has its
    /// own supply, so the updater never powers the port.</param>
    /// <param name="AllowAnyFirmwareVersion">--allow-any-version: write
    /// firmware even if it is not newer than the headstage's.</param>
    /// <param name="VirtualHub">--virtual-hub, in Debug builds only: simulate a
    /// headstage instead of using hardware.</param>
    internal sealed record UpdaterOptions(
        bool PoweredExternally = false,
        bool AllowAnyFirmwareVersion = false,
        bool VirtualHub = false)
    {
        public const string ExternalPowerSwitch = "--external-power";
        public const string AllowAnyVersionSwitch = "--allow-any-version";
        public const string VirtualHubSwitch = "--virtual-hub";

        /// <summary>
        /// Parses the command line. Unknown arguments are an error rather than
        /// ignored: a mistyped --external-power would otherwise power the port
        /// of a headstage that has its own supply.
        /// </summary>
        public static bool TryParse(string[] args, out UpdaterOptions options, out string error)
        {
            options = new();
            error = string.Empty;
            foreach (var arg in args)
            {
                if (Is(arg, ExternalPowerSwitch))
                {
                    options = options with { PoweredExternally = true };
                }
                else if (Is(arg, AllowAnyVersionSwitch))
                {
                    options = options with { AllowAnyFirmwareVersion = true };
                }
#if DEBUG
                else if (Is(arg, VirtualHubSwitch))
                {
                    options = options with { VirtualHub = true };
                }
#endif
                else
                {
                    error = $"Unknown argument: {arg}\n\nValid arguments:\n" +
                        $"{ExternalPowerSwitch}: the headstage has its own supply, so the port is not powered\n" +
                        $"{AllowAnyVersionSwitch}: write firmware even if it is not newer than the headstage's";
#if DEBUG
                    error += $"\n{VirtualHubSwitch}: simulate a headstage (Debug builds only)";
#endif
                    return false;
                }
            }
            return true;
        }

        static bool Is(string arg, string name) => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Text to add to the window title, so that a switch in effect is
        /// visible.
        /// </summary>
        public string TitleSuffix
        {
            get
            {
                var notes = new List<string>();
                if (PoweredExternally) notes.Add("headstage powered externally");
                if (AllowAnyFirmwareVersion) notes.Add("any firmware version allowed");
                if (VirtualHub) notes.Add("simulated headstage");
                return notes.Count == 0 ? string.Empty : $" ({string.Join(", ", notes)})";
            }
        }
    }
}
