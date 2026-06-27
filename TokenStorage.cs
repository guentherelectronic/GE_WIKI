using System.Security.Cryptography;
using System.Text;

namespace GE_WikiCreator.Services;

/// <summary>
/// Speichert das Wiki.js-API-Token verschlüsselt (Windows DPAPI, pro Benutzer)
/// im lokalen AppData-Ordner. Kein Klartext, kein Bestandteil des Codes,
/// kein Netzlaufwerk.
///
/// WICHTIG: DPAPI ist Windows-only (System.Security.Cryptography.ProtectedData).
/// Für eine künftige Linux-Version muss NUR diese Klasse ausgetauscht werden,
/// z. B. gegen den Secret Service / libsecret des jeweiligen Desktops.
/// Der Rest der App (WikiJsClient, UI) bleibt unverändert.
///
/// Die Basis-URL des Wikis ist kein Geheimnis und wird separat in einer
/// normalen Einstellungsdatei (settings.json) abgelegt, nicht hier.
/// </summary>
public static class TokenStorage
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "GE_WikiCreator", "token.dat");

    public static bool HasToken() => File.Exists(FilePath);

    public static void SaveToken(string token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var plainBytes = Encoding.UTF8.GetBytes(token);
        var encrypted = ProtectedData.Protect(plainBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(FilePath, encrypted);
    }

    public static string? LoadToken()
    {
        if (!File.Exists(FilePath))
            return null;

        var encrypted = File.ReadAllBytes(FilePath);
        var plainBytes = ProtectedData.Unprotect(encrypted, optionalEntropy: null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
    }

    public static void DeleteToken()
    {
        if (File.Exists(FilePath))
            File.Delete(FilePath);
    }
}
