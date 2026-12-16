using static OnixHubUpdater.OnixHub;
using static OnixHubUpdater.Tests.OnixHubTestHelpers;

namespace OnixHubUpdater.Tests
{
    public sealed class OnixHubProgrammingTests
    {
        static uint[] Words(IHubBitFile file)
            => System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(file.Data.Span).ToArray();

        [Theory]
        [InlineData(1)]
        [InlineData(16)]
        [InlineData(17)]
        [InlineData(1000)]
        public async Task WritesWholeImageInOrder(int words)
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(words);

            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.Equal(Words(file), fake.Flash);
        }

        [Fact]
        public async Task EnablesThenDisablesProgrammer()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);

            await hub.UpdateFirmware(TestBitFile.OfWords(40), new RecordingProgress());

            Assert.Equal(
                [(uint)ProgrammingStatus.DISABLE, (uint)ProgrammingStatus.ENABLE, (uint)ProgrammingStatus.DISABLE],
                fake.ProgramWrites);
        }

        [Fact]
        public async Task ReportsProgressInWordsAfterEachChunk()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            var progress = new RecordingProgress();

            await hub.UpdateFirmware(TestBitFile.OfWords(40), progress);

            Assert.Equal([0, 16, 32, 40], progress.Reports);
        }

        [Fact]
        public async Task SetsImageSizeOnCrossLinkHub()
        {
            var fake = new FakeHub { CrossLink = true };
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(100);

            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.Equal((uint)file.Data.Length, fake.ProgramSize);
            Assert.Equal(Words(file), fake.Flash);
        }

        [Fact]
        public async Task ProgramsHubThatRejectsImageSize()
        {
            var fake = new FakeHub { CrossLink = false };
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(100);

            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.Null(fake.ProgramSize);
            Assert.Equal(Words(file), fake.Flash);
        }

        [Fact]
        public async Task RefusesToStartWhileProgrammerIsBusy()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            fake.BusyAtStart = true;

            var ex = await Assert.ThrowsAsync<ProgrammerBusyException>(() => hub.UpdateFirmware(TestBitFile.OfWords(40), new RecordingProgress()));

            Assert.Contains("stayed busy", ex.Message);
            Assert.Contains("status 0x00000002", ex.Message);
            Assert.DoesNotContain((uint)ProgrammingStatus.ENABLE, fake.ProgramWrites);
            Assert.Empty(fake.Flash);
        }

        [Fact]
        public async Task WaitsForBusyProgrammerBeforeStarting()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(40);
            fake.BusyReadsAtStart = 10;

            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.Equal(Words(file), fake.Flash);
        }

        [Fact]
        public async Task StopsWhenEraseFails()
        {
            var fake = new FakeHub { EraseFails = true };
            using var hub = await Connect(fake);

            var ex = await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(TestBitFile.OfWords(40), new RecordingProgress()));

            Assert.Equal("Error while clearing flash.", ex.Message);
            Assert.Empty(fake.Flash);
        }

        [Fact]
        public async Task StopsAtTheChunkWhereWriteFails()
        {
            var fake = new FakeHub { WriteFailsAtWord = 40 };
            using var hub = await Connect(fake);

            var ex = await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(TestBitFile.OfWords(100), new RecordingProgress()));

            Assert.Equal("Error while writing flash.", ex.Message);
            // The error is seen after the chunk holding word 40 (words 33-48)
            Assert.Equal(48, fake.Flash.Count);
        }

        [Fact]
        public async Task TimesOutWhenProgrammerNeverAcceptsData()
        {
            var fake = new FakeHub { NeverReady = true };
            using var hub = await Connect(fake);

            var ex = await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(TestBitFile.OfWords(40), new RecordingProgress()));

            Assert.Equal("Operation Timeout", ex.Message);
            Assert.Empty(fake.Flash);
        }

        public static TheoryData<string> Failures => ["erase", "write", "timeout"];

        static void Fail(FakeHub fake, string failure)
        {
            switch (failure)
            {
                case "erase": fake.EraseFails = true; break;
                case "write": fake.WriteFailsAtWord = 40; break;
                case "timeout": fake.NeverReady = true; break;
            }
        }

        [Theory]
        [MemberData(nameof(Failures))]
        public async Task DisablesProgrammerAfterFailure(string failure)
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            Fail(fake, failure);

            await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(TestBitFile.OfWords(100), new RecordingProgress()));

            Assert.Equal((uint)ProgrammingStatus.DISABLE, fake.ProgramWrites[^1]);
        }

        [Theory]
        [MemberData(nameof(Failures))]
        public async Task KeepsHeadstagePoweredAfterFailure(string failure)
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            int writesBefore = fake.PortVoltageWrites.Count;
            Fail(fake, failure);

            await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(TestBitFile.OfWords(100), new RecordingProgress()));

            Assert.Equal(writesBefore, fake.PortVoltageWrites.Count);
            Assert.True(hub.CheckLinkState());
        }

        [Fact]
        public async Task RetryAfterFailedWriteWritesWholeImage()
        {
            var fake = new FakeHub { WriteFailsAtWord = 40 };
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(100);
            await Assert.ThrowsAsync<IOException>(() => hub.UpdateFirmware(file, new RecordingProgress()));

            fake.WriteFailsAtWord = null;
            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.Equal(Words(file), fake.Flash);
        }
    }
}
