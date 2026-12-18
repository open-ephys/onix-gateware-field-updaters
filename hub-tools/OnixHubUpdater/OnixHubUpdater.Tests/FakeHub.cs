using static OnixHubUpdater.OnixHub;

namespace OnixHubUpdater.Tests
{
    /// <summary>
    /// A register-level simulation of an ONIX headstage port: the port
    /// controller (which sets the port voltage and reports link state) and the
    /// headstage hub behind it (identity registers and the flash programmer).
    /// </summary>
    /// <remarks>
    /// Hub registers can only be accessed while the link is locked, as on
    /// hardware. Whether the link locks is decided from the port voltage
    /// register value, which is what the hardware sees, by
    /// <see cref="LocksAt"/>.
    /// </remarks>
    internal sealed class FakeHub : IRegisterAccess
    {
        // LINKSTATE bits as the port controller defines them: lock is bit 0 and
        // parity pass is bit 1. A healthy link sets both.
        const uint LinkLock = 0x1;
        const uint LinkPass = 0x2;

        const int WordsPerChunk = 16;
        const int EraseBusyReads = 3;
        const int ChunkBusyReads = 2;
        const int DisableBusyReads = 2;

        readonly uint controlAddress;
        readonly uint hubAddress;

        uint portVoltage;
        ProgrammerState state = ProgrammerState.Idle;
        int busyReads;
        int chunkReads;
        bool writeFailed;

        public FakeHub(int portIndex = 0, ushort hubId = 4)
        {
            controlAddress = (uint)portIndex + 1;
            hubAddress = (((uint)portIndex + 1) << 8) + 254;
            HubId = hubId;
        }

        public ushort HubId { get; set; }
        public ushort HwRevision { get; set; } = 0x0200;
        public ushort FwVersion { get; set; } = 0x0004;
        public ushort SafeFwVersion { get; set; } = 0x0001;
        public bool SafeFirmware { get; set; }

        /// <summary>
        /// Whether the link locks at a given port voltage register value
        /// (tenths of a volt). Defaults to locking at 3.3 V and above.
        /// </summary>
        public Func<uint, bool> LocksAt { get; set; } = register => register >= 33;

        /// <summary>
        /// Crosslink hubs accept PROGRAM_SIZE and report DONE when the whole
        /// image has been written. Other hubs reject PROGRAM_SIZE.
        /// </summary>
        public bool CrossLink { get; set; }

        /// <summary>
        /// Called each time the port goes from unpowered to powered, so a test
        /// can model what the hub reports after it reboots.
        /// </summary>
        public Action<FakeHub>? OnPowerUp { get; set; }

        // Fault injection
        /// <summary>
        /// The headstage has its own supply: the link is up and the programmer
        /// keeps its state whatever the port voltage.
        /// </summary>
        public bool ExternalSupply { get; set; }
        public bool BusyAtStart { get; set; }
        /// <summary>
        /// Status reads that report busy while the programmer is idle, before
        /// it reports ready.
        /// </summary>
        public int BusyReadsAtStart { get; set; }
        public bool EraseFails { get; set; }
        public bool NeverReady { get; set; }
        public int? WriteFailsAtWord { get; set; }
        public bool PortWritesFail { get; set; }

        // Observations
        public List<uint> Flash { get; } = [];
        public uint? ProgramSize { get; private set; }
        public List<uint> PortVoltageWrites { get; } = [];
        public List<uint> ProgramWrites { get; } = [];
        public Dictionary<int, int> CustomOptions { get; } = [];
        public int RefreshCount { get; private set; }
        public bool IsDisposed { get; private set; }

        /// <summary>
        /// Port voltage writes and waits, in order, for checking sequences
        /// whose timing matters.
        /// </summary>
        public List<string> Events { get; } = [];

        /// <summary>
        /// LINKSTATE bits to report in place of the simulated link, if set.
        /// </summary>
        public uint? LinkStateOverride { get; set; }

        bool IsLocked => ExternalSupply || (portVoltage > 0 && LocksAt(portVoltage));

        /// <summary>
        /// Called with each register read's device address, register address
        /// and value, and returns the value to report. Lets a test change or
        /// fail reads partway through an operation.
        /// </summary>
        public Func<uint, uint, uint, uint>? AlterRead { get; set; }

        public uint ReadRegister(uint deviceAddress, uint registerAddress)
        {
            var value = ReadRegisterValue(deviceAddress, registerAddress);
            return AlterRead?.Invoke(deviceAddress, registerAddress, value) ?? value;
        }

        uint ReadRegisterValue(uint deviceAddress, uint registerAddress)
        {
            ThrowIfDisposed();
            if (deviceAddress == controlAddress)
            {
                return (ControlRegisterAddress)registerAddress switch
                {
                    ControlRegisterAddress.PWR => portVoltage,
                    ControlRegisterAddress.LINKSTATE => LinkStateOverride ?? (IsLocked ? LinkLock | LinkPass : 0),
                    _ => throw new FakeRegisterException($"Port controller register {registerAddress} is not simulated."),
                };
            }

            RequireHub(deviceAddress);
            return (HubRegisterAddress)registerAddress switch
            {
                HubRegisterAddress.HWID => HubId | (SafeFirmware ? 0x10000u : 0),
                HubRegisterAddress.HWREV => HwRevision,
                HubRegisterAddress.FWVER => FwVersion,
                HubRegisterAddress.SAFEVER => SafeFwVersion,
                HubRegisterAddress.PROGRAM => (uint)ReadProgrammerStatus(),
                _ => throw new FakeRegisterException($"Hub register {registerAddress} is not readable."),
            };
        }

