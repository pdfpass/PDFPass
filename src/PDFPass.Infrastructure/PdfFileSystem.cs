using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using Microsoft.Win32.SafeHandles;
using PDFPass.Pdf;

namespace PDFPass.Infrastructure;

public sealed class PdfFileSystem : IPdfFileSystem
{
    public bool AreEquivalentPaths(string input, string output)
    {
        var fullInput = Path.GetFullPath(input);
        var fullOutput = Path.GetFullPath(output);
        return OperatingSystem.IsWindows()
            ? string.Equals(ComparablePath(fullInput), ComparablePath(fullOutput), StringComparison.OrdinalIgnoreCase)
            : string.Equals(fullInput, fullOutput, StringComparison.Ordinal);
    }

    private static string ComparablePath(string path)
    {
        if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
        {
            return @"\\" + path[8..];
        }

        if (path.Length >= 7 && path[5] == ':' && path[6] == '\\' &&
            (path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal)))
        {
            return path[4..];
        }

        return path;
    }

    public void WriteStaged(string output, bool overwrite, Action<Stream> write)
    {
        var directory = Path.GetDirectoryName(output) ?? throw new IOException("The output must name a file.");
        var tempPath = Path.Combine(directory, $".pdfpass-{Guid.NewGuid():N}.tmp");
        var replaceExisting = overwrite && File.Exists(output);
        var temp = OpenStagingFile(tempPath, replaceExisting ? output : null);
        try
        {
            using (temp)
            {
                write(temp);
            }

            File.Move(tempPath, output, replaceExisting);
            tempPath = null;
        }
        finally
        {
            if (tempPath is not null)
            {
                File.Delete(tempPath);
            }
        }
    }

    private static FileStream OpenStagingFile(string path, string? existingDestination)
    {
        if (existingDestination is null)
            return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);

        if (!OperatingSystem.IsWindows())
        {
            return new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                UnixCreateMode = File.GetUnixFileMode(existingDestination) &
                                 ~(UnixFileMode.SetUser | UnixFileMode.SetGroup | UnixFileMode.StickyBit)
            });
        }

        var destination = new FileInfo(existingDestination);
        FileSecurity security;
        try
        {
            security = destination.GetAccessControl(AccessControlSections.Access);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                   or NotSupportedException)
        {
            // Some filesystems reject security queries because they cannot store ACLs.
            const uint persistentAcls = 0x00000008;
            using var handle = File.OpenHandle(existingDestination, share: FileShare.ReadWrite | FileShare.Delete);
            if (GetVolumeInformationByHandleW(handle, 0, 0, 0, 0, out var flags, 0, 0) && (flags & persistentAcls) == 0)
                return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            throw;
        }

        // A same-directory move retains the staging file's security. Apply the
        // destination's protections at creation, before writing any PDF data.
        var options = (destination.Attributes & FileAttributes.Encrypted) != 0
            ? FileOptions.Encrypted
            : FileOptions.None;
        return new FileInfo(path).Create(FileMode.CreateNew, FileSystemRights.Write, FileShare.None, 4096, options,
            security);
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformationByHandleW(SafeFileHandle file, nint volumeName, uint volumeNameLength,
        nint serialNumber, nint maximumComponentLength, out uint fileSystemFlags, nint fileSystemName,
        uint fileSystemNameLength);
}
