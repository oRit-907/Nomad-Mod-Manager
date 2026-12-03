using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace NomadModManager;

internal sealed class DownloadsScan
{
	internal sealed class Entry
	{
		public string Path;

		public long Length;

		public DateTime Written;

		public DateTime Created;

		public bool CanOpen;
	}

	internal sealed class Snapshot
	{
		public readonly List<Entry> Archives = new List<Entry>();

		public bool Busy;

		public int Number;
	}

	private static readonly string[] ArchiveExt = new string[4] { ".zip", ".7z", ".rar", ".dll" };

	private static readonly string[] PartialExt = new string[4] { ".crdownload", ".part", ".partial", ".download" };

	private readonly object _lock = new object();

	private Snapshot _latest = new Snapshot();

	private Thread _thread;

	private volatile bool _run;

	private List<string> _dirs = new List<string>();

	private DateTime _since;

	private int _number;

	public Snapshot Latest
	{
		get
		{
			lock (_lock)
			{
				return _latest;
			}
		}
	}

	public void Start(List<string> dirs, DateTime since)
	{
		Stop();
		_dirs = new List<string>(dirs);
		_since = since;
		lock (_lock)
		{
			_latest = new Snapshot();
		}
		_run = true;
		_thread = new Thread(Loop)
		{
			IsBackground = true,
			Name = "NomadModManager downloads",
			Priority = ThreadPriority.BelowNormal
		};
		_thread.Start();
	}

	public void Stop()
	{
		_run = false;
		_thread = null;
	}

	private void Loop()
	{
		while (_run)
		{
			try
			{
				Snapshot snapshot = new Snapshot
				{
					Number = ++_number
				};
				DateTime now = DateTime.Now;
				foreach (string dir in _dirs)
				{
					FileInfo[] files;
					try
					{
						files = new DirectoryInfo(dir).GetFiles();
					}
					catch
					{
						continue;
					}
					FileInfo[] array = files;
					foreach (FileInfo fileInfo in array)
					{
						if (!_run)
						{
							return;
						}
						string value = fileInfo.Extension.ToLowerInvariant();
						try
						{
							if (Array.IndexOf(PartialExt, value) >= 0)
							{
								if ((now - fileInfo.LastWriteTime).TotalMinutes < 2.0)
								{
									snapshot.Busy = true;
								}
							}
							else
							{
								if (Array.IndexOf(ArchiveExt, value) < 0)
								{
									continue;
								}
								DateTime lastWriteTime = fileInfo.LastWriteTime;
								if ((now - lastWriteTime).TotalHours >= 24.0 && lastWriteTime < _since && fileInfo.CreationTime < _since)
								{
									continue;
								}
								Entry entry = new Entry
								{
									Path = fileInfo.FullName,
									Length = fileInfo.Length,
									Written = lastWriteTime,
									Created = fileInfo.CreationTime
								};
								if ((entry.Written >= _since || entry.Created >= _since) && entry.Length > 0)
								{
									try
									{
										using (File.Open(entry.Path, FileMode.Open, FileAccess.Read, FileShare.Read))
										{
										}
										entry.CanOpen = true;
									}
									catch
									{
									}
								}
								snapshot.Archives.Add(entry);
								continue;
							}
						}
						catch
						{
						}
					}
				}
				lock (_lock)
				{
					_latest = snapshot;
				}
			}
			catch
			{
			}
			for (int j = 0; j < 10; j++)
			{
				if (!_run)
				{
					break;
				}
				Thread.Sleep(100);
			}
		}
	}
}
