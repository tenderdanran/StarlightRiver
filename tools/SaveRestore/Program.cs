using System.Diagnostics;
using System.IO.Compression;
using System.Text;

namespace SaveRestore;

/// <summary>
/// 把「Starlight River 完全汉化版」保存过的存档还原为官方版可读：
/// 存档内部记录的内容名 StarLightRiverZhSand 改为 StarlightRiver。
/// .tplr / .twld 是整体 gzip 压缩的 tML 标签数据，字符串以“一个长度字节 + 内容”存放。
/// </summary>
internal static class Program
{
	private const string NewName = "StarLightRiverZhSand";
	private const string OldName = "StarlightRiver";
	private const string BackupSuffix = ".before-restore.bak";

	private static readonly byte[] NewNameBytes = Encoding.UTF8.GetBytes(NewName);

	private static int Main(string[] args)
	{
		Console.OutputEncoding = Encoding.UTF8;
		Console.WriteLine("Starlight River 完全汉化版 → 官方版 存档还原工具");
		Console.WriteLine("把存档里记录的 " + NewName + " 还原为 " + OldName + "，之后即可换回官方版继续游玩。");
		Console.WriteLine();

		if (Process.GetProcessesByName("tModLoader").Length > 0) {
			Console.WriteLine("检测到游戏正在运行。请先完全关闭游戏，再运行本工具。");
			return 2;
		}

		List<string> files = args.Length > 0 ? [.. args] : FindSaveFiles();

		if (files.Count == 0) {
			Console.WriteLine("没有找到存档文件。也可以把 .tplr / .twld 文件拖到本工具上。");
			return 1;
		}

		int changed = 0, skipped = 0, failed = 0;

		foreach (string path in files.Distinct(StringComparer.OrdinalIgnoreCase)) {
			if (!File.Exists(path)) {
				Console.WriteLine("[跳过] 文件不存在：" + path);
				failed++;
				continue;
			}

			try
			{
				string? result = ConvertFile(path);

				if (result == null) {
					Console.WriteLine("[无需处理] " + Path.GetFileName(path));
					skipped++;
				}
				else {
					Console.WriteLine("[已还原]   " + Path.GetFileName(path) + result);
					changed++;
				}
			}
			catch (Exception e)
			{
				Console.WriteLine("[失败]     " + Path.GetFileName(path) + "：" + e.Message);
				Console.WriteLine("           文件未被改动。");
				failed++;
			}
		}

		Console.WriteLine();
		Console.WriteLine($"完成：已还原 {changed} 个，无需处理 {skipped} 个，失败 {failed} 个。");

		if (changed > 0)
			Console.WriteLine($"原文件已备份为同目录下的 *{BackupSuffix}。");

		return failed > 0 ? 1 : 0;
	}

	private static List<string> FindSaveFiles()
	{
		string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Terraria", "tModLoader");
		var files = new List<string>();

		foreach (string sub in new[] { "Players", "Worlds" })
			AddFiles(Path.Combine(root, sub), files);

		return files;
	}

	private static void AddFiles(string dir, List<string> files)
	{
		if (!Directory.Exists(dir))
			return;

		foreach (string pattern in new[] { "*.tplr", "*.twld" })
			files.AddRange(Directory.GetFiles(dir, pattern));
	}

	/// <summary>返回附加信息；不需要改动时返回 null。改动前先备份。</summary>
	private static string? ConvertFile(string path)
	{
		byte[] raw = File.ReadAllBytes(path);

		if (raw.Length < 2 || raw[0] != 0x1f || raw[1] != 0x8b)
			return null; // 不是 tML 的压缩标签文件

		byte[] data;
		using (var input = new MemoryStream(raw))
		using (var gzip = new GZipStream(input, CompressionMode.Decompress))
		using (var output = new MemoryStream())
		{
			gzip.CopyTo(output);
			data = output.ToArray();
		}

		int changedCount = 0, refusedCount = 0;
		var result = new MemoryStream(data.Length);
		int copiedUpTo = 0, index = 0;

		while ((index = IndexOf(data, NewNameBytes, index)) >= 0) {
			// 只有“前一个字节等于这个字符串的总长”才是 TagIO 的短字符串，长度字节才需要跟着改
			int length = PrintableLength(data, index);
			bool shortString = index > copiedUpTo && index > 0 && data[index - 1] == length && length < 128;

			if (!shortString) {
				index += NewNameBytes.Length;
				refusedCount++;
				continue;
			}

			result.Write(data, copiedUpTo, index - 1 - copiedUpTo);
			result.WriteByte((byte)(length - NewName.Length + OldName.Length));
			result.Write(Encoding.UTF8.GetBytes(OldName));
			copiedUpTo = index + NewName.Length;
			index = copiedUpTo;
			changedCount++;
		}

		if (changedCount == 0)
			return refusedCount > 0 ? throw new InvalidDataException($"发现 {refusedCount} 处名字不是预期的存储格式，为避免损坏存档未做改动") : null;

		result.Write(data, copiedUpTo, data.Length - copiedUpTo);

		string backup = path + BackupSuffix;
		if (!File.Exists(backup))
			File.Copy(path, backup);

		using (var output = new FileStream(path, FileMode.Create, FileAccess.Write))
		using (var gzip = new GZipStream(output, CompressionLevel.Optimal))
			gzip.Write(result.ToArray());

		return $"（还原 {changedCount} 处" + (refusedCount > 0 ? $"，另有 {refusedCount} 处格式不符未改" : "") + "）";
	}

	private static int PrintableLength(byte[] data, int start)
	{
		int end = start;
		while (end < data.Length && data[end] >= 0x20 && data[end] < 0x7f)
			end++;
		return end - start;
	}

	private static int IndexOf(byte[] data, byte[] pattern, int start)
	{
		for (int i = start; i <= data.Length - pattern.Length; i++) {
			int k = 0;
			while (k < pattern.Length && data[i + k] == pattern[k])
				k++;
			if (k == pattern.Length)
				return i;
		}

		return -1;
	}
}
