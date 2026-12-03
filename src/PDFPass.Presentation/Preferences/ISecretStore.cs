using System;

namespace PDFPass.Preferences;

/// <summary>Host-provided secure owner password storage.</summary>
public interface ISecretStore
{
    /// <summary>Returns null for a missing password. Access and protection failures throw.</summary>
    string? ReadOwnerPassword();

    /// <summary>Atomically reads and updates the password, returning the committed value.</summary>
    /// <remarks>The callback runs under the store's write lock. An unchanged value requires no write.</remarks>
    string UpdateOwnerPassword(Func<string?, string> update);
}
