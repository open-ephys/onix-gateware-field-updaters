namespace OnixHubUpdater.Tests
{
    public sealed class HubBitFileTests : IDisposable
    {
        readonly TempDirectory temp = new();

        public void Dispose() => temp.Dispose();

        Task<IHubBitFile> Load(BitFileBuilder builder) => Load(builder.WriteTo(temp.Path));

        static Task<IHubBitFile> Load(FileInfo file) => HubBitFile.CreateAsync(file, TestContext.Current.CancellationToken);

        [Fact]
        public async Task LoadsHeaderFieldsAndPayload()
        {
            var builder = new BitFileBuilder
            {
                HardwareId = 2,
                HardwareRev = 0x0103,
                FwVersion = 0x0004,
                Payload = BitFileBuilder.RandomPayload(4096),
            };

            var file = await Load(builder);

            Assert.Equal(2, file.HubId);
            Assert.Equal(0x0103, file.HwRevision);
            Assert.Equal(0x0004, file.FwVer);
            Assert.Equal(builder.Payload, file.Data.ToArray());
        }

        [Theory]
        [InlineData(1021, 1024)]
        [InlineData(1022, 1024)]
        [InlineData(1023, 1024)]
        public async Task PadsPayloadToWholeWordsWithErasedFlashValue(int length, int paddedLength)
        {
            var payload = BitFileBuilder.RandomPayload(length);

            var file = await Load(new BitFileBuilder { Payload = payload });

            var data = file.Data.ToArray();
            Assert.Equal(paddedLength, data.Length);
            Assert.Equal(payload, data[..length]);
            Assert.All(data[length..], b => Assert.Equal(0xFF, b));
        }

        [Fact]
        public async Task IgnoresBytesAfterDeclaredLength()
        {
            var builder = new BitFileBuilder { Trailer = [1, 2, 3, 4, 5, 6, 7, 8] };

            var file = await Load(builder);

            Assert.Equal(builder.Payload, file.Data.ToArray());
        }

        [Fact]
        public async Task RejectsWrongSignature()
        {
            var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Load(new BitFileBuilder { Signature = "ONIXHUBY" }));
            Assert.Contains("Invalid header", ex.Message);
        }

        [Fact]
        public async Task RejectsUnknownHeaderVersion()
        {
            var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Load(new BitFileBuilder { Version = 2 }));
            Assert.Contains("version", ex.Message);
        }

        [Fact]
        public async Task RejectsFileShorterThanDeclaredLength()
        {
            var builder = new BitFileBuilder { Payload = BitFileBuilder.RandomPayload(100), Length = 101 };

            var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Load(builder));
            Assert.Contains("smaller than reported", ex.Message);
        }

        [Fact]
        public async Task RejectsDeclaredLengthThatOverflows()
        {
            // A length this large wraps around when the header size is added to it
            var builder = new BitFileBuilder { Length = ulong.MaxValue - 10 };

            await Assert.ThrowsAsync<InvalidDataException>(() => Load(builder));
        }

        [Fact]
        public async Task RejectsHashMismatch()
        {
            var builder = new BitFileBuilder();
            builder.Hash = new byte[20];

            var ex = await Assert.ThrowsAsync<InvalidDataException>(() => Load(builder));
            Assert.Contains("Hashes do not match", ex.Message);
        }

        [Fact]
        public async Task RejectsCorruptedPayload()
        {
            var builder = new BitFileBuilder();
            var bytes = builder.Build();
            bytes[BitFileBuilder.HeaderSize + 10] ^= 0x01;
            var path = Path.Combine(temp.Path, "corrupt.onix");
            File.WriteAllBytes(path, bytes);

            await Assert.ThrowsAsync<InvalidDataException>(() => Load(new FileInfo(path)));
        }

        [Fact]
        public async Task RejectsFileShorterThanHeader()
        {
            var path = Path.Combine(temp.Path, "short.onix");
            File.WriteAllBytes(path, new BitFileBuilder().Build()[..(BitFileBuilder.HeaderSize - 1)]);

            await Assert.ThrowsAnyAsync<IOException>(() => Load(new FileInfo(path)));
        }

        [Fact]
        public async Task RejectsFileLargerThanFiveMebibytes()
        {
            var builder = new BitFileBuilder { Payload = new byte[5 * 1024 * 1024] };

            await Assert.ThrowsAsync<ArgumentException>(() => Load(builder));
        }

        [Fact]
        public async Task RejectsMissingFile()
        {
            await Assert.ThrowsAsync<FileNotFoundException>(() => Load(new FileInfo(Path.Combine(temp.Path, "missing.onix"))));
        }
    }
}
