namespace CSHubUpdater
{
    /// <summary>
    /// Command-line switches for recovery and development. Neither is needed
    /// for a normal update.
    /// </summary>
    /// <param name="PoweredExternally">--external-power: the headstage has its
    /// own supply, so the updater never powers the port.</param>
    /// <param name="AllowAnyFirmwareVersion">--allow-any-version: write
    /// firmware even if it is not newer than the headstage's.</param>
    internal sealed record UpdaterOptions(bool PoweredExternally = false, bool AllowAnyFirmwareVersion = false)
    {
        public const string ExternalPowerSwitch = "--external-power";
        public const string AllowAnyVersionSwitch = "--allow-any-version";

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
                if (string.Equals(arg, ExternalPowerSwitch, StringComparison.OrdinalIgnoreCase))
                {
                    options = options with { PoweredExternally = true };
                }
                else if (string.Equals(arg, AllowAnyVersionSwitch, StringComparison.OrdinalIgnoreCase))
                {
                    options = options with { AllowAnyFirmwareVersion = true };
                }
                else
                {
                    error = $"Unknown argument: {arg}\n\nValid arguments:\n" +
                        $"{ExternalPowerSwitch}: the headstage has its own supply, so the port is not powered\n" +
                        $"{AllowAnyVersionSwitch}: write firmware even if it is not newer than the headstage's";
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Text to add to window titles, so that a switch in effect is visible.
        /// </summary>
        public string TitleSuffix
        {
            get
            {
                var notes = new List<string>();
                if (PoweredExternally) notes.Add("headstage powered externally");
                if (AllowAnyFirmwareVersion) notes.Add("any firmware version allowed");
                return notes.Count == 0 ? string.Empty : $" ({string.Join(", ", notes)})";
            }
        }
    }
}
