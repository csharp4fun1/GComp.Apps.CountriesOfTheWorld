# Länder der Welt

Lern- und Spaßspiel zu den Ländern der Erde. Blazor WebAssembly auf .NET 10, installierbar als PWA und offline spielbar. Es gibt kein Backend, der Lernstand liegt im `localStorage` des Browsers.

## Spielmodi

| Modus | Adresse |
| --- | --- |
| Land → Hauptstadt | `/spielen/hauptstadt` |
| Hauptstadt → Land | `/spielen/land` |
| Umriss → Land | `/spielen/umriss` |
| Flagge → Land | `/spielen/flagge` |
| Flagge selbst bauen (Profis) | `/spielen/flagge-bauen` |
| Turnier in fünf Schwierigkeiten | `/turnier` |

Jede Runde hat bis zu zehn Fragen. Kontinent, Schwierigkeit und Antwortart (vier Antworten oder Eintippen) sind wählbar.

Ein Turnier mischt zehn Aufgaben aus mehreren Modi und zeigt am Ende alle Aufgaben mit den gegebenen Antworten. Welche Aufgaben und Länder in welcher Schwierigkeit vorkommen, steht in `Game/Tournament.cs`.

## Starten

Benötigt das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet run --project src/GComp.Apps.CountriesOfTheWorld
dotnet test
dotnet publish src/GComp.Apps.CountriesOfTheWorld -c Release -o publish
```

`publish/wwwroot` ist eine statische Website. Der Webserver muss unbekannte Pfade auf `index.html` umleiten. Offline-Betrieb und Installation gehen nur mit der veröffentlichten Version über HTTPS (oder `localhost`), nicht mit `dotnet run`.

Bei Betrieb in einem Unterverzeichnis `<base href>` in `index.html` vor dem Publish anpassen.

## Veröffentlichen

Jeder Push auf `main` testet die App und veröffentlicht sie über GitHub Pages (`.github/workflows/pages.yml`):
<https://csharp4fun1.github.io/GComp.Apps.CountriesOfTheWorld/>

Einmalig nötig: in den Repository-Einstellungen unter „Pages“ als Quelle „GitHub Actions“ wählen.

## Aufbau

- `src/…/Game`: Spiellogik ohne UI (Fragen, Runden, Prüfung getippter Antworten)
- `src/…/Services`: Laden der Länderdaten, Lernstand
- `src/…/Pages`, `Components`: Oberfläche
- `tests`: Tests der Spiellogik gegen die echten Länderdaten
- `tools/geodata`: erzeugt Umrisse und Flaggen

## Länderdaten

`wwwroot/data/countries.json` wird von Hand gepflegt: Name, Hauptstadt, Kontinent, Schwierigkeit (1 bis 3), weitere gültige Schreibweisen und ein optionaler Hinweis, der nach der Antwort erscheint.

`wwwroot/data/flags.json` beschreibt von Hand den Aufbau der Flaggen für das Selbstbauen: Aufteilung, Farben und Emblem. Flaggen mit anderen Grundformen (Kreuze, Dreiecke, Diagonalen) fehlen dort und kommen in diesem Modus nicht vor. Embleme mit gleicher Beschreibung gelten als gleich.

`wwwroot/data/outlines.json` und `wwwroot/flags` sind generiert und werden so aktualisiert:

```sh
cd tools/geodata
npm ci
npm run build
```

`npm run emblems` löst die Embleme aus den Flaggen heraus (`wwwroot/emblems`, `wwwroot/data/emblems.json`). Das ist nötig, wenn sich `flags.json` oder die Flaggen ändern, und braucht einmalig `npx playwright install chromium`.

Ausschnitte (ohne Überseegebiete) und die Zuordnung umstrittener Gebiete stehen kommentiert in `build.mjs`.

## Quellen

Umrisse: Natural Earth über world-atlas. Flaggen: flag-icons. Schrift: Baloo 2. Lizenztexte in `wwwroot/licenses.txt`.
