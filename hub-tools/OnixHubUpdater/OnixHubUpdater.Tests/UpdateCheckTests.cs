namespace OnixHubUpdater.Tests
{
    public class UpdateCheckTests
    {
        static readonly TestBitFile File = new(ReadOnlyMemory<byte>.Empty, HubId: 4, HwRevision: 0x0300, FwVer: 0x0005);

        [Fact]
        public void AllowsANewerVersion()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0004 }, allowAnyVersion: false);

            Assert.True(check.CanWrite);
            Assert.Equal("Ready to update the firmware from 0.4 to 0.5.", check.Message);
        }

        [Fact]
        public void RefusesAFileForAnotherHeadstage()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { HubId = 2 }, allowAnyVersion: true);

            Assert.False(check.CanWrite);
            Assert.Equal("This file is for Headstage Rhs2116, but the headstage is Headstage 64. " +
                "Choose a file for Headstage 64.", check.Message);
        }

        // NB: bf_prep's hardware revision field is the exact revision the
        // firmware is for, not a minimum
        [Theory]
        [InlineData(0x0200)]
        [InlineData(0x0301)]
        [InlineData(0x0400)]
        public void RefusesAnyOtherHardwareRevision(ushort hwRevision)
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { HwRevision = hwRevision }, allowAnyVersion: true);

            Assert.False(check.CanWrite);
            Assert.StartsWith("This file is for hardware revision 3.0, but the headstage is revision", check.Message);
        }

        [Fact]
        public void RefusesTheSameVersion()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0005 }, allowAnyVersion: false);

            Assert.False(check.CanWrite);
            Assert.Equal("The headstage already has firmware 0.5, the version in this file.", check.Message);
        }

        [Fact]
        public void RefusesAnOlderVersion()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0100 }, allowAnyVersion: false);

            Assert.False(check.CanWrite);
            Assert.Equal("The headstage has firmware 1.0, which is newer than this file's 0.5.", check.Message);
        }

        [Fact]
        public void AllowsAnyVersionWhenAsked()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0100 }, allowAnyVersion: true);

            Assert.True(check.CanWrite);
            Assert.Equal("Ready to write firmware 0.5 over 1.0 (any version allowed).", check.Message);
        }

        [Fact]
        public void AllowsAnyVersionOnAHeadstageRunningItsBackupImage()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0100, SafeFirmware = true }, allowAnyVersion: false);

            Assert.True(check.CanWrite);
            Assert.Equal("The headstage is running its backup image. Ready to write firmware 0.5 to its main image.",
                check.Message);
        }

        [Fact]
        public void AllowsWritingAgainAfterAnUnfinishedWrite()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0005 }, allowAnyVersion: false,
                flashIncomplete: true);

            Assert.True(check.CanWrite);
            Assert.Equal("The last write did not finish. Ready to write firmware 0.5.", check.Message);
        }

        [Fact]
        public void RefusesAnOlderVersionAfterAnUnfinishedWrite()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0100 }, allowAnyVersion: false,
                flashIncomplete: true);

            Assert.False(check.CanWrite);
            Assert.Equal("The headstage has firmware 1.0, which is newer than this file's 0.5.", check.Message);
        }

        [Fact]
        public void AllowsAnOlderVersionAfterAnUnfinishedWriteWhenAsked()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { FwVersion = 0x0100 }, allowAnyVersion: true,
                flashIncomplete: true);

            Assert.True(check.CanWrite);
            Assert.Equal("Ready to write firmware 0.5 over 1.0 (any version allowed).", check.Message);
        }

        [Fact]
        public void RefusesAnotherHeadstageEvenAfterAnUnfinishedWrite()
        {
            var check = UpdateCheck.Evaluate(File, new TestHub { HwRevision = 0x0200 }, allowAnyVersion: false,
                flashIncomplete: true);

            Assert.False(check.CanWrite);
        }

        sealed class TestHub : IHubConnection
        {
            public ushort HubId { get; init; } = 4;
            public ushort HwRevision { get; init; } = 0x0300;
            public ushort FwVersion { get; init; } = 0x0004;
            public bool SafeFirmware { get; init; }
            public ushort SafeFwVersion => 0x0001;
            public double Voltage => 4.0;
            public bool PoweredExternally => false;
            public bool HasBackupImage => true;

            public bool CheckLinkState() => true;
            public void ReadInfo() { }
            public Task<LinkTestResult> TestLink(IProgress<TimeSpan>? remaining = null) => throw new NotSupportedException();
            public Task RestartHeadstage() => throw new NotSupportedException();
            public Task UpdateFirmware(IHubBitFile file, IProgress<int> progress) => throw new NotSupportedException();
            public void Dispose() { }
        }
    }
}
