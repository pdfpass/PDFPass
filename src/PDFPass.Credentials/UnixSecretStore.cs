using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using PDFPass.Preferences;

namespace PDFPass.Credentials;

[UnsupportedOSPlatform("windows")]
internal abstract class UnixSecretStore(string lockPath) : ISecretStore
{
    private const int ExclusiveNonBlocking = 2 | 4; // LOCK_EX | LOCK_NB
    private const int Interrupted = 4; // EINTR on Linux and macOS
    private readonly string _lockPath = Path.GetFullPath(lockPath);

    public string? ReadOwnerPassword() => ReadPassword();

    public string UpdateOwnerPassword(Func<string?, string> update)
    {
        using var writeLock = AcquireWriteLock();
        return UpdatePassword(update);
    }

    protected abstract string? ReadPassword();
    protected abstract string UpdatePassword(Func<string?, string> update);

    private FileStream AcquireWriteLock()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_lockPath)!);
        var elapsed = Stopwatch.StartNew();
        var timeout = TimeSpan.FromSeconds(2);
        while (true)
        {
            try
            {
                return OpenExclusiveLock();
            }
            catch (IOException) when (elapsed.Elapsed < timeout)
            {
                Thread.Sleep(20);
            }
        }
    }

    private FileStream OpenExclusiveLock()
    {
        // Retain the empty file so all processes continue to lock the same inode.
        var stream = new FileStream(_lockPath, new FileStreamOptions
        {
            Mode = FileMode.OpenOrCreate,
            Access = FileAccess.ReadWrite,
            Share = FileShare.None,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
        });

        try
        {
            int error;
            do
            {
                // FileStream's Unix sharing lock is best-effort. Check it explicitly.
                var result = OperatingSystem.IsMacOS()
                    ? MacFlock(stream.SafeFileHandle, ExclusiveNonBlocking)
                    : LinuxFlock(stream.SafeFileHandle, ExclusiveNonBlocking);
                if (result == 0)
                    return stream;

                error = Marshal.GetLastPInvokeError();
            } while (error == Interrupted);

            throw new IOException($"Unable to lock the credential store (errno {error}).");
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "flock", SetLastError = true)]
    private static extern int MacFlock(SafeFileHandle descriptor, int operation);

    [DllImport("libc", EntryPoint = "flock", SetLastError = true)]
    private static extern int LinuxFlock(SafeFileHandle descriptor, int operation);
}
