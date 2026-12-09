using Nez;

if (args.Length != 2)
{
	Console.Error.WriteLine("Usage: dotnet Nez.Pak.dll <publish asset manifest> <output.pak>");
	return 1;
}

var outputPath = Path.GetFullPath(args[1]);
var temporaryPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
try
{
	var files = File.ReadLines(args[0])
		.Select(line =>
		{
			var separator = line.IndexOf('\t');
			if (separator <= 0 || separator == line.Length - 1)
				throw new InvalidDataException($"Invalid asset manifest line '{line}'.");

			return (Path: line[..separator].Replace('\\', '/'), Source: line[(separator + 1)..]);
		})
		.OrderBy(entry => entry.Path, StringComparer.Ordinal)
		.ToArray();

	using (var output = File.Create(temporaryPath))
		ContentPak.Write(output, files);

	File.Move(temporaryPath, outputPath, overwrite: true);
	Console.WriteLine($"Packed {files.Length} assets into {Path.GetFileName(outputPath)} ({new FileInfo(outputPath).Length:N0} bytes).");
	return 0;
}
catch (Exception exception)
{
	Console.Error.WriteLine($"Nez PAK: {exception.Message}");
	return 1;
}
finally
{
	File.Delete(temporaryPath);
}
