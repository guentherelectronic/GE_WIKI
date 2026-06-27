# GE_WikiCreator

Kleine Windows-Anwendung (Avalonia/.NET 8), mit der nicht-technische Kollegen
neue Wiki.js-Seiten nach eurem Standard-Template anlegen können – inklusive
automatisch vergebener, sichtbarer **Doc-ID**, damit spätere Verlinkungen
strukturunabhängig bleiben.

## Wichtiger Hinweis zu diesem Stand

Ich konnte diesen Code in meiner Umgebung **nicht kompilieren oder gegen
eine echte Wiki.js-Instanz testen** (kein NuGet-Zugriff, keine Verbindung zu
deinem Wiki). Der Code folgt der offiziell dokumentierten GraphQL-API von
Wiki.js, aber zwei Stellen solltest du vor dem ersten "richtigen" Lauf kurz
gegen dein Schema prüfen:

1. **Tags-Query** (`Services/WikiJsClient.cs`, `GetAllTagsAsync`):
   Ich nutze `{ pages { tags } }`. Öffne `https://DEINE-WIKI-URL/graphql`
   im Browser (als eingeloggter Admin) – dort öffnet sich das
   GraphQL-Explorer-Tool, das per Autovervollständigung das exakte Schema
   deiner Version zeigt. Falls der Feldname abweicht, dort nachschauen
   und in der Methode anpassen.
2. **Update-Mutation** (`UpdatePageContentAsync`): Ich schicke beim Update
   sicherheitshalber dieselben Felder wie beim Create mit, falls Wiki.js
   kein reines Teil-Update erlaubt. Im Playground siehst du beim Tippen von
   `pages { update( ... ` direkt, welche Argumente als Pflichtfelder markiert
   sind – ggf. kannst du das vereinfachen.

Schnelltest dafür im Playground (Postman/Insomnia geht auch):
```graphql
mutation {
  pages {
    create(title: "Test", path: "test-claude", description: "Test",
           content: "# Test", editor: "markdown", isPublished: true,
           isPrivate: false, locale: "de", tags: ["test"]) {
      responseResult { succeeded message }
      page { id path }
    }
  }
}
```

## Setup in Wiki.js (einmalig, durch dich als Admin)

1. Administration -> **API Access** -> API aktivieren, falls noch aus.
2. Neuen API-Token erstellen, **nur** mit den Rechten `read:pages` und
   `write:pages` (kein Admin-Scope – falls der Token jemals abhandenkommt,
   ist der Schaden dann auf Seiten-Verwaltung begrenzt).
3. Den Token einmalig notieren (wird nur einmal angezeigt).

## Setup pro Kollegen-PC

Beim ersten Start fragt die App automatisch nach Wiki-URL, Token und Name.
Der Token wird danach **verschlüsselt** (Windows DPAPI, pro Windows-Benutzer)
unter `%AppData%\GE_WikiCreator\token.dat` abgelegt – nicht im Klartext,
nicht im Code. Die Wiki-URL liegt unverschlüsselt in
`%AppData%\GE_WikiCreator\settings.json` (kein Geheimnis).

## Bauen & Starten (auf deinem Dev-Rechner)

Voraussetzung: .NET 8 SDK installiert, Internetzugriff zu nuget.org.

```bash
cd GE_WikiCreator
dotnet restore
dotnet run
```

## Auslieferung an die 2-3 Kollegen (Windows, self-contained)

Eine einzelne .exe ohne separate .NET-Installation auf den Zielrechnern:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Die fertige .exe liegt danach unter
`bin/Release/net8.0/win-x64/publish/GE_WikiCreator.exe` – diese kannst du
direkt verteilen (USB-Stick, Netzlaufwerk, E-Mail).

## Spätere Linux-Version (in 5-10 Jahren)

Avalonia ist von Haus aus cross-platform – derselbe Code lässt sich später
einfach mit `-r linux-x64` zusätzlich publishen. Der einzige Baustein, der
dann ausgetauscht werden muss, ist `Services/TokenStorage.cs`, weil DPAPI
Windows-spezifisch ist (Ersatz z. B. über den Secret Service/libsecret des
jeweiligen Linux-Desktops). Der Rest der App (UI, WikiJsClient, Template)
bleibt unverändert.

## Projektstruktur

```
GE_WikiCreator/
├── GE_WikiCreator.csproj
├── Program.cs
├── App.axaml(.cs)
├── Views/
│   ├── SetupWindow.axaml(.cs)      Einmalige Einrichtung (URL + Token)
│   └── MainWindow.axaml(.cs)       Das eigentliche Formular
├── Services/
│   ├── WikiJsClient.cs            GraphQL-Aufrufe (create/update/tags)
│   ├── TokenStorage.cs            Verschlüsselte Token-Ablage (DPAPI)
│   └── SettingsStore.cs           Wiki-URL & Default-Werte (Klartext-JSON)
└── Models/
    └── PageTemplate.cs            Baut den Markdown-Inhalt nach eurem
                                    WIKI.js-Standardtemplate, inkl. Doc-ID
```

## Ablauf beim Anlegen einer Seite

1. Formular ausfüllen (Thema, Dokumentart, Geltungsbereich, Status,
   Erstellt von, Freigeben von, Version, Tags per Mehrfachauswahl).
2. App ruft `pages.create` auf -> Wiki.js vergibt eine ID.
3. App ersetzt den Platzhalter `{{DOCID}}` im Seiteninhalt durch die
   echte ID und ruft `pages.update` auf, um das final auf der Seite
   einzutragen.
4. App zeigt Doc-ID + Pfad an und bietet einen Button "Im Wiki öffnen"
   (öffnet `/i/<id>` – der stabile Link, der auch nach späteren
   Verschiebungen/Umbenennungen der Seite funktioniert). Von dort kann der
   Kollege im normalen Wiki.js-Editor frei weiterschreiben.
