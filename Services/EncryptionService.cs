using System.Security.Cryptography;
using System.Text;

namespace Lab5_Solodovnyk.Services;

public interface IEncryptionService
{
    Task<string> EncryptAsync(string plainText);
    Task<string> DecryptAsync(string cipherText);
}

public class EncryptionService : IEncryptionService
{
    private const string KeyName = "db_aes_key";

    private readonly IAppStateService _appState;
    private readonly SemaphoreSlim _keyLock = new(1, 1);
    private byte[]? _key;

    public EncryptionService(IAppStateService appState)
    {
        _appState = appState;
    }

    public async Task<string> EncryptAsync(string plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return string.Empty;

        var key = await GetKeyAsync();

        using var aes = Aes.Create();
        aes.Key = key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        // у БД зберігається: IV + шифротекст (Base64)
        var result = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(result);
    }

    public async Task<string> DecryptAsync(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return string.Empty;

        try
        {
            var key = await GetKeyAsync();
            var all = Convert.FromBase64String(cipherText);

            using var aes = Aes.Create();
            aes.Key = key;

            var iv = new byte[16];
            Buffer.BlockCopy(all, 0, iv, 0, iv.Length);
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(all, iv.Length, all.Length - iv.Length);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            _appState.Log($"Не вдалося розшифрувати значення: {ex.Message}");
            return string.Empty;
        }
    }

    private async Task<byte[]> GetKeyAsync()
    {
        if (_key is not null) return _key;

        await _keyLock.WaitAsync();
        try
        {
            if (_key is not null) return _key;

            string? stored = null;
            try { stored = await SecureStorage.Default.GetAsync(KeyName); } catch (Exception) { }

            if (string.IsNullOrEmpty(stored))
                stored = Preferences.Get(KeyName, string.Empty);

            if (string.IsNullOrEmpty(stored))
            {
                stored = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)); // AES-256

                try
                {
                    await SecureStorage.Default.SetAsync(KeyName, stored);
                    _appState.Log("Ключ AES збережено в SecureStorage");
                }
                catch (Exception)
                {
                    Preferences.Set(KeyName, stored);
                    _appState.Log("SecureStorage недоступний: ключ AES збережено в Preferences (навчальний режим)");
                }
            }

            _key = Convert.FromBase64String(stored);
            return _key;
        }
        finally
        {
            _keyLock.Release();
        }
    }
}