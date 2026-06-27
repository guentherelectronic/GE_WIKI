using System.Diagnostics;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using GE_WikiCreator.Models;
using GE_WikiCreator.Services;

namespace GE_WikiCreator.Views;

public partial class MainWindow : Window
{
    private WikiJsClient? _client;
    private AppSettings _settings = new();
    private string? _createdPath;
    private int? _createdId;

    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        _settings = SettingsStore.Load();
        ErstelltVonBox.Text = _settings.DefaultErstelltVon;

        var token = TokenStorage.LoadToken();

        if (string.IsNullOrWhiteSpace(_settings.WikiBaseUrl) || string.IsNullOrWhiteSpace(token))
        {
            var setup = new SetupWindow();
            await setup.ShowDialog(this);

            if (!setup.SetupCompleted)
            {
                Close();
                return;
            }

            _settings = SettingsStore.Load();
            token = TokenStorage.LoadToken();
        }

        _client = new WikiJsClient(_settings.WikiBaseUrl, token!);
        await LoadTagsAsync();
    }

    private async Task LoadTagsAsync()
    {
        try
        {
            StatusText.Text = "Lade vorhandene Tags...";
            var tags = await _client!.GetAllTagsAsync();
            TagsListBox.ItemsSource = tags;
            StatusText.Text = "";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Tags konnten nicht geladen werden (Formular funktioniert trotzdem): " + ex.Message;
        }
    }

    private void OnAddTag(object? sender, RoutedEventArgs e)
    {
        var newTag = NewTagBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(newTag))
            return;

        var current = (TagsListBox.ItemsSource as IEnumerable<string>)?.ToList() ?? new List<string>();
        if (!current.Contains(newTag, StringComparer.OrdinalIgnoreCase))
        {
            current.Add(newTag);
            current.Sort(StringComparer.OrdinalIgnoreCase);
            TagsListBox.ItemsSource = current;
        }

        // neu hinzugefügten Tag direkt selektieren
        var indexToSelect = current.FindIndex(t => string.Equals(t, newTag, StringComparison.OrdinalIgnoreCase));
        if (indexToSelect >= 0)
            TagsListBox.SelectedItems?.Add(current[indexToSelect]);

        NewTagBox.Text = "";
    }

    private async void OnCreatePage(object? sender, RoutedEventArgs e)
    {
        if (_client is null) return;

        var input = new NewPageInput
        {
            Thema = ThemaBox.Text?.Trim() ?? "",
            Dokumentart = (DokumentartBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty,
            Geltungsbereich = GeltungsbereichBox.Text?.Trim() ?? "",
            Status = (StatusBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Entwurf",
            ErstelltVon = ErstelltVonBox.Text?.Trim() ?? "",
            FreigebenVon = FreigebenVonBox.Text?.Trim() ?? "",
            Version = string.IsNullOrWhiteSpace(VersionBox.Text) ? "0.1" : VersionBox.Text!.Trim(),
            Tags = TagsListBox.SelectedItems?.Cast<string>().ToList() ?? new List<string>()
        };

        if (string.IsNullOrWhiteSpace(input.Thema))
        {
            StatusText.Text = "Bitte mindestens ein Thema/Titel eingeben.";
            return;
        }

        CreateButton.IsEnabled = false;
        StatusText.Text = "Lege Seite an...";
        ResultPanel.IsVisible = false;

        try
        {
            var path = PageTemplate.SuggestPath(input);
            var contentWithPlaceholder = PageTemplate.BuildContent(input);

            var createResult = await _client.CreatePageAsync(
                title: input.Thema,
                path: path,
                description: $"{input.Dokumentart} - {input.Geltungsbereich}",
                content: contentWithPlaceholder,
                tags: input.Tags);

            if (!createResult.Succeeded || createResult.PageId is null)
            {
                StatusText.Text = "Fehler beim Anlegen: " + createResult.Message;
                return;
            }

            var finalContent = contentWithPlaceholder.Replace(
                PageTemplate.DocIdPlaceholder, createResult.PageId.Value.ToString());

            var updateResult = await _client.UpdatePageContentAsync(
                pageId: createResult.PageId.Value,
                title: input.Thema,
                path: createResult.Path ?? path,
                description: $"{input.Dokumentart} - {input.Geltungsbereich}",
                content: finalContent,
                tags: input.Tags);

            if (!updateResult.Succeeded)
            {
                StatusText.Text = $"Seite wurde angelegt (Doc-ID {createResult.PageId}), " +
                                   $"aber das Eintragen der ID in den Seitentext ist fehlgeschlagen: {updateResult.Message}. " +
                                   "Bitte einmal manuell in der Seite ergänzen.";
            }
            else
            {
                StatusText.Text = "Seite erfolgreich angelegt.";
            }

            _createdId = createResult.PageId;
            _createdPath = createResult.Path ?? path;

            DocIdText.Text = $"Doc-ID: {_createdId}    |    Pfad: {_createdPath}";
            ResultPanel.IsVisible = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Unerwarteter Fehler: " + ex.Message;
        }
        finally
        {
            CreateButton.IsEnabled = true;
        }
    }

    private void OnOpenInWiki(object? sender, RoutedEventArgs e)
    {
        if (_createdId is null) return;

        // /i/<id> ist der stabile Link, der auch nach späteren Verschiebungen/Umbenennungen funktioniert.
        var url = _settings.WikiBaseUrl.TrimEnd('/') + "/i/" + _createdId;

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Fallback, falls UseShellExecute auf manchen Systemen Probleme macht
            Process.Start("explorer.exe", url);
        }
    }
}
