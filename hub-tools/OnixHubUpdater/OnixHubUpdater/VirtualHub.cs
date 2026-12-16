#if DEBUG
namespace OnixHubUpdater
{
    /// <summary>
    /// A simulated headstage, for trying the window without hardware
    /// (--virtual-hub, Debug builds only). It matches the firmware file it is
    /// connected with, reports the previous firmware version, and after a
    /// write and restart reports the version that was written.
    /// </summary>
    internal sealed class VirtualHub(IHubBitFile file) : IHubConnection
    {
        ushort writtenVersion = file.FwVer;

        public ushort HubId { get; } = file.HubId;

        public ushort HwRevision { get; } = file.HwRevision;

        public ushort FwVersion { get; private set; } = (ushort)Math.Max(file.FwVer - 1, 0);

        public ushort SafeFwVersion => 0x0001;

        public double Voltage => 4.2;

        public bool SafeFirmware => false;

        public bool PoweredExternally => false;

        public bool HasBackupImage => HubId == 4;

        public bool CheckLinkState() => true;

        public void ReadInfo()
        {
        }

        public static async Task<IHubConnection> ConnectAsync(IHubBitFile file)
        {
            await Task.Delay(2000);
            return new VirtualHub(file);
        }

        public async Task<LinkTestResult> TestLink(IProgress<TimeSpan>? remaining = null)
        {
            for (int left = 3; left > 0; left--)
            {
                remaining?.Report(TimeSpan.FromSeconds(left));
                await Task.Delay(1000);
            }
            return new LinkTestResult(TimeSpan.FromSeconds(3), 30000);
        }

        public Task UpdateFirmware(IHubBitFile file, IProgress<int> progress)
        {
            return Task.Run(async () =>
            {
                progress.Report(0);
                await Task.Delay(1000);
                int words = file.Data.Length / 4;
                for (int written = 0; written < words; written += Math.Max(words / 50, 1))
                {
                    progress.Report(written);
                    await Task.Delay(100);
                }
                progress.Report(words);
                writtenVersion = file.FwVer;
            });
        }

        public async Task RestartHeadstage()
        {
            await Task.Delay(2000);
            FwVersion = writtenVersion;
        }

        public void Dispose()
        {
        }
    }
}
#endif
