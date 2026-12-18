using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace OnixHubUpdater.Tests
{
    /// <summary>
    /// Builds hub firmware files in the format bf_prep writes, with fields that
    /// can be corrupted to test validation.
    /// </summary>
    internal sealed class BitFileBuilder
    {
        public const int HeaderSize = 64;

        public string Signature { get; set; } = "ONIXHUBX";
        public ushort Version { get; set; } = 1;
        public ushort HardwareId { get; set; } = 4;
        public ushort HardwareRev { get; set; } = 0x0200;
        public ushort FwVersion { get; set; } = 0x0005;
        public byte[] Payload { get; set; } = RandomPayload(1024);

        /// <summary>Overrides the length field, which normally is the payload length.</summary>
        public ulong? Length { get; set; }

        /// <summary>Overrides the hash field, which normally is the payload's SHA-1.</summary>
        public byte[]? Hash { get; set; }

        /// <summary>Bytes appended after the payload, not counted in the length.</summary>
        public byte[] Trailer { get; set; } = [];

        public byte[] Build()
        {
            var file = new byte[HeaderSize + Payload.Length + Trailer.Length];
            var header = file.AsSpan(0, HeaderSize);
            Encoding.ASCII.GetBytes(Signature).AsSpan(0, 8).CopyTo(header);
            BinaryPrimitives.WriteUInt16LittleEndian(header[8..], Version);
            BinaryPrimitives.WriteUInt16LittleEndian(header[10..], HardwareId);
            BinaryPrimitives.WriteUInt16LittleEndian(header[12..], HardwareRev);
            BinaryPrimitives.WriteUInt16LittleEndian(header[14..], FwVersion);
            BinaryPrimitives.WriteUInt64LittleEndian(header[16..], Length ?? (ulong)Payload.Length);
            (Hash ?? SHA1.HashData(Payload)).CopyTo(header[24..]);
            Payload.CopyTo(file, HeaderSize);
            Trailer.CopyTo(file, HeaderSize + Payload.Length);
            return file;
        }

        public FileInfo WriteTo(string directory)
        {
            var path = Path.Combine(directory, Path.GetRandomFileName() + ".onix");
            File.WriteAllBytes(path, Build());
            return new FileInfo(path);
        }

        public static byte[] RandomPayload(int length, int seed = 1)
        {
            var payload = new byte[length];
            new Random(seed).NextBytes(payload);
            return payload;
        }
    }

    /// <summary>
    /// A temporary directory removed when the test finishes.
    /// </summary>
    internal sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("hub-updater-tests-").FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
