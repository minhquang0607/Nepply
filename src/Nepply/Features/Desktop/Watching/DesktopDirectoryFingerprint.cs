using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Nepply.Services;

/// <summary>
/// Lightweight, zero-COM directory metadata digest used to skip idle Desktop helper spawns
/// when direct filesystem entries have not changed.
/// </summary>
internal static class DesktopDirectoryFingerprint
{
    internal static string? Compute(string directory)
    {
        try
        {
            if (!Directory.Exists(directory)) return null;
            var entries = new DirectoryInfo(directory)
                .EnumerateFileSystemInfos()
                .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase);

            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            Span<byte> meta = stackalloc byte[20];
            foreach (var entry in entries)
            {
                byte[] nameBytes = Encoding.UTF8.GetBytes(entry.Name);
                hash.AppendData(nameBytes);
                BinaryPrimitives.WriteInt32LittleEndian(meta[0..4], (int)entry.Attributes);
                BinaryPrimitives.WriteInt64LittleEndian(meta[4..12], entry.LastWriteTimeUtc.Ticks);
                long length = entry is FileInfo file ? file.Length : -1L;
                BinaryPrimitives.WriteInt64LittleEndian(meta[12..20], length);
                hash.AppendData(meta);
            }
            return Convert.ToHexString(hash.GetHashAndReset());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            return null;
        }
    }
}
