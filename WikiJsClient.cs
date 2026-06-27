using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace GE_WikiCreator.Services;

public class WikiJsException : Exception
{
    public WikiJsException(string message) : base(message) { }
}

public record CreatePageResult(bool Succeeded, string Message, int? PageId, string? Path);
public record SimpleResult(bool Succeeded, string Message);

/// <summary>
/// Dünner Wrapper um die Wiki.js GraphQL-API (https://DEINE-WIKI-URL/graphql).
///
/// WICHTIG ZUM GEGENCHECKEN, BEVOR DU DAS ERSTE MAL BAUST:
/// Die offizielle Doku (docs.requarks.io/dev/api) dokumentiert nur Beispiele,
/// nicht das volle Schema. Öffne https://DEINE-WIKI-URL/graphql im Browser
/// (mit eingeloggtem Admin) -> dort lädt das GraphQL Playground/Explorer-Tool,
/// das per Introspection das komplette, exakte Schema deiner Version anzeigt.
/// Zwei Stellen unten sind bewusst markiert (TAGS-QUERY, UPDATE-MUTATION),
/// weil deren genaue Feld-/Argumentnamen je Wiki.js-Version leicht abweichen
/// können - dort einmal kurz im Playground die Autovervollständigung nutzen
/// und ggf. anpassen.
/// </summary>
public class WikiJsClient
{
    private readonly HttpClient _http;

    public WikiJsClient(string baseUrl, string apiToken)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/")
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);
    }

    private async Task<JsonElement> ExecuteAsync(string query, object? variables = null)
    {
        var payload = new { query, variables };
        var response = await _http.PostAsJsonAsync("graphql", payload);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        var doc = await JsonDocument.ParseAsync(stream);

        if (doc.RootElement.TryGetProperty("errors", out var errors))
            throw new WikiJsException("GraphQL-Fehler von Wiki.js: " + errors.ToString());

        return doc.RootElement.GetProperty("data").Clone();
    }

    /// <summary>
    /// Verbindung testen: liefert true, wenn der Token gültig ist und Seiten gelistet werden können.
    /// </summary>
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            const string query = "{ pages { list(limit: 1) { id } } }";
            await ExecuteAsync(query);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// TAGS-QUERY: Liefert alle existierenden Tags fürs Dropdown.
    /// Feldname im Playground prüfen, falls dies hier fehlschlägt
    /// (Alternative in manchen Versionen: pages { list { tags } } und dann clientseitig
    /// die Liste aller Pages durchgehen und Tags deduplizieren).
    /// </summary>
    public async Task<List<string>> GetAllTagsAsync()
    {
        const string query = "{ pages { tags } }";
        var data = await ExecuteAsync(query);
        var result = new List<string>();
        if (data.GetProperty("pages").TryGetProperty("tags", out var tagsEl) && tagsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var t in tagsEl.EnumerateArray())
            {
                var s = t.GetString();
                if (!string.IsNullOrWhiteSpace(s))
                    result.Add(s!);
            }
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    /// <summary>
    /// Legt eine neue Seite an. Gibt bei Erfolg die von Wiki.js vergebene Seiten-ID zurück.
    /// </summary>
    public async Task<CreatePageResult> CreatePageAsync(
        string title, string path, string description, string content,
        IEnumerable<string> tags, string locale = "de")
    {
        const string mutation = @"
            mutation CreatePage($title: String!, $path: String!, $description: String!,
                                 $content: String!, $tags: [String]!, $locale: String!) {
              pages {
                create(
                  title: $title
                  path: $path
                  description: $description
                  content: $content
                  editor: ""markdown""
                  isPublished: true
                  isPrivate: false
                  locale: $locale
                  tags: $tags
                ) {
                  responseResult { succeeded message }
                  page { id path }
                }
              }
            }";

        var variables = new { title, path, description, content, tags = tags.ToArray(), locale };
        var data = await ExecuteAsync(mutation, variables);

        var create = data.GetProperty("pages").GetProperty("create");
        var result = create.GetProperty("responseResult");
        bool succeeded = result.GetProperty("succeeded").GetBoolean();
        string message = result.GetProperty("message").GetString() ?? "";

        int? pageId = null;
        string? pagePath = null;
        if (succeeded && create.TryGetProperty("page", out var page) && page.ValueKind != JsonValueKind.Null)
        {
            pageId = page.GetProperty("id").GetInt32();
            pagePath = page.GetProperty("path").GetString();
        }

        return new CreatePageResult(succeeded, message, pageId, pagePath);
    }

    /// <summary>
    /// UPDATE-MUTATION: Trägt den finalen Inhalt (inkl. eingesetzter Doc-ID) auf der
    /// frisch angelegten Seite ein. Manche Wiki.js-Versionen verlangen bei "update"
    /// dieselben Pflichtfelder wie bei "create" (kein reines Patch) - daher werden hier
    /// sicherheitshalber dieselben Werte erneut mitgeschickt. Falls der Playground zeigt,
    /// dass z. B. nur "id" und "content" nötig sind, kann das vereinfacht werden.
    /// </summary>
    public async Task<SimpleResult> UpdatePageContentAsync(
        int pageId, string title, string path, string description, string content,
        IEnumerable<string> tags, string locale = "de")
    {
        const string mutation = @"
            mutation UpdatePage($id: Int!, $title: String!, $path: String!, $description: String!,
                                 $content: String!, $tags: [String]!, $locale: String!) {
              pages {
                update(
                  id: $id
                  title: $title
                  path: $path
                  description: $description
                  content: $content
                  editor: ""markdown""
                  isPublished: true
                  isPrivate: false
                  locale: $locale
                  tags: $tags
                ) {
                  responseResult { succeeded message }
                }
              }
            }";

        var variables = new { id = pageId, title, path, description, content, tags = tags.ToArray(), locale };
        var data = await ExecuteAsync(mutation, variables);

        var result = data.GetProperty("pages").GetProperty("update").GetProperty("responseResult");
        return new SimpleResult(result.GetProperty("succeeded").GetBoolean(), result.GetProperty("message").GetString() ?? "");
    }
}
