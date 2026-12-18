using System.Diagnostics;

namespace CSHubUpdater.Tests
{
    /// <summary>
    /// Checks that the updater reads the files bf_prep writes. Needs a Release
    /// x64 build of bf_prep: set BF_PREP_PATH to it, or build it in place
    /// (hub-tools/bf_prep/x64/Release/bf_prep.exe). Without it these tests are
    /// skipped, unless BF_PREP_PATH is set, in which case they fail.
    /// </summary>
    public sealed class BfPrepRoundTripTests : IDisposable
    {
        readonly TempDirectory temp = new();

        public void Dispose() => temp.Dispose();

        [Fact]
        public async Task ReadsTrimmedImageWithHeaderFields()
        {
            // An image followed by erased flash (0xFF), which bf_prep trims
            var image = BitFileBuilder.RandomPayload(1001);
            image[^1] = 0x00;
            var input = image.Concat(Enumerable.Repeat((byte)0xFF, 4096)).ToArray();

            var file = await PrepareAndLoad(input, "0002", "0103", "0004");

            Assert.Equal(2, file.HubId);
            Assert.Equal(0x0103, file.HwRevision);
            Assert.Equal(0x0004, file.FwVer);

            // bf_prep keeps the image rounded up to whole words, plus two more
            // words of the erased flash that follows it
            int expectedLength = 4 * (1000 / 4 + 3);
            Assert.Equal(input[..expectedLength], file.Data.ToArray());
        }

        [Fact]
        public async Task PadsImageThatEndsMidWord()
        {
            // With no erased flash after it, bf_prep keeps the whole file,
            // whose length is not a whole number of words
            var input = BitFileBuilder.RandomPayload(1001);
            input[^1] = 0x00;

            var file = await PrepareAndLoad(input, "0004", "0200", "0005");

            var data = file.Data.ToArray();
            Assert.Equal(1004, data.Length);
            Assert.Equal(input, data[..1001]);
            Assert.All(data[1001..], b => Assert.Equal(0xFF, b));
        }

        async Task<IHubBitFile> PrepareAndLoad(byte[] input, string hardwareId, string minHardwareRev, string firmwareVersion)
        {
            var bfPrep = FindBfPrep();
            var inputPath = Path.Combine(temp.Path, "image.bit");
            var outputPath = Path.Combine(temp.Path, "image.onix");
            File.WriteAllBytes(inputPath, input);

            var startInfo = new ProcessStartInfo(bfPrep)
            {
                ArgumentList = { hardwareId, minHardwareRev, firmwareVersion, inputPath, outputPath },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var process = Process.Start(startInfo)!;
            var output = await process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            var error = await process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            await process.WaitForExitAsync(TestContext.Current.CancellationToken);
            Assert.True(process.ExitCode == 0, $"bf_prep exited with {process.ExitCode}:\n{output}\n{error}");

            return await HubBitFile.CreateAsync(new FileInfo(outputPath), TestContext.Current.CancellationToken);
        }

        static string FindBfPrep()
        {
            var configured = Environment.GetEnvironmentVariable("BF_PREP_PATH");
            if (!string.IsNullOrEmpty(configured))
            {
                Assert.True(File.Exists(configured), $"BF_PREP_PATH is set to {configured}, which does not exist.");
                return configured;
            }

            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "bf_prep", "x64", "Release", "bf_prep.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            Assert.Skip("bf_prep.exe not found: build hub-tools/bf_prep (Release, x64) or set BF_PREP_PATH.");
            return null!;
        }
    }
}
