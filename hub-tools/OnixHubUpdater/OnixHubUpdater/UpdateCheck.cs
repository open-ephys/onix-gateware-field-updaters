namespace OnixHubUpdater
{
    /// <summary>
    /// Whether a firmware file may be written to the connected headstage, and
    /// a message that says why or why not.
    /// </summary>
    internal sealed record UpdateCheck(bool CanWrite, string Message)
    {
        /// <param name="flashIncomplete">The last write to this headstage did
        /// not finish, so its flash must be written again even with the version
        /// it reports. An older version still needs allowAnyVersion.</param>
        public static UpdateCheck Evaluate(IHubBitFile file, IHubConnection hub, bool allowAnyVersion, bool flashIncomplete = false)
        {
            string fileVersion = HubTypes.FormatVersion(file.FwVer);
            string hubVersion = HubTypes.FormatVersion(hub.FwVersion);

            if (file.HubId != hub.HubId)
            {
                return new(false, $"This file is for {HubTypes.Name(file.HubId)}, but the headstage is " +
                    $"{HubTypes.Name(hub.HubId)}. Choose a file for {HubTypes.Name(hub.HubId)}.");
            }

            if (file.HwRevision != hub.HwRevision)
            {
                return new(false, $"This file is for hardware revision {HubTypes.FormatVersion(file.HwRevision)}, " +
                    $"but the headstage is revision {HubTypes.FormatVersion(hub.HwRevision)}.");
            }

            if (flashIncomplete && file.FwVer >= hub.FwVersion)
            {
                return new(true, $"The last write did not finish. Ready to write firmware {fileVersion}.");
            }

            // NB: A headstage running its backup image needs its main image
            // rewritten, whatever version that image reports
            if (hub.SafeFirmware)
            {
                return new(true, $"The headstage is running its backup image. Ready to write firmware {fileVersion} " +
                    "to its main image.");
            }

            if (file.FwVer <= hub.FwVersion)
            {
                if (allowAnyVersion)
                {
                    return new(true, $"Ready to write firmware {fileVersion} over {hubVersion} (any version allowed).");
                }
                return new(false, file.FwVer == hub.FwVersion
                    ? $"The headstage already has firmware {hubVersion}, the version in this file."
                    : $"The headstage has firmware {hubVersion}, which is newer than this file's {fileVersion}.");
            }

            return new(true, $"Ready to update the firmware from {hubVersion} to {fileVersion}.");
        }
    }
}
