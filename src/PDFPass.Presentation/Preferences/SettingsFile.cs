using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace PDFPass.Preferences;

internal static class SettingsFile
{
    internal static FileStream AcquireLock(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Keep the lock file in place so every process locks the same file.
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (elapsed.Elapsed < TimeSpan.FromSeconds(2))
            {
                Thread.Sleep(20);
            }
        }
    }

    internal static void Replace(string path, Action<FileStream> write)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        var ownsTemporaryFile = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporaryFile = true;
                write(stream);
                stream.Flush(flushToDisk: true);
            }

            MoveIntoPlace(temporaryPath, path);
            ownsTemporaryFile = false;
        }
        finally
        {
            if (ownsTemporaryFile)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (PersistenceErrors.IsUnavailable(exception))
                {
                    // Preserve the original write or replacement failure.
                }
            }
        }
    }

    private static void MoveIntoPlace(string temporaryPath, string path)
    {
        const int accessDenied = unchecked((int)0x80070005);
        const int sharingViolation = unchecked((int)0x80070020);

        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                File.Move(temporaryPath, path, overwrite: true);
                return;
            }
            catch (Exception exception) when (OperatingSystem.IsWindows() &&
                exception.HResult is accessDenied or sharingViolation &&
                elapsed.Elapsed < TimeSpan.FromSeconds(2))
            {
                // Windows can deny replacement while a reader still has the destination open.
                Thread.Sleep(20);
            }
        }
    }
}
