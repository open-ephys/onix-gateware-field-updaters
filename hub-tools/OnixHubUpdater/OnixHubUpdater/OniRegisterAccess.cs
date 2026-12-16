namespace OnixHubUpdater
{
    /// <summary>
    /// <see cref="IRegisterAccess"/> backed by a clroni context.
    /// </summary>
    /// <remarks>
    /// The constructor opens the context, so it throws whatever
    /// <see cref="oni.Context"/> throws: an <see cref="oni.ONIException"/> when
    /// the hardware fails to initialize or the host index is in use, or an
    /// <see cref="InvalidProgramException"/> when the driver cannot be loaded.
    /// </remarks>
    internal sealed class OniRegisterAccess(string driver, int index) : IRegisterAccess
    {
        readonly oni.Context context = new(driver, index);

        public uint ReadRegister(uint deviceAddress, uint registerAddress)
            => context.ReadRegister(deviceAddress, registerAddress);

        public void WriteRegister(uint deviceAddress, uint registerAddress, uint value)
            => context.WriteRegister(deviceAddress, registerAddress, value);

        public void SetCustomOption(int option, int value)
            => context.SetCustomOption(option, value);

        public void Refresh() => context.Refresh();

        public void Dispose() => context.Dispose();
    }
}
