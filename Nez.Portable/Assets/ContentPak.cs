using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using K4os.Compression.LZ4;

namespace Nez
{
	sealed class ContentPak
	{
		internal const string FileName = "Content.pak";
		internal const int BlockSize = 128 * 1024;
		const uint Magic = 0x4B41504E; // NPAK
		const int Version = 2;
		const int MaxPathBytes = 4096;
		static readonly Encoding PathEncoding = new UTF8Encoding(false, true);

		readonly record struct Entry(long Offset, long OriginalSize, long[] BlockOffsets);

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
			const int minEntrySize = sizeof(int) + 1 + 2 * sizeof(long);
			if (entryCount < 0 || entryCount > (stream.Length - stream.Position) / minEntrySize)
				throw new InvalidDataException($"Invalid entry count in '{filePath}'.");

			for (var i = 0; i < entryCount; i++)
			{
				var pathLength = reader.ReadInt32();
				if (pathLength <= 0 || pathLength > MaxPathBytes)
					throw new InvalidDataException($"Invalid asset path length in '{filePath}'.");

				var pathBytes = new byte[pathLength];
				stream.ReadExactly(pathBytes);
				var path = PathEncoding.GetString(pathBytes);
				var originalSize = reader.ReadInt64();
				var storedSize = reader.ReadInt64();
				if (!IsAssetPath(path) || storedSize < 0 || originalSize < storedSize ||
				    storedSize > stream.Length - stream.Position)
					throw new InvalidDataException($"Invalid entry '{path}' in '{filePath}'.");

				var offset = stream.Position;
				stream.Seek(storedSize, SeekOrigin.Current);
				var blocks = storedSize < originalSize
					? ReadBlockOffsets(reader, offset, storedSize, originalSize, path)
					: null;
				if (!_entries.TryAdd(path, new Entry(offset, originalSize, blocks)))
					throw new InvalidDataException($"Duplicate entry '{path}' in '{filePath}'.");
			}

			if (stream.Position != stream.Length)
				throw new InvalidDataException($"Unexpected data at the end of '{filePath}'.");
		}

		internal Stream TryOpen(string path)
		{
			if (!_entries.TryGetValue(path, out var entry))
				return null;

			return new PakEntryStream(File.OpenRead(_filePath), entry.Offset, entry.OriginalSize, entry.BlockOffsets);
		}

		internal static void Write(Stream stream, IReadOnlyList<(string Path, string Source)> files)
		{
			using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
			writer.Write(Magic);
			writer.Write(Version);
			writer.Write(files.Count);
			var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var buffer = new byte[BlockSize];
			var compressed = new byte[LZ4Codec.MaximumOutputSize(BlockSize)];
			var blockSizes = new List<int>();
			foreach (var (path, source) in files)
			{
				var pathBytes = PathEncoding.GetBytes(path);
				if (!IsAssetPath(path) || pathBytes.Length > MaxPathBytes || !paths.Add(path))
					throw new InvalidDataException($"Invalid or duplicate Nez PAK path '{path}'.");

				using var input = File.OpenRead(source);
				var length = input.Length;
				writer.Write(pathBytes.Length);
				writer.Write(pathBytes);
				writer.Write(length);
				writer.Write(length); // Backfilled when the compressed payload saves space.
				var payloadOffset = stream.Position;
				blockSizes.Clear();
				for (var remaining = length; remaining > 0;)
				{
					var size = (int)Math.Min(remaining, BlockSize);
					var data = buffer.AsSpan(0, size);
					input.ReadExactly(data);
					var compressedSize = LZ4Codec.Encode(data, compressed, LZ4Level.L09_HC);
					var useCompressed = compressedSize > 0 && compressedSize < size;
					writer.Write(useCompressed ? compressed.AsSpan(0, compressedSize) : data);
					blockSizes.Add(useCompressed ? compressedSize : size);
					remaining -= size;
				}

				var payloadEnd = stream.Position;
				var storedSize = payloadEnd - payloadOffset;
				if (length - storedSize > (long)blockSizes.Count * sizeof(int))
				{
					stream.Position = payloadOffset - sizeof(long);
					writer.Write(storedSize);
					stream.Position = payloadEnd;
					foreach (var size in blockSizes)
						writer.Write(size);
				}
				else if (storedSize < length)
				{
					stream.Position = payloadOffset;
					input.Position = 0;
					// Compression saved too little to pay for the block table.
					for (var remaining = length; remaining > 0;)
					{
						var size = (int)Math.Min(remaining, BlockSize);
						input.ReadExactly(buffer.AsSpan(0, size));
						writer.Write(buffer.AsSpan(0, size));
						remaining -= size;
					}
				}
			}
		}

		// V2 entries store the payload first. Compressed entries follow it with one
		// stored size per logical block. A block of equal size is stored verbatim.
		long[] ReadBlockOffsets(BinaryReader reader, long offset, long storedSize, long originalSize, string path)
		{
			var stream = reader.BaseStream;
			var blockCount = (originalSize - 1) / BlockSize + 1;
			if (blockCount >= Array.MaxLength || blockCount > storedSize ||
			    blockCount > (stream.Length - stream.Position) / sizeof(int))
				throw new InvalidDataException($"Invalid block count for '{path}' in '{_filePath}'.");

			var offsets = new long[blockCount + 1];
			var payloadEnd = offset + storedSize;
			var remaining = originalSize;
			for (var i = 0; i < blockCount; i++)
			{
				offsets[i] = offset;
				var size = reader.ReadInt32();
				var blockLength = Math.Min(remaining, BlockSize);
				// Each LZ4 length extension byte contributes at most 255 decoded bytes.
				if (size <= 0 || size > blockLength || blockLength > (long)size * 255 || size > payloadEnd - offset)
					throw new InvalidDataException($"Invalid block size for '{path}' in '{_filePath}'.");

				offset += size;
				remaining -= blockLength;
			}

			if (offset != payloadEnd)
				throw new InvalidDataException($"Block lengths do not match the payload for '{path}' in '{_filePath}'.");

			offsets[^1] = payloadEnd;
			return offsets;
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
