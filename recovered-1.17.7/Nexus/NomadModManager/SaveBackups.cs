using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace NomadModManager;

internal static class SaveBackups
{
	internal sealed class Backup
	{
		public string Dir = "";

		public string Reason = "";

		public DateTime Time;

		public long Size;

		public int Files;

		public bool Auto;
	}

	private static DateTime _last = DateTime.MinValue;

	private static List<Backup> _list;

	private static long _total;

	private static float _listedAt;

	private static volatile bool _stale = true;

	public static string SaveDir => Application.persistentDataPath;

	public static string BackupDir => Path.Combine(Pending.Dir(Paths.GameRootPath), "save-backups");

	public static bool Automatic => ModManagerPlugin.I?.BackupsOn?.Value ?? true;

	public static int Keep => Mathf.Clamp(ModManagerPlugin.I?.BackupsKept?.Value ?? 5, 1, 50);

	public static int MaxMb => Mathf.Clamp(ModManagerPlugin.I?.BackupsMaxMb?.Value ?? 500, 0, 100000);

	private static long MaxBytes => (long)MaxMb * 1024L * 1024;

	public static long TotalSize => _total;

	private static bool Skip(string rel)
	{
		string fileName = Path.GetFileName(rel);
		string text = rel.Split('/', '\\')[0];
		if (!fileName.EndsWith(".log", StringComparison.OrdinalIgnoreCase) && !fileName.EndsWith(".dmp", StringComparison.OrdinalIgnoreCase) && !fileName.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) && !text.Equals("Unity", StringComparison.OrdinalIgnoreCase) && !text.Equals("Crashes", StringComparison.OrdinalIgnoreCase) && !text.Equals("ShaderCache", StringComparison.OrdinalIgnoreCase))
		{
			return text.Equals("il2cpp", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static List<(string Full, string Rel)> SaveFiles(string root)
	{
		List<(string, string)> list = new List<(string, string)>();
		if (!Directory.Exists(root))
		{
			return list;
		}
		string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
		foreach (string text in files)
		{
			string text2 = text.Substring(root.Length).TrimStart('\\', '/');
			if (!Skip(text2))
			{
				list.Add((text, text2));
			}
		}
		return list;
	}

	public static string SizeText(long bytes)
	{
		if (bytes < 1073741824)
		{
			if (bytes < 1048576)
			{
				return Math.Max((bytes > 0) ? 1 : 0, bytes / 1024) + " KB";
			}
			return bytes / 1048576 + " MB";
		}
		return ((double)bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
	}

	public static Backup Create(string reason, bool automatic)
	{
		try
		{
			if (automatic && (!Automatic || (DateTime.Now - _last).TotalMinutes < 5.0))
			{
				return null;
			}
			string saves = SaveDir;
			string backups = BackupDir;
			int keep = Keep;
			long max = MaxBytes;
			if (automatic)
			{
				_last = DateTime.Now;
				ThreadPool.QueueUserWorkItem(delegate
				{
					try
					{
						if (BackupStore.Create(backups, SaveFiles(saves), reason, automatic: true, DateTime.Now).Dir != null)
						{
							BackupStore.Prune(backups, keep, max);
							_stale = true;
							Activity.Add("Backed up your saves (" + reason + ")");
						}
					}
					catch (Exception ex2)
					{
						try
						{
							ManualLogSource log2 = ModManagerPlugin.Log;
							if (log2 != null)
							{
								log2.LogWarning((object)("Couldn't back up the saves: " + ex2.Message));
							}
						}
						catch
						{
						}
					}
				});
				return null;
			}
			BackupStore.Made made = BackupStore.Create(backups, SaveFiles(saves), reason, automatic: false, DateTime.Now);
			_stale = true;
			if (made.Dir == null)
			{
				return null;
			}
			_last = DateTime.Now;
			Activity.Add("Backed up your saves (" + reason + ")");
			return new Backup
			{
				Dir = made.Dir,
				Reason = reason,
				Time = DateTime.Now,
				Size = made.Size,
				Files = made.Files
			};
		}
		catch (Exception ex)
		{
			ManualLogSource log = ModManagerPlugin.Log;
			if (log != null)
			{
				log.LogWarning((object)("Couldn't back up the saves: " + ex.Message));
			}
			return null;
		}
	}

	public static void TidyAtStart()
	{
		try
		{
			string backups = BackupDir;
			int keep = Keep;
			long max = MaxBytes;
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					if (Directory.Exists(backups))
					{
						long bytes = BackupStore.TotalSize(backups);
						int num = BackupStore.Prune(backups, keep, max);
						if (num != 0)
						{
							long bytes2 = BackupStore.TotalSize(backups);
							_stale = true;
							string text = $"Removed {num} old automatic save backup(s): {SizeText(bytes)} before, {SizeText(bytes2)} now";
							Activity.Add(text);
							try
							{
								ManualLogSource log = ModManagerPlugin.Log;
								if (log != null)
								{
									log.LogMessage((object)(text + "."));
								}
								return;
							}
							catch
							{
								return;
							}
						}
					}
				}
				catch (Exception ex)
				{
					try
					{
						ManualLogSource log2 = ModManagerPlugin.Log;
						if (log2 != null)
						{
							log2.LogWarning((object)("Couldn't tidy the save backups: " + ex.Message));
						}
					}
					catch
					{
					}
				}
			});
		}
		catch
		{
		}
	}

	public static List<Backup> List()
	{
		if (_list != null && !_stale && Time.unscaledTime - _listedAt < 5f)
		{
			return _list;
		}
		_stale = false;
		_listedAt = Time.unscaledTime;
		List<Backup> list = new List<Backup>();
		long total = 0L;
		try
		{
			string backupDir = BackupDir;
			foreach (BackupStore.Info item in BackupStore.List(backupDir))
			{
				list.Add(new Backup
				{
					Dir = item.Dir,
					Reason = item.Reason,
					Time = item.Time,
					Size = item.Size,
					Files = item.Files,
					Auto = item.Auto
				});
			}
			total = BackupStore.TotalSize(backupDir);
		}
		catch
		{
		}
		_total = total;
		return _list = list;
	}

	public static void ApplyLimits()
	{
		string backups = BackupDir;
		int keep = Keep;
		long max = MaxBytes;
		ThreadPool.QueueUserWorkItem(delegate
		{
			try
			{
				if (BackupStore.Prune(backups, keep, max) > 0)
				{
					Activity.Add("Removed old automatic save backups (the limits changed)");
				}
			}
			catch
			{
			}
			_stale = true;
		});
	}

	public static string Restore(Backup b)
	{
		try
		{
			Create("before restoring the backup from " + b.Time.ToString("d MMM HH:mm"), automatic: false);
			BackupStore.Restore(BackupDir, b.Dir, SaveDir);
			_stale = true;
			Activity.Add("Restored the save backup from " + b.Time.ToString("d MMM HH:mm"));
			return null;
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	public static void Delete(Backup b)
	{
		try
		{
			BackupStore.Remove(BackupDir, b.Dir);
		}
		catch
		{
		}
		_stale = true;
	}

	public static int DeleteAutomatic()
	{
		int num = 0;
		try
		{
			num = BackupStore.RemoveAutomatic(BackupDir);
		}
		catch
		{
		}
		_stale = true;
		if (num > 0)
		{
			Activity.Add($"Deleted {num} automatic save backup(s)");
		}
		return num;
	}
}
