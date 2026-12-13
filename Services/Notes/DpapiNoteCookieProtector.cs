using System.Security.Cryptography;
using System.Text;

namespace AliceToolkit.Services.Notes;

public sealed class DpapiNoteCookieProtector : INoteCookieProtector
{
    private static readonly byte[] AppEntropy = "AliceToolkit.Note.Cookie.v1"u8.ToArray();

    public string Protect(string cookie)
    {
        var plaintext = Encoding.UTF8.GetBytes(cookie);
        try
        {
            return Convert.ToBase64String(ProtectedData.Protect(plaintext, AppEntropy, DataProtectionScope.CurrentUser));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public string Unprotect(string ciphertext)
    {
        byte[] plaintext;
        try
        {
            plaintext = ProtectedData.Unprotect(Convert.FromBase64String(ciphertext), AppEntropy, DataProtectionScope.CurrentUser);
        }
        catch (Exception error) when (error is FormatException or CryptographicException)
        {
            throw new CryptographicException("无法用当前 Windows 用户解密登录状态，请在「账号管理」重新绑定。", error);
        }

        try
        {
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