        public void WriteRegister(uint deviceAddress, uint registerAddress, uint value)
        {
            ThrowIfDisposed();
            if (deviceAddress == controlAddress)
            {
                if (PortWritesFail)
                {
                    throw new FakeRegisterException("Port controller write failed.");
                }
                if ((ControlRegisterAddress)registerAddress != ControlRegisterAddress.PWR)
                {
                    throw new FakeRegisterException($"Port controller register {registerAddress} is not writable.");
                }
                SetPortVoltage(value);
                return;
            }

            RequireHub(deviceAddress);
            switch ((HubRegisterAddress)registerAddress)
            {
                case HubRegisterAddress.PROGRAM:
                    WriteProgrammerControl((ProgrammingStatus)value);
                    break;
                case HubRegisterAddress.PROGRAM_DATA:
                    WriteProgrammerData(value);
                    break;
                case HubRegisterAddress.PROGRAM_SIZE when CrossLink:
                    ProgramSize = value;
                    break;
                default:
                    throw new FakeRegisterException($"Hub register {registerAddress} is not writable.");
            }
        }

        public void SetCustomOption(int option, int value)
        {
            ThrowIfDisposed();
            CustomOptions[option] = value;
        }

        public void Refresh()
        {
            ThrowIfDisposed();
            RefreshCount++;
        }

        public void Dispose() => IsDisposed = true;

        public void RecordWait(string kind, int milliseconds) => Events.Add($"{kind} {milliseconds}");

        void SetPortVoltage(uint value)
        {
            bool wasPowered = portVoltage > 0;
            portVoltage = value;
            PortVoltageWrites.Add(value);
            Events.Add($"pwr {value}");
            if (value == 0 && !ExternalSupply)
            {
                // Powering down resets the programmer
                state = ProgrammerState.Idle;
                busyReads = chunkReads = 0;
            }
            else if (!wasPowered)
            {
                OnPowerUp?.Invoke(this);
            }
        }

        ProgrammingStatus ReadProgrammerStatus()
        {
            if (BusyAtStart && state == ProgrammerState.Idle)
            {
                return ProgrammingStatus.BUSY;
            }

            if (BusyReadsAtStart > 0 && state == ProgrammerState.Idle)
            {
                BusyReadsAtStart--;
                return ProgrammingStatus.BUSY;
            }

            if (busyReads > 0)
            {
                busyReads--;
                return ProgrammingStatus.BUSY;
            }

            if (state != ProgrammerState.Ready)
            {
                return ProgrammingStatus.DISABLE;
            }

            // NB: Hubs raise WAIT_DATA along with ERROR: both the C programmer
            // and the updater wait for WAIT_DATA before they test ERROR.
            if (EraseFails || writeFailed)
            {
                return ProgrammingStatus.ENABLE | ProgrammingStatus.WAIT_DATA | ProgrammingStatus.ERROR;
            }

            if (NeverReady)
            {
                return ProgrammingStatus.ENABLE;
            }

            if (chunkReads > 0)
            {
                chunkReads--;
                return ProgrammingStatus.ENABLE;
            }

            var status = ProgrammingStatus.ENABLE | ProgrammingStatus.WAIT_DATA;
            if (CrossLink && ProgramSize is uint size && Flash.Count * 4 >= size)
            {
                status |= ProgrammingStatus.DONE;
            }
            return status;
        }

        void WriteProgrammerControl(ProgrammingStatus value)
        {
            ProgramWrites.Add((uint)value);
            if (value == ProgrammingStatus.ENABLE)
            {
                Flash.Clear();
                writeFailed = false;
                state = ProgrammerState.Ready;
                busyReads = EraseBusyReads;
            }
            else if (value == ProgrammingStatus.DISABLE && state != ProgrammerState.Idle)
            {
                state = ProgrammerState.Idle;
                busyReads = DisableBusyReads;
            }
        }

        void WriteProgrammerData(uint value)
        {
            if (state != ProgrammerState.Ready)
            {
                throw new FakeRegisterException("Programmer data written while programmer is not enabled.");
            }

            Flash.Add(value);
            if (WriteFailsAtWord is int failAt && Flash.Count >= failAt)
            {
                writeFailed = true;
            }
            if (Flash.Count % WordsPerChunk == 0)
            {
                chunkReads = ChunkBusyReads;
            }
        }

        void RequireHub(uint deviceAddress)
        {
            if (deviceAddress != hubAddress)
            {
                throw new FakeRegisterException($"No device at address {deviceAddress}.");
            }
            if (!IsLocked)
            {
                throw new FakeRegisterException("Hub is not reachable: link is not locked.");
            }
        }

        void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, this);

        enum ProgrammerState
        {
            Idle,
            Ready,
        }
    }

    /// <summary>
    /// Stands in for <see cref="oni.ONIException"/>, which only clroni can
    /// construct.
    /// </summary>
    internal sealed class FakeRegisterException(string message) : Exception(message);
}
