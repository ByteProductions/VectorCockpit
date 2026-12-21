using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace VectorCockpit;

internal sealed class SavedLink(string directory)
{
    private readonly string path = Path.Combine(directory, "telemetry.dpapi");
    private readonly string buttons = Path.Combine(directory, "buttons.preference");
    public bool Exists => File.Exists(path);

    // Tie the opt-in to this exact encrypted link without changing the V4 file format.
    private byte[] LinkId() => SHA256.HashData(File.ReadAllBytes(path));
    public bool RememberedButtons
    {
        get
        {
            try { return Exists && File.Exists(buttons) && File.ReadAllBytes(buttons).AsSpan().SequenceEqual(LinkId()); }
            catch (Exception ex) when (StorageFailure(ex)) { return false; }
        }
    }
    public void SetButtons(bool enabled)
    {
        if (enabled || File.Exists(buttons)) File.WriteAllBytes(buttons, enabled ? LinkId() : []);
    }

    public string Read()
    {
        var data = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
        try { return Encoding.UTF8.GetString(data); }
        finally { CryptographicOperations.ZeroMemory(data); }
    }

    public void Remember(string phrase)
    {
        var data = Encoding.UTF8.GetBytes(phrase);
        try
        {
            Directory.CreateDirectory(directory);
            var encrypted = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
            var temp = path + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(temp, encrypted);
            File.Move(temp, path, overwrite: true);
        }
        finally { CryptographicOperations.ZeroMemory(data); }
    }

    public void Forget() => File.Delete(path);
    public static bool StorageFailure(Exception e) => e is IOException or UnauthorizedAccessException or CryptographicException;
}
