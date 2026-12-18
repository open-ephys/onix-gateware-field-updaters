using oni;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;


namespace OnixHubUpdater
{
    internal abstract class OnixHub(OnixPort port) : IHubConnection, INotifyPropertyChanged
    {
        readonly IRegisterAccess registers = port.Registers;
        readonly uint hubDeviceAddr = port.HubAddress;
        readonly uint controlDeviceAddr = port.ControllerAddress;
        public bool PoweredExternally { get; } = port.PoweredExternally;

        /// <summary>
        /// Whether this type of hub starts from a backup image when its main
        /// image is incomplete, so that it can be power-cycled after a failed
        /// write. Only hub types confirmed on hardware override this.
        /// </summary>
        public virtual bool HasBackupImage => false;
        protected HubTiming Timing { get; } = port.Timing;
        public ushort HubId { get; private set; }
        public ushort HwRevision { get; private set; }
        public double Voltage { get; private set; }
        public bool SafeFirmware { get; private set; }
        public ushort SafeFwVersion { get; private set; }
        public ushort FwVersion { get; private set; }

        const int MaxWriteWords = 16;

        public event PropertyChangedEventHandler? PropertyChanged;

        void OnPropertyChanged([CallerMemberName] string? propertyName =null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        async Task Init()
        {
            double? voltage = await Task.Run(async () =>
            {
                ResetHardware();
                registers.Refresh();

                if (PoweredExternally)
                {
                    // NB: Leave the port at 0 V and use the link as it is
                    await Timing.Delay(500);
                    if (!CheckLinkState())
                    {
                        return null;
                    }
                    registers.Refresh();
                    return 0.0;
                }

                double? voltage = await PowerHub();
                if (!voltage.HasValue)
                {
                    SetVoltage(0);
                    return voltage;
                }

                // NB: Refresh after powering up, before reading the hub's
                // registers. A restart that skipped this failed to read them.
                registers.Refresh();
                return voltage;
            });
            if (!voltage.HasValue)
            {
                throw new IOException(PoweredExternally
                    ? "The link to the externally powered headstage is down. Check its supply and the tether."
                    : "Unable to open hub");
            }
            Voltage = voltage.Value;

            // NB: On the caller's thread, so that property change notifications
            // reach data bindings on the UI thread after a restart
            FillInfo();
        }

        public void ReadInfo() => FillInfo();

        void FillInfo()
        {
            var hwid = registers.ReadRegister(hubDeviceAddr, (uint)HubRegisterAddress.HWID);
            HubId = (ushort)hwid;
            OnPropertyChanged(nameof(HubId));
            HwRevision = (ushort)registers.ReadRegister(hubDeviceAddr, (uint)HubRegisterAddress.HWREV);
            OnPropertyChanged(nameof(HwRevision));
            SafeFirmware = (hwid & 0x10000) != 0;
            OnPropertyChanged(nameof(SafeFirmware));
            SafeFwVersion = (ushort)registers.ReadRegister(hubDeviceAddr, (uint)HubRegisterAddress.SAFEVER);
            OnPropertyChanged(nameof(SafeFwVersion));
            FwVersion = (ushort)registers.ReadRegister(hubDeviceAddr, (uint)HubRegisterAddress.FWVER);
            OnPropertyChanged(nameof(FwVersion));
        }

        /// <summary>
        /// Power-cycles the headstage so that it starts from its flash, and
        /// connects to it again as when it was first opened.
        /// </summary>
        public async Task RestartHeadstage()
        {
            if (PoweredExternally)
            {
                throw new InvalidOperationException("An externally powered headstage cannot be restarted from its port.");
            }

            SetVoltage(0);
            await Timing.Delay(1000);
            await Init();
        }


        protected abstract Task<double?> PowerHub();

        /// <summary>
        /// Whether the port controller reports a locked link. Like bonsai-onix1, this
        /// ignores the parity pass bit.
        /// </summary>
        public bool CheckLinkState()
        {
            var linkstate = (LinkState)registers.ReadRegister(controlDeviceAddr, (uint)ControlRegisterAddress.LINKSTATE);
            return (linkstate & LinkState.Lock) == LinkState.Lock;
        }

        /// <summary>
        /// How long the link test runs: longer for a hub without a backup
        /// image, which may need to be returned for repair if a write fails.
        /// </summary>
        protected internal int LinkTestMs => HasBackupImage ? Timing.LinkTestMs : Timing.StrictLinkTestMs;

        static readonly HubRegisterAddress[] ConstantRegisters =
        [
            HubRegisterAddress.HWID,
            HubRegisterAddress.HWREV,
            HubRegisterAddress.FWVER,
            HubRegisterAddress.SAFEVER,
        ];

        // NB: Reads only. No register common to all hubs is safe to write, so
        // the test cannot check writes.
        public Task<LinkTestResult> TestLink(IProgress<TimeSpan>? remaining = null)
        {
            return Task.Run(() =>
            {
                var duration = TimeSpan.FromMilliseconds(LinkTestMs);
                var timer = System.Diagnostics.Stopwatch.StartNew();
                long operations = 0;

                uint Read(HubRegisterAddress address)
                {
                    operations++;
                    return registers.ReadRegister(hubDeviceAddr, (uint)address);
                }

                try
                {
                    var constants = ConstantRegisters.Select(Read).ToArray();
                    var reportEvery = TimeSpan.FromMilliseconds(250);
                    var lastReport = -reportEvery;
                    while (timer.Elapsed < duration)
                    {
                        operations++;
                        if (!CheckLinkState())
                        {
                            throw new IOException("The link lost lock.");
                        }

                        for (int i = 0; i < ConstantRegisters.Length; i++)
                        {
                            var value = Read(ConstantRegisters[i]);
                            if (value != constants[i])
                            {
                                throw new IOException($"Hub register {ConstantRegisters[i]} read 0x{value:X8}, " +
                                    $"not 0x{constants[i]:X8}.");
                            }
                        }

                        if (timer.Elapsed - lastReport >= reportEvery)
                        {
                            lastReport = timer.Elapsed;
                            remaining?.Report(duration > timer.Elapsed ? duration - timer.Elapsed : TimeSpan.Zero);
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw new LinkTestException($"The link failed after {timer.Elapsed.TotalSeconds:0.0} s and {operations} " +
                        $"register operations: {ex.Message}", ex);
                }

                return new LinkTestResult(timer.Elapsed, operations);
            });
        }

        /// <summary>
        /// The highest port voltage the updater applies. The port controller can
        /// apply up to 11 V, more than some headstages can take.
        /// </summary>
        protected const double MaxPortVoltage = 10.0;

        protected void SetVoltage(double voltage)
        {
            if (voltage < 0 || voltage > MaxPortVoltage)
            {
                throw new ArgumentException("Hub voltage must be between 0 and 10");
            }
            registers.WriteRegister(controlDeviceAddr, (uint)ControlRegisterAddress.PWR, ToPortVoltageRegister(voltage));
        }

        // NB: From bonsai-onix1 (ConfigurePortController). The PWR register
        // holds the port voltage in tenths of a volt. Round rather than
        // truncate, so that a computed voltage slightly below a tenth because
        // of floating-point error (e.g. 4.0 + 0.1 + 0.1 = 4.199999999999999)
        // is not applied 0.1 V low.
        protected internal static uint ToPortVoltageRegister(double voltage)
        {
            return (uint)Math.Round(voltage * 10, MidpointRounding.AwayFromZero);
        }

        // NB: From bonsai-onix1 (ConfigurePortController). Counts steps with
        // an integer so that floating-point error cannot accumulate and skip
        // the last voltage. The steps never pass last: if the range is not a
        // whole number of increments, the search ends at the last step before
        // it. Each voltage is rounded to the 0.1 V resolution of the port
        // voltage.
        protected internal static IEnumerable<double> SearchVoltages(double first, double last, double increment)
        {
            const double Tolerance = 1e-6;
            var count = (int)Math.Floor((last - first) / increment + Tolerance);
            for (int i = 0; i <= count; i++)
            {
                yield return Math.Round(first + i * increment, 1);
            }
        }

        public void Dispose()
        {
            // NB: Release the context even if powering down fails (for example,
            // because the link is gone). Otherwise the host index stays held and
            // every later attempt fails until the program is restarted.
            try
            {
                ResetHardware();
            }
            catch (Exception)
            {
            }
            finally
            {
                registers.Dispose();
            }
        }

        // NB: In v2.0 of onix, this happens automatically on reset. 
        // But we add it here as a safety so the software can be used in earlier versions
        void ResetHardware()
        {
            SetVoltage(0);
            registers.SetCustomOption((int)ONIXOption.PORTFUNC, 0);
        }

        public Task UpdateFirmware(IHubBitFile file, IProgress<int> progress)
        {
            return Task.Factory.StartNew(() =>
            {
                try
                {
                    using var cancellation = new CancellationTokenSource();
                    var data = MemoryMarshal.Cast<byte, uint>(file.Data.Span);
                    WriteProgrammer(ProgrammingStatus.DISABLE);
                    // NB: Wait for the programmer to go idle rather than check
                    // once: after an interrupted write, disabling it can keep
                    // it busy for a while
                    var status = WaitWhileBusy(Timing.ProgrammerTimeoutMs);
                    if (status.HasFlag(ProgrammingStatus.BUSY))
                    {
                        throw new ProgrammerBusyException($"The headstage's programmer stayed busy for {Timing.ProgrammerTimeoutMs / 1000.0:0.#} s " +
                            $"(status 0x{(uint)status:X8}), so the firmware cannot be written now.");
                    }
                    progress.Report(0);
                    bool isCrossLink = CheckCrossLinkAndSetSize(file.Data.Length);
                    WriteProgrammer(ProgrammingStatus.ENABLE);
                    if (WaitProgrammer(cancellation, Timing.ProgrammerTimeoutMs).HasFlag(ProgrammingStatus.ERROR))
                    {
                        throw new IOException("Error while clearing flash.");
                    }

                    int written = 0;
                    while (written < data.Length)
                    {
                        int toWrite = Math.Min(data.Length - written, MaxWriteWords);
                        for (int i = 0; i < toWrite; i++)
                        {
                            WriteProgrammerData(data[written++]);
                        }
                        if (WaitProgrammer(cancellation, Timing.ProgrammerTimeoutMs, isCrossLink).HasFlag(ProgrammingStatus.ERROR))
                        {
                            throw new IOException("Error while writing flash.");
                        }
                        progress.Report(written);

                    }

                    WriteProgrammer(ProgrammingStatus.DISABLE);
                    WaitBusy(cancellation, Timing.ProgrammerTimeoutMs);
                }
                catch (OperationCanceledException)
                {
                    DisableProgrammerAfterError();
                    throw new IOException("Operation Timeout");
                }
                catch (Exception)
                {
                    DisableProgrammerAfterError();
                    throw;
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        }

        // NB: As hub-programmer does, disable the programmer after an error, and
        // wait for it to finish as after a successful write, so that a retry
        // starts from a known state. The hub keeps running its current image
        // until it is powered down, so the port stays powered.
        void DisableProgrammerAfterError()
        {
            try
            {
                WriteProgrammer(ProgrammingStatus.DISABLE);
                using var cancellation = new CancellationTokenSource();
                WaitBusy(cancellation, Timing.ProgrammerTimeoutMs);
            }
            catch (Exception)
            {
                // NB: The link may be gone. Report the original error.
            }
        }

        ProgrammingStatus WaitProgrammer(CancellationTokenSource cancellationToken, int msTimeout, bool crossLinkCheck = false)
        {
            cancellationToken.TryReset();
            cancellationToken.CancelAfter(msTimeout);
            var token = cancellationToken.Token;
            var waited = System.Diagnostics.Stopwatch.StartNew();
            ProgrammingStatus status;
            ProgrammingStatus test = ProgrammingStatus.WAIT_DATA;
            if (crossLinkCheck) test |= ProgrammingStatus.DONE;
            while (((status = ReadProgrammer()) & test) == 0)
            {
                token.ThrowIfCancellationRequested();
                BackOff(waited);
            }
            return status;
        }

        /// <returns>The last status read: still busy if the wait timed out.</returns>
        ProgrammingStatus WaitWhileBusy(int msTimeout)
        {
            var waited = System.Diagnostics.Stopwatch.StartNew();
            ProgrammingStatus status;
            while ((status = ReadProgrammer()).HasFlag(ProgrammingStatus.BUSY) && waited.ElapsedMilliseconds < msTimeout)
            {
                BackOff(waited);
            }
            return status;
        }

        void WaitBusy(CancellationTokenSource cancellationToken, int msTimeout)
        {
            cancellationToken.TryReset();
            cancellationToken.CancelAfter(msTimeout);
            var token = cancellationToken.Token;
            var waited = System.Diagnostics.Stopwatch.StartNew();
            ProgrammingStatus test = ProgrammingStatus.BUSY;
            while ((ReadProgrammer() & test) != 0)
            {
                token.ThrowIfCancellationRequested();
                BackOff(waited);
            }
        }

        // NB: Poll as fast as the link allows during short waits, such as the
        // one after each chunk of a write, which happen thousands of times. A
        // sleep there would add minutes to a write, because Thread.Sleep(1) can
        // take 15 ms. During long waits, such as the erase, pause between
        // reads, so the wait does not load the link and a core for seconds.
        static void BackOff(System.Diagnostics.Stopwatch waited)
        {
            if (waited.ElapsedMilliseconds >= 20)
            {
                Thread.Sleep(1);
            }
        }

        void WriteProgrammer(ProgrammingStatus val)
        {
            registers.WriteRegister(hubDeviceAddr, (uint)HubRegisterAddress.PROGRAM, (uint)val);
        }

        ProgrammingStatus ReadProgrammer()
        {
            return (ProgrammingStatus)registers.ReadRegister(hubDeviceAddr, (uint)HubRegisterAddress.PROGRAM);
        }

        void WriteProgrammerData(uint val)
        {
            registers.WriteRegister(hubDeviceAddr, (uint)HubRegisterAddress.PROGRAM_DATA, val);
        }

        bool CheckCrossLinkAndSetSize(int len)
        {
            try
            {
                registers.WriteRegister(hubDeviceAddr, (uint)HubRegisterAddress.PROGRAM_SIZE, (uint)len);
            }
            catch (Exception)
            {
                //NB: If there is an error here it just means this is not a crosslink device
                return false;
            }
            return true;
        }

        public static Task<OnixHub> CreateFromHubInfoAsync(string driver, int index, int portIndex, uint hubId, bool poweredExternally = false)
        {
            return CreateFromHubInfoAsync(() => new OniRegisterAccess(driver, index), portIndex, hubId, HubTiming.Default, poweredExternally);
        }

        internal static async Task<OnixHub> CreateFromHubInfoAsync(Func<IRegisterAccess> openRegisters, int portIndex, uint hubId, HubTiming timing,
            bool poweredExternally = false)
        {
            var deviceType = HubTypes.Find(hubId)
                ?? throw new ArgumentException($"This updater does not support {HubTypes.Name(hubId)}.");

            // NB: Opening the context throws the ONI error itself (for example,
            // when another program holds the host index), which is the message
            // the user needs to see.
            var registers = openRegisters();
            OnixHub hub;
            try
            {
                hub = (OnixHub)Activator.CreateInstance(deviceType, [new OnixPort(registers, portIndex, timing, poweredExternally)])!;
            }
            catch (Exception e)
            {
                registers.Dispose();
                if (e is TargetInvocationException { InnerException: Exception inner })
                {
                    throw inner;
                }
                throw;
            }

            return await InitOrDisposeAsync(hub, () =>
            {
                if (hub.HubId != hubId)
                {
                    throw new IOException($"The headstage is {HubTypes.Name(hub.HubId)}, not {HubTypes.Name(hubId)}. " +
                        "Choose a firmware file for this headstage.");
                }
            });
        }

        public static Task<OnixHub> CreateFromVoltageAsync(string driver, int index, int portIndex, double voltage)
        {
            return CreateFromVoltageAsync(() => new OniRegisterAccess(driver, index), portIndex, voltage, HubTiming.Default);
        }

        internal static Task<OnixHub> CreateFromVoltageAsync(Func<IRegisterAccess> openRegisters, int portIndex, double voltage, HubTiming timing)
        {
            return InitOrDisposeAsync(new OnixHubFixedVoltage(new OnixPort(openRegisters(), portIndex, timing), voltage), () => { });
        }

        static async Task<OnixHub> InitOrDisposeAsync(OnixHub hub, Action validate)
        {
            try
            {
                await hub.Init();
                validate();
            }
            catch (Exception)
            {
                hub.Dispose();
                throw;
            }
            return hub;
        }

        public enum ControlRegisterAddress : uint
        {
            PWR = 0x03,
            LINKSTATE = 0x05
        }

        [Flags]
        public enum LinkState : uint
        {
            None = 0,

            /// <summary>The SERDES link is locked.</summary>
            Lock = 1,

            /// <summary>The last packet passed its parity check.</summary>
            Pass = 2
        }

        public enum HubRegisterAddress : uint
        {
            HWID = 0x00,
            HWREV = 0x01,
            FWVER = 0x02,
            SAFEVER = 0x03,
            CLOCK = 0x04,
            REBOOT = 0x10,
            PROGRAM = 0x20,
            PROGRAM_DATA = 0x21,
            PROGRAM_SIZE = 0x22 // only for Crosslink devices
        }

        [Flags]
        public enum ProgrammingStatus : uint
        {
            DISABLE = 0x00,
            ENABLE = 0x01,
            BUSY = 0x02,
            WAIT_DATA = 0x04,
            ERROR = 0x08,
            FULL = 0x10,
            DONE = 0x10000
        }

    }

    /// <summary>
    /// The hub's programmer stayed busy, so a write could not start. After an
    /// interrupted write it can stay busy until the hub is power-cycled.
    /// </summary>
    internal sealed class ProgrammerBusyException(string message) : IOException(message)
    {
    }
}
