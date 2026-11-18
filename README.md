# Gasflaschen-Verwaltung

Grundgerüst der Solution (Stand: erste Version, nur Fachlogik).

## Projekte
- `src/Gasflaschen.Core` – Bibliothek ohne UI- und Datenbank-Abhängigkeiten (net11.0)
  - `Models` – Kunde, Flaschenart, Bewegung (Ausgabe/Rückgabe, Storno statt Löschen)
  - `Calculations` – Bestand, Zeiträume mit Miettagen, Plausibilitätsprüfung
  - `Text` – Generator für Rechnungstext und Gesamtbestand-Aufzählung
  - `Abstractions` – Repository-Schnittstellen (Implementierung folgt in `Gasflaschen.Data`)
- `tests/Gasflaschen.Tests` – xUnit-Tests, u. a. mit den Beispielen aus der Excel-Datei

- `src/Gasflaschen.Data` – EF Core + SQLite: DbContext, Repositories, Sicherung, Datenbank-Initialisierung

- `src/Gasflaschen.App` – WPF-Anwendung (MVVM mit CommunityToolkit.Mvvm, Dependency Injection)
  - Start: einzelne Programminstanz, Datenbank-Initialisierung, Sicherung beim Beenden
  - Ansichten: Ausleihen (Buchungsliste mit Filter und Storno), Kunden (Stammdaten, Bestand, Bewegungen),
    Rechnungstext (mit Zeitraum, Kopieren in die Zwischenablage), Flaschenarten
  - Dialoge: Neue Ausleihe, Rückgabe buchen

Noch nicht enthalten: PDF-/Excel-Export des Rechnungstexts, Import der bisherigen Excel-Daten,
Kunden/Flaschenarten deaktivieren statt löschen.

## Datenbank einrichten (einmalig)
Das Datenbankschema wird über EF-Core-Migrationen verwaltet. Die erste Migration muss einmal erzeugt werden:

    dotnet tool install --global dotnet-ef
    dotnet ef migrations add InitialCreate --project src/Gasflaschen.Data

Danach die App starten (`dotnet run --project src/Gasflaschen.App`). Beim Programmstart ruft die App `DatabaseInitializer.InitializeAsync()` auf. Das legt die Datenbank
unter `%LOCALAPPDATA%\GasflaschenVerwaltung` an bzw. aktualisiert sie. Vor jeder Schemaänderung einer
bestehenden Datenbank wird automatisch eine Sicherung erstellt. Weitere Sicherungen:
`DatabaseBackupService.CreateBackup()` (z. B. beim Beenden der App).

## Rechenregeln
- Ausgabetag und Rückgabetag zählen jeweils als Miettag.
- Der abrechenbare Bestand ändert sich am Ausgabetag und am Tag nach der Rückgabe.
- Tausch: Gibt ein Kunde am selben Tag Flaschen zurück und erhält andere (z. B. andere Flaschengröße), ersetzen die neuen die alten. Der Bestand bleibt gleich, der Tauschtag zählt nicht doppelt.
- Der „Gesamtbestand“ unter dem Text zeigt die Flaschen am Ende des Stichtags („bis“) bzw. heute.
- Der Rechnungstext rechnet alle Flaschenarten eines Kunden zusammen; die Aufzählung am Ende nennt die Arten einzeln.
- Aneinandergrenzende Zeiträume mit gleichem Bestand werden zusammengefasst.

## Tests ausführen
    dotnet test

Voraussetzung: .NET-11-SDK. Die Paketversionen in `Gasflaschen.Tests.csproj` bei Bedarf über NuGet aktualisieren.
