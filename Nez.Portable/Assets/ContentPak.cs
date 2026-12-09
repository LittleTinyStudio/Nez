using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using K4os.Compression.LZ4;

namespace Nez
{
	sealed class ContentPak
	{
		// NPAK v1 stores the entry count followed by each UTF-8 path, original size,
		// stored size, and payload. Equal sizes indicate an uncompressed payload.
		internal const string FileName = "Content.pak";
		const uint Magic = 0x4B41504E; // NPAK
		const int Version = 1;
		const int MaxPathBytes = 4096;
		static readonly Encoding PathEncoding = new UTF8Encoding(false, true);

		readonly record struct Entry(long Offset, int StoredSize, int OriginalSize);

		readonly string _filePath;
		readonly Dictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

		internal IEnumerable<string> Paths => _entries.Keys;

		internal ContentPak(string filePath)
		{
			_filePath = filePath;
			using var stream = File.OpenRead(filePath);
			using var reader = new BinaryReader(stream);
			if (reader.ReadUInt32() != Magic || reader.ReadInt32() != Version)
				throw new InvalidDataException($"Unsupported Nez PAK header in '{filePath}'.");

			var entryCount = reader.ReadInt32();
			if (entryCount < 0 || entryCount > (stream.Length - stream.Position) / 13)
				throw new InvalidDataException($"Invalid entry count in '{filePath}'.");

			for (var i = 0; i < entryCount; i++)
			{
				var pathLength = reader.ReadInt32();
				if (pathLength <= 0 || pathLength > MaxPathBytes)
					throw new InvalidDataException($"Invalid asset path length in '{filePath}'.");

				var pathBytes = new byte[pathLength];
				stream.ReadExactly(pathBytes);
				var path = PathEncoding.GetString(pathBytes);
				var originalSize = reader.ReadInt32();
				var storedSize = reader.ReadInt32();
				// Each LZ4 length extension byte contributes at most 255 decoded bytes.
				if (!IsAssetPath(path) || storedSize < 0 || originalSize < storedSize ||
				    originalSize > (long)storedSize * 255 || storedSize > stream.Length - stream.Position ||
				    !_entries.TryAdd(path, new Entry(stream.Position, storedSize, originalSize)))
					throw new InvalidDataException($"Invalid entry '{path}' in '{filePath}'.");

				stream.Seek(storedSize, SeekOrigin.Current);
			}

			if (stream.Position != stream.Length)
				throw new InvalidDataException($"Unexpected data at the end of '{filePath}'.");
		}

		internal Stream TryOpen(string path)
		{
			if (!_entries.TryGetValue(path, out var entry))
				return null;

			using var stream = File.OpenRead(_filePath);
			stream.Position = entry.Offset;
			var stored = new byte[entry.StoredSize];
			stream.ReadExactly(stored);
			if (entry.StoredSize == entry.OriginalSize)
				return new MemoryStream(stored, writable: false);

			var decoded = new byte[entry.OriginalSize];
			if (LZ4Codec.Decode(stored, decoded) != decoded.Length)
				throw new InvalidDataException($"Invalid LZ4 data for '{path}' in '{_filePath}'.");

			return new MemoryStream(decoded, writable: false);
		}

		internal static void Write(Stream stream, IReadOnlyList<(string Path, string Source)> files)
		{
			using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
			writer.Write(Magic);
			writer.Write(Version);
			writer.Write(files.Count);
			var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var (path, source) in files)
			{
				var pathBytes = PathEncoding.GetBytes(path);
				if (!IsAssetPath(path) || pathBytes.Length > MaxPathBytes || !paths.Add(path))
					throw new InvalidDataException($"Invalid or duplicate Nez PAK path '{path}'.");

				var data = File.ReadAllBytes(source);
				var compressed = new byte[LZ4Codec.MaximumOutputSize(data.Length)];
				var compressedSize = LZ4Codec.Encode(data, compressed, LZ4Level.L09_HC);
				var useCompressed = compressedSize > 0 && compressedSize < data.Length;
				writer.Write(pathBytes.Length);
				writer.Write(pathBytes);
				writer.Write(data.Length);
				writer.Write(useCompressed ? compressedSize : data.Length);
				writer.Write(useCompressed ? compressed.AsSpan(0, compressedSize) : data.AsSpan());
			}
		}

		static bool IsAssetPath(string path)
		{
			if (!path.StartsWith("Content/", StringComparison.OrdinalIgnoreCase) ||
			    path.IndexOfAny(new[] { '\\', ':', '\0' }) >= 0)
				return false;

			foreach (var part in path.Split('/'))
			{
				if (part.Length == 0 || part == "." || part == "..")
					return false;
			}

			return true;
		}
	}
}
