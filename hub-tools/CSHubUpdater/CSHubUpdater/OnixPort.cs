namespace CSHubUpdater
{
    /// <summary>
    /// A headstage port on an ONIX controller: the registers to reach it
    /// through, which port it is, and how to wait for the hardware.
    /// </summary>
    internal sealed record OnixPort(IRegisterAccess Registers, int Index, HubTiming Timing)
    {
        /// <summary>
        /// The port controller, which sets the port voltage and reports the
        /// link state.
        /// </summary>
        public uint ControllerAddress => (uint)Index + 1;

        /// <summary>
        /// The hub on the headstage connected to this port.
        /// </summary>
        public uint HubAddress => (((uint)Index + 1) << 8) + 254;
    }
}
