
namespace OnixHubUpdater
{
    public interface IHubConnection : IDisposable
    {
        ushort FwVersion { get; }
        ushort HubId { get; }
        ushort HwRevision { get; }
        double Voltage { get; }
        bool SafeFirmware { get; }
        ushort SafeFwVersion { get; }

        /// <summary>
        /// Whether the port's link to the headstage is up.
        /// </summary>
        bool CheckLinkState();

        /// <summary>
        /// Whether the headstage has its own supply, so the port does not
        /// power it and cannot restart it.
        /// </summary>
        bool PoweredExternally { get; }

        /// <summary>
        /// Whether the hub starts from a backup image when its main image is
        /// incomplete, so that it can be power-cycled after a failed write.
        /// </summary>
        bool HasBackupImage { get; }

        /// <summary>
        /// Reads the hub's identity and firmware versions again.
        /// </summary>
        void ReadInfo();

        /// <summary>
        /// Loads the link with register traffic for a set time, to check that
        /// it is good enough to write firmware over.
        /// </summary>
        /// <param name="remaining">Reports the time left in the test.</param>
        /// <exception cref="LinkTestException">The link failed the test.</exception>
        Task<LinkTestResult> TestLink(IProgress<TimeSpan>? remaining = null);
        Task RestartHeadstage();
        Task UpdateFirmware(IHubBitFile file, IProgress<int> progress);
    }
}