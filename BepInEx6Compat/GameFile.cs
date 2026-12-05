using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Reading and writing text files with only the calls Nomad Drive's own trimmed mscorlib has, so the mod
/// doesn't need the extra files from BepInEx for Nomad Drive (File.ReadAllLines(path), File.ReadLines,
/// File.WriteAllLines and File.AppendAllLines are missing from the game's copy).
/// </summary>
internal static class GameFile
{
	/// <summary>Every line of a text file (UTF-8, or whatever its byte order mark says).</summary>
	public static string[] ReadAllLines(string path)
	{
		return File.ReadAllLines(path, Encoding.UTF8);
	}

	/// <summary>The lines of a text file, read one at a time.</summary>
	public static IEnumerable<string> ReadLines(string path)
	{
		using (StreamReader reader = new StreamReader(path, Encoding.UTF8, true))
		{
			string line;
			while ((line = reader.ReadLine()) != null)
			{
				yield return line;
			}
		}
	}

	/// <summary>Writes the lines to the file (UTF-8 without a byte order mark), replacing what was there.</summary>
	public static void WriteAllLines(string path, IEnumerable<string> lines)
	{
		Write(path, lines, append: false);
	}

	/// <summary>Adds the lines to the end of the file, making it if it isn't there.</summary>
	public static void AppendAllLines(string path, IEnumerable<string> lines)
	{
		Write(path, lines, append: true);
	}

	private static void Write(string path, IEnumerable<string> lines, bool append)
	{
		using (StreamWriter writer = new StreamWriter(path, append, new UTF8Encoding(false)))
		{
			foreach (string line in lines)
			{
				writer.WriteLine(line);
			}
		}
	}
}
