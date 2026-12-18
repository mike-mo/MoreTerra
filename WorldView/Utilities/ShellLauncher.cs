using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace MoreTerra.Utilities
{
	// Opens files, folders and web pages with their Windows shell association. On .NET (Core)
	// Process.Start doesn't use the shell by default, so a plain path or URL would fail.
	public static class ShellLauncher
	{
		public static Boolean TryOpen(String target, out String error)
		{
			error = null;
			try
			{
				ProcessStartInfo info = new ProcessStartInfo(target) { UseShellExecute = true };
				using (Process.Start(info)) { }
				return true;
			}
			catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException ||
				ex is FileNotFoundException || ex is PlatformNotSupportedException)
			{
				error = ex.Message;
				return false;
			}
		}

		// Only opens an existing .png file, so a render never launches anything else.
		public static Boolean TryOpenImage(String path, out String error)
		{
			String full = Path.GetFullPath(path);
			if (!String.Equals(Path.GetExtension(full), ".png", StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
			{
				error = "The map image was not found at " + full;
				return false;
			}
			return TryOpen(full, out error);
		}

		public static Boolean TryOpenFolder(String path, out String error)
		{
			String full = Path.GetFullPath(path);
			if (!Directory.Exists(full))
			{
				error = "The folder does not exist: " + full;
				return false;
			}
			return TryOpen(full, out error);
		}
	}
}
