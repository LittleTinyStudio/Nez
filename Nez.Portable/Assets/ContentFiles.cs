using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Nez
{
	/// <summary>Opens game assets from Content.pak or loose files using their normal content paths.</summary>
	public static class ContentFiles
	{
		static readonly Lazy<ContentPak> Pak = new(() =>
		{
			var file = Path.Combine(AppContext.BaseDirectory, ContentPak.FileName);
			return File.Exists(file) ? new ContentPak(file) : null;
		});

		/// <summary>Opens a readable stream for a game asset. The caller owns the stream.</summary>
		public static Stream OpenStream(string path)
		{
			return TryOpenPacked(path) ??
			       (Path.IsPathRooted(path) ? File.OpenRead(path) : TitleContainer.OpenStream(path));
		}

		/// <summary>Lists matching assets using paths relative to the game directory.</summary>
		public static string[] GetFiles(string directory, string searchPattern, bool recursive = false)
		{
			var fullDirectory = GetFullPath(directory);
			var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var prefix = GetRelativePath(fullDirectory).TrimEnd('/') + "/";
			if (prefix.StartsWith("Content/", StringComparison.OrdinalIgnoreCase) && Pak.Value is { } pak)
			{
				foreach (var path in pak.Paths)
				{
					if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
						continue;

					var nameStart = path.LastIndexOf('/') + 1;
					if ((recursive || nameStart == prefix.Length) &&
					    FileSystemName.MatchesSimpleExpression(searchPattern, path.AsSpan(nameStart)))
						paths.Add(path);
				}
			}

			if (Directory.Exists(fullDirectory))
			{
				var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
				foreach (var path in Directory.EnumerateFiles(fullDirectory, searchPattern, searchOption))
					paths.Add(GetRelativePath(path));
			}

			return paths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
		}

		internal static Stream TryOpenPacked(string path)
		{
			var relative = GetRelativePath(path);
			return relative.StartsWith("Content/", StringComparison.OrdinalIgnoreCase)
				? Pak.Value?.TryOpen(relative)
				: null;
		}

		static string GetRelativePath(string path)
		{
			return Path.GetRelativePath(AppContext.BaseDirectory, GetFullPath(path)).Replace('\\', '/');
		}

		static string GetFullPath(string path)
		{
			ArgumentNullException.ThrowIfNull(path);
			return Path.GetFullPath(path.Replace('\\', '/'), AppContext.BaseDirectory);
		}
	}
}
