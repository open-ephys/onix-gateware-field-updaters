
namespace CSHubUpdater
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
        Task RestartHeadstage();
        Task UpdateFirmware(IHubBitFile file, IProgress<int> progress);
    }
}