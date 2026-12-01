# Gasflaschen-Verwaltung

Windows-Desktopanwendung zur Verwaltung von Kunden, Flaschenarten, Ausleihen und Rückgaben. Die WPF-Oberfläche erstellt Rechnungstexte aus den erfassten Bewegungen; die Daten werden lokal in einer SQLite-Datenbank gespeichert.

## Funktionen

- Kunden und Flaschenarten anlegen und bearbeiten.
- Ausleihen und Rückgaben über Dialoge buchen.
- Buchungsliste filtern und Bewegungen stornieren statt löschen.
- Bestände und Bewegungen je Kunde anzeigen.
- Rechnungstexte für einen wählbaren Zeitraum mit Miettagen und Gesamtbestand erzeugen und in die Zwischenablage kopieren.
- Datenbank beim Start automatisch anlegen oder aktualisieren und Sicherungen erstellen.
- Mehrfachstarts innerhalb derselben Windows-Sitzung verhindern.

Noch nicht enthalten sind PDF-/Excel-Export, der Import bestehender Daten und das Deaktivieren von Kunden oder Flaschenarten.

## Projektstruktur

- `Gasflaschen.sln` – Solution mit allen vier Projekten.
- `src/Gasflaschen.Core` – Fachlogik ohne UI- oder Datenbank-Abhängigkeiten (`net11.0`).
  - `Models` – Kunden, Flaschenarten und Bewegungen.
  - `Calculations` – Bestände, Mietzeiträume und Plausibilitätsprüfung.
  - `Text` – Rechnungstexte und Gesamtbestand-Aufzählung.
  - `Abstractions` – Repository-Schnittstellen.
- `src/Gasflaschen.Data` – Datenzugriff mit EF Core und SQLite (`net11.0`): DbContext, Repositories, Migrationen, Initialisierung und Sicherungen. Referenziert Core.
- `src/Gasflaschen.App` – WPF-Anwendung (`net11.0-windows`) mit CommunityToolkit.Mvvm und Dependency Injection. Enthält Views, ViewModels, Services, Styles und Assets. Referenziert Core und Data.
- `tests/Gasflaschen.Tests` – xUnit-Tests für Bestandsberechnung, Bewegungsvalidierung, Rechnungstexte, Repositories und Datenbanksicherungen (`net11.0`). Referenziert Core und Data.

## Voraussetzungen und Start

Für die Entwicklung und das Ausführen aus dem Quellcode werden Windows und ein .NET-SDK benötigt, das die konfigurierten Zielframeworks `net11.0` und `net11.0-windows` unterstützt.

Die folgenden Befehle im Ordner mit `Gasflaschen.sln` ausführen:

```powershell
dotnet restore Gasflaschen.sln
dotnet build Gasflaschen.sln
dotnet run --project src/Gasflaschen.App
```

## Datenbank und Sicherungen

Das Datenbankschema wird über EF-Core-Migrationen verwaltet. Die initiale Migration ist bereits in `src/Gasflaschen.Data/Migrations` enthalten und muss zur Einrichtung nicht erneut erzeugt werden.

Beim Programmstart wendet `DatabaseInitializer.InitializeAsync()` ausstehende Migrationen automatisch an. Dabei wird die Datenbank bei Bedarf angelegt.

Standardpfade:

- Datenbank: `%LOCALAPPDATA%\GasflaschenVerwaltung\gasflaschen.db`
- Sicherungen: `%LOCALAPPDATA%\GasflaschenVerwaltung\Backups`

Vor einer Schemaänderung an einer bestehenden Datenbank und beim Beenden der Anwendung wird eine Sicherung erstellt. Ohne vorhandene Datenbank wird keine Sicherung erzeugt. Standardmäßig werden die letzten 30 Sicherungen aufbewahrt. Pfade und Aufbewahrung sind über `DatabaseOptions` konfigurierbar.

## Rechenregeln

- Ausgabetag und Rückgabetag zählen jeweils als Miettag. Eine am selben Tag ausgegebene und zurückgegebene Flasche zählt für einen Miettag.
- Ausgaben erhöhen den abrechenbaren Bestand am Ausgabetag; Rückgaben werden grundsätzlich ab dem Folgetag abgezogen.
- Bei einem Tausch am selben Tag ersetzen neu ausgegebene Flaschen die zurückgegebenen, soweit diese bereits vor dem Tauschtag beim Kunden waren. Für die getauschte Menge entsteht kein doppelter Miettag, auch beim Wechsel der Flaschenart.
- Stornierte Bewegungen werden bei der Berechnung ignoriert.
- Der „Gesamtbestand“ unter dem Rechnungstext zeigt die Flaschen am Ende des Stichtags („bis“) bzw. heute; Rückgaben dieses Tages sind bereits abgezogen.
- Der Rechnungstext rechnet alle Flaschenarten eines Kunden zusammen; die Aufzählung am Ende nennt die Arten einzeln.
- Aneinandergrenzende Zeiträume mit gleichem Bestand werden zusammengefasst.

## Tests ausführen

Im Solution-Ordner:

```powershell
dotnet test Gasflaschen.sln
```

Die Datenbanktests verwenden temporäre SQLite-Datenbanken.

## Lizenz

Dieses Projekt steht unter der [MIT-Lizenz](https://opensource.org/license/mit).

Die Lizenz erlaubt die private und kommerzielle Nutzung, Veränderung und Weitergabe der Software. Bei der Weitergabe müssen der Copyright-Hinweis und der vollständige Lizenztext erhalten bleiben. Die Software wird ohne Gewährleistung gemäß den Bedingungen der MIT-Lizenz bereitgestellt.

Verwendete Bibliotheken und andere Drittanbieterkomponenten unterliegen ihren jeweiligen Lizenzen. Deren Lizenz- und Copyright-Hinweise sind bei der Weitergabe ebenfalls zu beachten.
