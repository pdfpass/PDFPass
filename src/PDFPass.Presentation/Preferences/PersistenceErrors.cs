using System;
using System.IO;
using System.Security;
using System.Security.Cryptography;

namespace PDFPass.Preferences;

internal static class PersistenceErrors
{
    internal static bool IsUnavailable(Exception exception) => exception is IOException
        or UnauthorizedAccessException or SecurityException or CryptographicException or NotSupportedException;
}
