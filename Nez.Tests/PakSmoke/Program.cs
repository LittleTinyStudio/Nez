using Nez;

const string LargePath = "Content/large.bin";
const string RawPath = "Content/raw.bin";
const string EmptyPath = "Content/empty.bin";
var directory = Directory.CreateTempSubdirectory("NezPakSmoke-");
try
{
	var large = new byte[16 * 1024 * 1024 + 31];
	for (var i = 0; i < large.Length; i++)
		large[i] = (byte)(i / 83);

	// Use verbatim bytes for one block inside an otherwise compressible asset.
	var random = new Random(17);
	random.NextBytes(large.AsSpan(ContentPak.BlockSize, ContentPak.BlockSize));
	var raw = new byte[ContentPak.BlockSize + 65];
	random.NextBytes(raw);
	File.WriteAllBytes(Path.Combine(directory.FullName, "large.bin"), large);
	File.WriteAllBytes(Path.Combine(directory.FullName, "raw.bin"), raw);
	File.WriteAllBytes(Path.Combine(directory.FullName, "empty.bin"), Array.Empty<byte>());

	var path = Path.Combine(directory.FullName, "Content.pak");
	using (var output = File.Create(path))
	{
		ContentPak.Write(output, new[]
		{
			(LargePath, Path.Combine(directory.FullName, "large.bin")),
			(RawPath, Path.Combine(directory.FullName, "raw.bin")),
			(EmptyPath, Path.Combine(directory.FullName, "empty.bin"))
		});
	}

	var pak = new ContentPak(path);
	Check(pak.TryOpen("Content/missing.bin") == null, "Missing entry");

	var slice = new byte[64];
	var before = GC.GetAllocatedBytesForCurrentThread();
	using (var stream = pak.TryOpen(LargePath))
	{
		stream.Seek(ContentPak.BlockSize - 16, SeekOrigin.Begin);
		stream.ReadExactly(slice);
	}
	var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
	Check(slice.AsSpan().SequenceEqual(large.AsSpan(ContentPak.BlockSize - 16, slice.Length)), "Cross-block read");
	Check(allocated < 1024 * 1024, "Small read allocated more than 1 MiB");
	Console.WriteLine($"Allocated {allocated:N0} bytes for a {slice.Length}-byte read from a {large.Length:N0}-byte asset.");

	using (var stream = pak.TryOpen(LargePath))
	using (var concurrent = pak.TryOpen(LargePath))
	{
		Check(stream.CanRead && stream.CanSeek && !stream.CanWrite && stream.Length == large.Length, "Stream capabilities");
		var full = new byte[large.Length];
		stream.ReadExactly(full);
		Check(full.AsSpan().SequenceEqual(large), "Full block decode");

		concurrent.Seek(-31, SeekOrigin.End);
		Check(concurrent.Read(slice, 4, slice.Length - 4) == 31, "Read at logical end");
		Check(slice.AsSpan(4, 31).SequenceEqual(large.AsSpan(large.Length - 31)), "Final partial block");
		Check(concurrent.Seek(-1, SeekOrigin.Current) == large.Length - 1, "Relative seek");
		Check(concurrent.ReadByte() == large[^1] && concurrent.ReadByte() == -1, "End of entry");
		stream.Position = long.MaxValue;
		Check(stream.ReadByte() == -1, "Seek past end");
	}

	before = GC.GetAllocatedBytesForCurrentThread();
	using (var stream = pak.TryOpen("content/RAW.bin"))
		stream.ReadExactly(slice);
	Check(GC.GetAllocatedBytesForCurrentThread() - before < 64 * 1024, "Raw read allocated a whole entry");
	Check(slice.AsSpan().SequenceEqual(raw.AsSpan(0, slice.Length)), "Raw entry slice");
	CheckContent(pak.TryOpen(RawPath), raw);
	CheckContent(pak.TryOpen(EmptyPath), Array.Empty<byte>());

	// The first entry's block table follows its stored payload.
	using (var archive = File.Open(path, FileMode.Open, FileAccess.ReadWrite))
	using (var reader = new BinaryReader(archive))
	{
		archive.Position = 12;
		var nameLength = reader.ReadInt32();
		archive.Position += nameLength + sizeof(long);
		var storedLength = reader.ReadInt64();
		archive.Position += storedLength;
		archive.Write(new byte[sizeof(int)]);
	}
	try
	{
		_ = new ContentPak(path);
		throw new Exception("Invalid block length was accepted.");
	}
	catch (InvalidDataException)
	{
	}

	Console.WriteLine("PASS PAK v2 reads, seeks, raw and empty entries, and block validation.");
}
finally
{
	directory.Delete(recursive: true);
}

static void CheckContent(Stream stream, byte[] expected)
{
	using (stream)
	{
		var data = new byte[expected.Length];
		stream.ReadExactly(data);
		Check(data.AsSpan().SequenceEqual(expected) && stream.ReadByte() == -1, "Entry contents");
	}
}

static void Check(bool condition, string message)
{
	if (!condition)
		throw new Exception(message);
}
