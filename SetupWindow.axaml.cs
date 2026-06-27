using Avalonia.Controls;
using Avalonia.Interactivity;
using GE_WikiCreator.Services;

namespace GE_WikiCreator.Views;

public partial class SetupWindow : Window
{
    public bool SetupCompleted { get; private set; }

    public SetupWindow()
    {
        InitializeComponent();

        var existing = SettingsStore.Load();
        UrlBox.Text = existing.WikiBaseUrl;
        NameBox.Text = string.IsNullOrWhiteSpace(existing.DefaultErstelltVon)
            ? Environment.UserName
            : existing.DefaultErstelltVon;
    }

    private async void OnTest(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Teste Verbindung...";
        SaveButton.IsEnabled = false;

        var url = UrlBox.Text?.Trim() ?? "";
        var token = TokenBox.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(token))
        {
            StatusText.Text = "Bitte URL und Token eingeben.";
            return;
        }

        try
        {
            var client = new WikiJsClient(url, token);
            var ok = await client.TestConnectionAsync();
            if (ok)
            {
                StatusText.Foreground = Avalonia.Media.Brushes.SeaGreen;
                StatusText.Text = "Verbindung erfolgreich. Du kannst jetzt speichern.";
                SaveButton.IsEnabled = true;
            }
            else
            {
                StatusText.Foreground = Avalonia.Media.Brushes.OrangeRed;
                StatusText.Text = "Verbindung fehlgeschlagen. URL/Token prüfen sowie Token-Berechtigungen (read:pages, write:pages).";
            }
        }
        catch (Exception ex)
        {
            StatusText.Foreground = Avalonia.Media.Brushes.OrangeRed;
            StatusText.Text = "Fehler: " + ex.Message;
        }
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        var settings = SettingsStore.Load();
        settings.WikiBaseUrl = UrlBox.Text?.Trim() ?? "";
        settings.DefaultErstelltVon = NameBox.Text?.Trim() ?? Environment.UserName;
        SettingsStore.Save(settings);

        TokenStorage.SaveToken(TokenBox.Text?.Trim() ?? "");

        SetupCompleted = true;
        Close();
    }
}
