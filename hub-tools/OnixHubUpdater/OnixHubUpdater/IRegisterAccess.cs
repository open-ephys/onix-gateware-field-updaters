namespace OnixHubUpdater
{
    /// <summary>
    /// The register-level operations that hub logic needs from an ONI context.
    /// Hub logic depends on this rather than on <see cref="oni.Context"/> so
    /// that it can be tested against a simulated hub.
    /// </summary>
    internal interface IRegisterAccess : IDisposable
    {
        uint ReadRegister(uint deviceAddress, uint registerAddress);
        void WriteRegister(uint deviceAddress, uint registerAddress, uint value);
        void SetCustomOption(int option, int value);

        /// <summary>
        /// Resets the hardware and re-reads the device table.
        /// </summary>
        void Refresh();
    }
}
