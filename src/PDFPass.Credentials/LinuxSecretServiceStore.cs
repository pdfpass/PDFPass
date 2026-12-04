using System;
using System.IO;
using System.Numerics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Tmds.DBus.Protocol;

namespace PDFPass.Credentials;

[SupportedOSPlatform("linux")]
internal sealed class LinuxSecretServiceStore(string lockPath, string schemaId) : UnixSecretStore(lockPath)
{
    private const string Destination = "org.freedesktop.secrets";
    private const string ServicePath = "/org/freedesktop/secrets";
    private const string ServiceInterface = "org.freedesktop.Secret.Service";
    private const string CollectionInterface = "org.freedesktop.Secret.Collection";
    private const string ItemInterface = "org.freedesktop.Secret.Item";
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";
    private const string Algorithm = "dh-ietf1024-sha256-aes128-cbc-pkcs7";
    private const string NoObject = "/";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    // RFC 2409, second Oakley group. Secret Service uses this fixed 1024-bit group.
    private static readonly BigInteger DhPrime = new(Convert.FromHexString(
        "FFFFFFFFFFFFFFFFC90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74020BBEA63B139B22514A08798E3404DD" +
        "EF9519B3CD3A431B302B0A6DF25F14374FE1356D6D51C245E485B576625E7EC6F44C42E9A637ED6B0BFF5CB6F406B7ED" +
        "EE386BFB5A899FA5AE9F24117C4B1FE649286651ECE65381FFFFFFFFFFFFFFFF"), isUnsigned: true, isBigEndian: true);

    protected override string? ReadPassword() => WithCollection((connection, owner, collection, cancellation) =>
        ReadItem(connection, owner, FindItem(connection, owner, collection, cancellation), cancellation));

    protected override string UpdatePassword(Func<string?, string> update)
    {
        var runningCallback = false;
        return WithCollection((connection, owner, collection, cancellation) =>
        {
            var item = FindItem(connection, owner, collection, cancellation);
            var current = ReadItem(connection, owner, item, cancellation);
            runningCallback = true;
            var password = update(current);
            runningCallback = false;
            if (password != current)
                WriteItem(connection, owner, collection, item, password, cancellation);

            return password;
        }, () => runningCallback);
    }

    private static string? ReadItem(DBusConnection connection, string owner, string? item, CancellationToken cancellation)
    {
        if (item is null)
            return null;
        var (session, cipher) = OpenSession(connection, owner, cancellation);
        using (cipher)
        using (var writer = connection.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(owner, item, ItemInterface, "GetSecret", "o");
            writer.WriteObjectPath(session);
            var (actualSession, iv, encryptedPassword) = Call(connection, writer.CreateMessage(), static (reply, _) =>
            {
                var reader = reply.GetBodyReader();
                reader.AlignStruct();
                return (reader.ReadObjectPathAsString(), reader.ReadArrayOfByte(), reader.ReadArrayOfByte());
            }, cancellation);

            if (actualSession != session || iv.Length != 16)
                throw new IOException("Secret Service returned an invalid encrypted secret.");

            var plaintext = cipher.DecryptCbc(encryptedPassword, iv, PaddingMode.PKCS7);
            try
            {
                return Utf8.GetString(plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
    }

    private void WriteItem(DBusConnection connection, string owner, string collection, string? item, string password,
        CancellationToken cancellation)
    {
        var (session, cipher) = OpenSession(connection, owner, cancellation);
        using (cipher)
        {
            var plaintext = Utf8.GetBytes(password);
            try
            {
                var iv = RandomNumberGenerator.GetBytes(16);
                var encryptedPassword = cipher.EncryptCbc(plaintext, iv, PaddingMode.PKCS7);
                if (item is null)
                {
                    CreateItem(connection, owner, collection, session, iv, encryptedPassword, cancellation);
                    return;
                }

                using var writer = connection.GetMessageWriter();
                writer.WriteMethodCallHeader(owner, item, ItemInterface, "SetSecret", "(oayays)");
                writer.WriteStructureStart();
                writer.WriteObjectPath(session);
                writer.WriteArray(iv);
                writer.WriteArray(encryptedPassword);
                writer.WriteString("text/plain");
                connection.CallMethodAsync(writer.CreateMessage()).WaitAsync(cancellation).GetAwaiter().GetResult();
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }
        }
    }

    private void CreateItem(DBusConnection connection, string owner, string collection, string session,
        byte[] iv, byte[] encryptedPassword, CancellationToken cancellation)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(owner, collection, CollectionInterface, "CreateItem", "a{sv}(oayays)b");
        var properties = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString(ItemInterface + ".Label");
        writer.WriteVariantString("PDFPass owner password");
        writer.WriteDictionaryEntryStart();
        writer.WriteString(ItemInterface + ".Attributes");
        writer.WriteSignature("a{ss}");
        var attributes = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString("xdg:schema");
        writer.WriteString(schemaId);
        writer.WriteDictionaryEnd(attributes);
        writer.WriteDictionaryEnd(properties);
        writer.WriteStructureStart();
        writer.WriteObjectPath(session);
        writer.WriteArray(iv);
        writer.WriteArray(encryptedPassword);
        writer.WriteString("text/plain");
        writer.WriteBool(true);

        var (created, prompt) = Call(connection, writer.CreateMessage(), static (reply, _) =>
        {
            var reader = reply.GetBodyReader();
            return (reader.ReadObjectPathAsString(), reader.ReadObjectPathAsString());
        }, cancellation);
        if (created == NoObject || prompt != NoObject)
            throw new IOException("Secret Service could not create an item without a prompt.");
    }

    private static T WithCollection<T>(Func<DBusConnection, string, string, CancellationToken, T> operation,
        Func<bool>? runningCallback = null)
    {
        using var deadline = new CancellationTokenSource(Timeout);
        var cancellation = deadline.Token;
        using var connection = new DBusConnection(GetSessionBusAddress());
        try
        {
            connection.ConnectAsync().AsTask().WaitAsync(cancellation).GetAwaiter().GetResult();
            var (collection, owner) = ReadAlias(connection, Destination, "default", cancellation);
            if (collection == NoObject || owner is null || !owner.StartsWith(':'))
                throw new IOException("Secret Service has no default credential collection.");

            // The session collection is volatile, even if configured as the default alias.
            var (sessionCollection, _) = ReadAlias(connection, owner, "session", cancellation);
            if (collection == sessionCollection || collection == ServicePath + "/collection/session")
                throw new IOException("Secret Service has no persistent default credential collection.");

            EnsureUnlocked(connection, owner, collection, CollectionInterface, cancellation);
            return operation(connection, owner, collection, cancellation);
        }
        catch (Exception error) when (runningCallback?.Invoke() != true &&
            error is DBusExceptionBase or OperationCanceledException or DecoderFallbackException or EncoderFallbackException)
        {
            throw new IOException("Secret Service is unavailable.", error);
        }
    }

    private static string GetSessionBusAddress()
    {
        var address = Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS");
        if (!string.IsNullOrEmpty(address))
            return address;

        var runtimeDirectory = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        if (string.IsNullOrEmpty(runtimeDirectory))
            throw new IOException("The D-Bus session address is unavailable.");

        return "unix:path=" + Uri.EscapeDataString(Path.Combine(runtimeDirectory, "bus"));
    }

    private static (string Path, string? Owner) ReadAlias(DBusConnection connection, string destination, string alias,
        CancellationToken cancellation)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(destination, ServicePath, ServiceInterface, "ReadAlias", "s");
        writer.WriteString(alias);
        return Call(connection, writer.CreateMessage(), static (reply, _) =>
            (reply.GetBodyReader().ReadObjectPathAsString(), reply.SenderAsString), cancellation);
    }

    private static void EnsureUnlocked(DBusConnection connection, string owner, string path, string @interface,
        CancellationToken cancellation)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(owner, path, PropertiesInterface, "Get", "ss");
        writer.WriteString(@interface);
        writer.WriteString("Locked");
        if (Call(connection, writer.CreateMessage(), static (reply, _) => reply.GetBodyReader().ReadVariantValue().GetBool(),
                cancellation))
            throw new IOException("The Secret Service credential store is locked.");
    }

