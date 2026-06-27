using System.Globalization;
using System.Linq;

namespace GE_WikiCreator.Models;

public class NewPageInput
{
    public string Thema { get; set; } = "";          // -> Titel
    public string Dokumentart { get; set; } = "";
    public string Geltungsbereich { get; set; } = "";
    public string Status { get; set; } = "Entwurf";
    public string ErstelltVon { get; set; } = "";
    public string FreigebenVon { get; set; } = "";
    public string Version { get; set; } = "0.1";
    public List<string> Tags { get; set; } = new();
}

/// <summary>
/// Erzeugt den Seiteninhalt exakt nach dem bestehenden WIKI.js-Template:
/// Dokumentenkopf, Änderungshistorie, 1. Zweck, 2. Beschreibung/Ablauf
/// (2.1 Funktion, 2.2 Grundeinstellungen), 3. Weitere Dokumente, 4. Fehlerbehebung.
///
/// Die Doc-ID wird zunächst als Platzhalter "{{DOCID}}" eingesetzt, weil Wiki.js
/// die ID erst BEIM Anlegen vergibt (man kennt sie vorher nicht). Nach dem
/// erfolgreichen create-Call wird der Platzhalter ersetzt und per update-Mutation
/// final auf die Seite geschrieben (siehe WikiJsClient).
/// </summary>
public static class PageTemplate
{
    public const string DocIdPlaceholder = "{{DOCID}}";

    public static string BuildContent(NewPageInput input)
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return $@"## Dokumentenkopf

| Dokumentart | Geltungsbereich | Status / Erstellt von | Freigeben von | Version | Doc-ID |
| --- | --- | --- | --- | --- | --- |
| {input.Dokumentart} | {input.Geltungsbereich} | {input.Status} / {input.ErstelltVon} | {input.FreigebenVon} | {input.Version} | {DocIdPlaceholder} |

## Änderungshistorie

| Version | Datum | Änderung | Autor |
| --- | --- | --- | --- |
| {input.Version} | {today} | Erstanlage | {input.ErstelltVon} |

## 1. Zweck

*(hier eintragen)*

## 2. Beschreibung / Ablauf

### 2.1 Funktion

*(hier eintragen)*

### 2.2 Grundeinstellungen

*(hier eintragen)*

## 3. Weitere Dokumente

*(hier eintragen)*

## 4. Fehlerbehebung

| Fehler | Ursache | Lösung |
| --- | --- | --- |
| | | |
";
    }

    /// <summary>
    /// Schlägt einen Pfad/Slug aus Dokumentart + Thema vor. Der Pfad ist nach unserem
    /// Konzept nur noch "kosmetisch" - die stabile Referenz ist die Doc-ID (/i/&lt;id&gt;).
    /// </summary>
    public static string SuggestPath(NewPageInput input)
    {
        string Slugify(string s)
        {
            s = s.ToLowerInvariant().Trim();
            s = s.Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
            var chars = s.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
            var slug = new string(chars);
            while (slug.Contains("--")) slug = slug.Replace("--", "-");
            return slug.Trim('-');
        }

        var artSlug = Slugify(input.Dokumentart);
        var themaSlug = Slugify(input.Thema);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");

        return string.IsNullOrWhiteSpace(artSlug)
            ? $"dokumente/{themaSlug}-{stamp}"
            : $"dokumente/{artSlug}/{themaSlug}-{stamp}";
    }
}
