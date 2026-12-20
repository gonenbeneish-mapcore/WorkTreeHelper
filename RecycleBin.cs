using System.IO;
using System.Runtime.InteropServices;

namespace WorktreeHelper;

/// <summary>Moves files and folders to the Recycle Bin rather than deleting them outright.</summary>
public static class RecycleBin
{
    /// <summary>
    /// Sends each of <paramref name="paths"/> that still exists to the Recycle Bin, in one go.
    /// Where it cannot hold them - a network drive, or more than it has room for - Windows asks
    /// before deleting them for good, and saying no to that leaves them where they are.
    /// </summary>
    /// <exception cref="InvalidOperationException">Windows could not move them, or was told not to.</exception>
    public static void Send(IEnumerable<string> paths)
    {
        var existing = paths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (existing.Count == 0) return;

        var op = new SHFILEOPSTRUCTW
        {
            wFunc = FO_DELETE,
            // The list ends with an empty name: each path is followed by NUL, and the whole by another.
            pFrom = string.Concat(existing.Select(p => p + '\0')) + '\0',
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI | FOF_WANTNUKEWARNING,
        };
        var result = SHFileOperationW(ref op);
        if (result != 0)
            throw new InvalidOperationException($"Could not move {Describe(existing)} to the Recycle Bin (error 0x{result:x}).");
        if (op.fAnyOperationsAborted)
            throw new InvalidOperationException($"{Describe(existing)} left where {(existing.Count == 1 ? "it was" : "they were")}: not deleted for good.");
    }

    private static string Describe(List<string> paths) =>
        paths.Count == 1 ? Path.GetFileName(paths[0].TrimEnd('\\')) : $"{paths.Count} untracked files";

    private const uint FO_DELETE = 3;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOERRORUI = 0x0400;
    private const ushort FOF_WANTNUKEWARNING = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCTW
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperationW(ref SHFILEOPSTRUCTW op);
}