    private string? FindItem(DBusConnection connection, string owner, string collection, CancellationToken cancellation)
    {
        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(owner, collection, CollectionInterface, "SearchItems", "a{ss}");
        var attributes = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString("xdg:schema");
        writer.WriteString(schemaId);
        writer.WriteDictionaryEnd(attributes);
        var matches = Call(connection, writer.CreateMessage(), static (reply, _) =>
            reply.GetBodyReader().ReadArrayOfObjectPath(), cancellation);

        if (matches.Length == 0)
            return null;
        if (matches.Length != 1)
            throw new IOException("Secret Service returned multiple owner password items.");

        var item = matches[0].ToString();
        EnsureUnlocked(connection, owner, item, ItemInterface, cancellation);
        return item;
    }

    private static (string Session, Aes Cipher) OpenSession(DBusConnection connection, string owner,
        CancellationToken cancellation)
    {
        Span<byte> privateBytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(privateBytes);
        var privateKey = new BigInteger(privateBytes, isUnsigned: true, isBigEndian: true) + 2;
        CryptographicOperations.ZeroMemory(privateBytes);
        var publicKey = BigInteger.ModPow(2, privateKey, DhPrime).ToByteArray(isUnsigned: true, isBigEndian: true);

        using var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(owner, ServicePath, ServiceInterface, "OpenSession", "sv");
        writer.WriteString(Algorithm);
        writer.WriteSignature("ay");
        writer.WriteArray(publicKey);
        var (serviceKeyBytes, session) = Call(connection, writer.CreateMessage(), static (reply, _) =>
        {
            var reader = reply.GetBodyReader();
            return (reader.ReadVariantValue().GetArray<byte>(), reader.ReadObjectPathAsString());
        }, cancellation);

        if (session == NoObject || serviceKeyBytes.Length is 0 or > 128)
            throw new IOException("Secret Service returned an invalid encrypted session.");

        var serviceKey = new BigInteger(serviceKeyBytes, isUnsigned: true, isBigEndian: true);
        if (serviceKey <= 1 || serviceKey >= DhPrime - 1 || BigInteger.ModPow(serviceKey, (DhPrime - 1) / 2, DhPrime) != 1)
            throw new IOException("Secret Service returned an invalid session key.");

        var shared = BigInteger.ModPow(serviceKey, privateKey, DhPrime);
        Span<byte> sharedBytes = stackalloc byte[128];
        sharedBytes.Clear();
        shared.TryWriteBytes(sharedBytes[(128 - shared.GetByteCount(isUnsigned: true))..], out _,
            isUnsigned: true, isBigEndian: true);
        Span<byte> key = stackalloc byte[16];
        try
        {
            HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedBytes, key, salt: default, info: default);
            var cipher = Aes.Create();
            cipher.SetKey(key);
            return (session, cipher);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(sharedBytes);
        }
    }

    private static T Call<T>(DBusConnection connection, MessageBuffer request, MessageValueReader<T> reader,
        CancellationToken cancellation) =>
        connection.CallMethodAsync(request, reader).WaitAsync(cancellation).GetAwaiter().GetResult();
}
