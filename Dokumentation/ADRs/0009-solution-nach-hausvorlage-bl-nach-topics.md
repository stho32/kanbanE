# ADR-0009: Solution nach Hausvorlage, Fachlogik nach fachlichen Topics

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Betreiber (sh), Entscheidung vom 2026-11-28; festgehalten von Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Entscheidung des Betreibers; R00002 nennt die neuen Projekte und die Topics `Zertifikate` und `Instanz` bereits)
**Erprobt durch**: — (kein Bau nötig; der Schnitt ist eine Vorgabe. Gelesen wurde das Gerüst im alten Schnitt in `Source/` des Zweigs `karte/1`)

## Kontext

ADR-0001 schneidet die Solution in sieben Projekte: `KanbanE.Host`, `KanbanE.Kern`, `KanbanE.Datenzugriff`, drei Testprojekte und `KanbanE.Werkzeuge`. Der Kern sollte innen Themenordner tragen, die technische Schicht stand aber außen: drei Projektdateien, drei Namespaces, und jede Fachlichkeit, die SQL braucht, liegt in zwei Projekten. Es gibt noch keinen Code auf `main`; das Gerüst aus I0001 wird im alten Schnitt gebaut.

Der Betreiber hat am 2026-11-28 entschieden (wörtlich): „Bitte das Projekt mit den unittests ‚KanbanE.Tests' nennen", „und .IntegrationTests und so", „Die Projektnamen englisch bitte", Schnitt nach Hausvorlage (`~/.claude/app-architectures/dotnet-server-side-blazor/`, `dotnet-cli-tool/`, ohne Blazor), und: „BL nach Topics und so, nicht nach technischen Kriterien sortieren". Die Projektliste folgt daraus als `Web`, `BL`, `BL.Tests`, `BL.IntegrationTests`, `AcceptanceTests`, `Tools`; der Name des Unit-Testprojekts ist von der Betreiber-Formulierung „KanbanE.Tests" auf `KanbanE.BL.Tests` geschärft, damit Testprojekt und getestetes Projekt im Namen zusammengehören (`AI-Team/factory.md`, „Umgebung").

Kein Qualitätsziel mit Szenario treibt diesen Schnitt — die fünf Szenarien der Wurzel (Antwortzeit, Live, Integrität, Start, Nachvollziehbarkeit) sind von der Projektgrenze unberührt. Getrieben wird er von Wartbarkeit und Hauskonvention: der Betreiber will den Schnitt der Vorlage und will die Fachlichkeit im Ordnerbaum wiederfinden. Was die Wahl kostet, steht unten.

## Optionen

### Option A: Sechs Projekte nach Hausvorlage, Fachlogik nach Topics
`KanbanE.Web` (Host), `KanbanE.BL` (ein Projekt, innen Topic-Ordner mit Einstieg, Datentypen und Operationen des Themas), `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`, `KanbanE.Tools`.

- Vorteile: Projektliste und Abhängigkeit Web → BL wie die Vorlage (`dotnet-server-side-blazor/01-project-structure.md`, `dotnet-cli-tool/ARCHITECTURE.md`, „Dependency Rule"); zu einer Anforderung gibt es einen Ordner statt drei Projektstellen; Tests spiegeln die Topics, ein Testordner führt zum geprüften Ordner; ein Projekt weniger als heute.
- Nachteile: die Richtung „Fachlogik kennt die Datenbanktechnik nur über ihre Provider" erzwingt kein Compiler mehr; die Blazor-Vorlage ordnet die BL technisch (`Models/`, `Operations/`, `Integrations/`, `Interfaces/`), das Projekt weicht bewusst ab; ein BL-Projekt wächst über alle 166 Interactions.

### Option B: Sieben Projekte wie ADR-0001, Themenordner im Kern
Host, Kern, Datenzugriff getrennt; im Kern Themenordner.

- Vorteile: der Compiler erzwingt die Abhängigkeitsrichtung; der Datenzugriff ist ohne Fachlogik baubar; die Schichtung ist ohne Zusatzwerkzeug sichtbar.
- Nachteile: die Projektgrenze zieht den Schnitt nach Technik, obwohl die Fachlichkeit ihn trägt; jede Fachlichkeit mit Datenzugriff ändert zwei Projekte; drei Projektdateien mehr zu pflegen; widerspricht dem Betreiber-Entscheid und der Vorlage, deren BL ein Projekt ist.

### Option C: Ein Projekt je Fachkontext
`Boards`, `Aufgaben`, `Zeiten`, `Berichte` … je als eigenes Projekt, dazu Web und Tests.

- Vorteile: harte Modulgrenzen; Topics sofort als Projekte sichtbar; eine spätere Trennung in Dienste wäre billig.
- Nachteile: Grenzen vor dem ersten Slice geraten (ADR-0001, Option C); jedes Topic braucht Projektdatei, Referenz und Testspiegel; jede Grenzkorrektur ist ein Umbau. Die Vorlage kennt diesen Schnitt nicht.

### Option D: Zwei Projekte, Fachlogik im Web-Projekt
`KanbanE.Web` mit Ordnern für die Fachlogik, dazu ein Testprojekt.

- Vorteile: kleinste Pflege.
- Nachteile: die Fachlogik ließe sich nicht ohne ASP.NET Core bauen und testen; Endpunkte und Fachregeln können sich vermischen; der Test müsste Web referenzieren; verletzt Leitplanke 10 (getrennte Testebenen) und die Vorlage.

### Test-Framework
Unverändert NUnit 4 nach ADR-0001; dieser ADR entscheidet nur den Schnitt.

## Entscheidung

**Gewählt: Option A.**

Die Vorlage schneidet Web und BL als zwei Projekte, und der Betreiber hat diesen Schnitt gewählt; innerhalb der BL trägt die Fachlichkeit den Ordnerbaum, nicht die technische Rolle. Ein Topic-Ordner hält alles, was zu einem Thema gehört — Einstieg, Datentypen, Operationen, Repository und sein SQL —, sodass eine Anforderung in einem Ordner gelesen und geändert wird. Die technische Zwischenschicht `Operations/`, `Integrations/`, `Models/`, `Interfaces/` entfällt auf oberster Ebene; sie widerspräche `commands/architektur/_modell.md` („Ordnersorten") und der Lesson `Coding-Style/thematische-ordner-statt-technischer-typen.md`.

Bewusst in Kauf genommen:
- **Die Abhängigkeitsrichtung erzwingt kein Compiler.** Dass die BL weder Web noch ASP.NET Core und SQL nur in Providern kennt, prüft ein Architekturtest in `KanbanE.BL.Tests` (Regeln unten) — ein Test kann man umgehen, eine Projektgrenze nicht.
- **Abweichung von der Blazor-Vorlage.** Deren technische BL-Ordner werden nicht übernommen. Begründung: die Vorlage behandelt Topics nicht ausdrücklich; der Betreiber-Entscheid und `_modell.md` gehen vor. Der `dotnet-cli-tool`-Zweig der Vorlage ordnet dagegen fachlich (`<Domain>/` mit Repository und Command) und stützt die Wahl.
- **Ein großes BL-Projekt.** Es trägt alle Fachlichkeiten; die Ordnung muss der Entwickler je Slice halten, sonst entsteht ein Sammelprojekt. Der Architekturtest hält wenigstens die groben Regeln.

## Konsequenzen

**Positiv:**
- `dotnet sln list` nennt genau sechs Projekte; die Abhängigkeit Web → BL ist die der Vorlage.
- Ein Fachthema ist ein Ordner: Einstieg im Root, Datentypen und Operationen daneben, Repository und SQL im selben Ordner — eine Datenhoheit, ein Ort.
- Die Testprojekte spiegeln die Topics; ein fehlgeschlagener Test zeigt über seinen Ordner, welches Thema betroffen ist.
- Die BL ist ohne ASP.NET Core baubar und testbar.

**Negativ / Inkauf zu nehmen:**
- Regelverstöße gegen die Richtung (Web-Typ in der BL, SQL außerhalb eines Providers) fallen erst im Test und im Review auf, nicht beim Bauen.
- Der Umbau trifft ein Gerüst, das gerade im alten Schnitt gebaut wird: Karte #1 muss vor dem Umbau auf `main` sein, sonst entsteht ein Konflikt (Umbaukarte #167).
- `KanbanE.BL` referenziert die Konfigurationspakete (`Microsoft.Extensions.Configuration.*`, `.Binder`) und `Microsoft.Data.SqlClient` selbst; sie sind .NET-Extensions, kein ASP.NET Core. Die Migrations-`.sql` werden eingebettete Ressourcen der BL.

**Festlegungen, die dazugehören:**

*Ablage und Projekte.* `Source/`, darunter `Directory.Build.props` (unverändert), `kanbanE.sln` und genau sechs Projekte, Namespace = Projektname:

| Projekt | Rolle | Abhängigkeit |
|---|---|---|
| `KanbanE.Web` | Host: `Program.cs`, Endpunkte, Ereignisstrom, `wwwroot/` (eingebettet) | → `KanbanE.BL` |
| `KanbanE.BL` | Fachlogik nach Topics, SQL-Zugriff und Migrationen | keine Projekt-Referenz, kein ASP.NET Core |
| `KanbanE.BL.Tests` | Unit-Tests je Topic, Architekturtest | → `KanbanE.BL` |
| `KanbanE.BL.IntegrationTests` | Migrationen und Provider gegen echte Test-Datenbank, `Testhilfen/` | → `KanbanE.BL` |
| `KanbanE.AcceptanceTests` | vier Schichten (Testfaelle/Testsprache/Treiber/Testumgebung) | → `KanbanE.BL` (Antworttypen, Journal); `KanbanE.Web` nur als Bauerzeug (`ReferenceOutputAssembly="false"`), gestartet als Kindprozess |
| `KanbanE.Tools` | Playwright-Browser installieren ohne `pwsh` | keine |

*Topics der BL.* Topic = Ordner mit genau einem Einstiegspunkt (Integration) im Root; Datentypen und reine Operationen desselben Themas liegen darin; `Data/` und `Operations/` erst ab etwa sieben Dateien je Topic. Zwei Einstiegspunkte heißen zwei Topics, außer sie teilen Zustand (Aggregat). Repository (Provider) und sein SQL liegen im Topic des Fachthemas. Auf oberster Ebene der BL gibt es keinen Ordner `Operations/`, `Integrations/`, `Models/`, `Interfaces/`, `Common/`, `Shared/`, `Helpers/`, `Utils/`, `Services/`, `Extensions/`. Geplante Topics werden erst als Baustein und Ordner angelegt, wenn der erste Slice sie füllt; mit dem Gerüst aus Karte #1 gefüllt sind `Instanz`, `Konfiguration`, `Migrationen`, `Datenzugriff`, als Nächstes kommt `Zertifikate` aus R00002. Vorgesehene Topics der Fachlichkeit (aus D0001–D0018, Reihenfolge prüft der Slice): `Benutzer`, `Schluessel`, `Boards` (mit `Boards/Rechte/`), `Aufgaben`, `Zeiten`, `Berichte`, `Ereignisse`. `Datenzugriff` ist der einzige Topic-Name mit technischer Aufgabe (Verbindung, Transaktion, Parameter) und trägt bewusst kein Repository; die Vertragssammlung der Host-Grenze bleibt erlaubt (`_modell.md`).

*Tabelle alt → neu* (Stand `Source/` im Zweig `karte/1`; gilt für den entwickler als Arbeitsanweisung):

| alt | neu |
|---|---|
| `KanbanE.Host/` (`Program.cs`, `wwwroot/`) | `KanbanE.Web/` (`Program.cs`, `wwwroot/`; Namespace `KanbanE.Web`) |
| `KanbanE.Host/Konfiguration/{Konfiguration,Konfigurationsdatei,KonfigurationLeser}.cs` | `KanbanE.BL/Konfiguration/` (Namespace `KanbanE.BL.Konfiguration`; Dateizugriff als API-Klasse mit Interface) |
| `KanbanE.Host/Instanz/Programmversion.cs` | `KanbanE.BL/Instanz/Programmversion.cs` |
| `KanbanE.Kern/Instanz/{Instanzauskunft,InstanzInteractor}.cs` | `KanbanE.BL/Instanz/` |
| `KanbanE.Kern/` (künftige Fachlichkeit) | `KanbanE.BL/<Topic>/`, Einstieg im Topic-Root |
| `KanbanE.Datenzugriff/{SqlVerbindung,SqlTransaktion,SqlZugriff,Abfrageparameter}.cs` | `KanbanE.BL/Datenzugriff/` |
| `KanbanE.Datenzugriff/Migrationen/*.cs` und `0001_schemamigration.sql` | `KanbanE.BL/Migrationen/` (`.sql` als eingebettete Ressource in `KanbanE.BL.csproj`) |
| `KanbanE.Einheitstests/{Instanz,Migrationen}/` | `KanbanE.BL.Tests/{Instanz,Migrationen}/` (Namespace `KanbanE.BL.Tests.*`) |
| `KanbanE.Integrationstests/Migrationen/` | `KanbanE.BL.IntegrationTests/Migrationen/` |
| `Testgemeinsam/*.cs` (über `<Compile Include>` verlinkt) | `KanbanE.BL.IntegrationTests/Testhilfen/` (normale Dateien, kein Link); `KanbanE.AcceptanceTests` bekommt, was es davon braucht (Test-Datenbank, Journal), als eigenen Code unter `Testumgebung/` — kein Verweis auf ein anderes Testprojekt |
| `KanbanE.Akzeptanztests/` | `KanbanE.AcceptanceTests/` (vier Schichten unverändert; Namespaces `KanbanE.AcceptanceTests.*`; `Testumgebung/Programmpfad.cs` sucht `KanbanE.Web.dll` im Ordner `KanbanE.Web`; Projektverweise auf `KanbanE.BL` statt auf Kern und Datenzugriff) |
| `KanbanE.Werkzeuge/` | `KanbanE.Tools/` (Namespace `KanbanE.Tools`) |
| `\`-Pfade der Projekteinträge in `.sln` und in Skripten | dieselben Projekte unter `Source/…`; CI- und Skriptpfade auf `KanbanE.Web` und `KanbanE.BL.Tests` |

Zusätzlich: `Directory.Build.props` und `kanbanE.sln` behalten ihren Ort; die Projekteinträge der `.sln` ändern nur Name und Pfad. Die Dateien selbst werden nur verschoben oder umbenannt — Inhalt, Typen und Verhalten bleiben, ebenso die Testnamen und `TestCategory`-Werte. Die Pakete `Microsoft.Data.SqlClient` und `System.Security.Cryptography.Pkcs` sowie der `EmbeddedResource`-Eintrag für `Migrationen/*.sql` wandern aus `KanbanE.Datenzugriff.csproj` in `KanbanE.BL.csproj`; `Microsoft.Extensions.Configuration.*` und `.Binder` kommen dort ausdrücklich hinzu (im Web-SDK gab es sie bisher ohne Eintrag); `Microsoft.Extensions.FileProviders.Embedded` und Serilog bleiben in `KanbanE.Web.csproj`.

*Tests.* `KanbanE.BL.Tests/<Topic>/` und `KanbanE.BL.IntegrationTests/<Topic>/` spiegeln die Topic-Ordner; `KanbanE.AcceptanceTests/Testfaelle/` und `Testsprache/` gliedern darin je Topic. Kein Projektverweis zwischen Testprojekten; gemeinsame Helfer liegen als `Testhilfen/` in `KanbanE.BL.IntegrationTests`.

*Architekturtest* in `KanbanE.BL.Tests/Architektur/` (Durchsetzung der Regeln, die der Compiler nicht mehr trägt):

- **R1 Projektliste**: `Source/kanbanE.sln` nennt genau `KanbanE.Web`, `KanbanE.BL`, `KanbanE.BL.Tests`, `KanbanE.BL.IntegrationTests`, `KanbanE.AcceptanceTests`, `KanbanE.Tools`.
- **R2 Abhängigkeitsrichtung**: die Assembly `KanbanE.BL` referenziert kein anderes Projekt der Solution und keine Assembly `Microsoft.AspNetCore.*`; kein Testprojekt referenziert `KanbanE.Web` als Assembly (ein Bauerzeug-Verweis mit `ReferenceOutputAssembly="false"` auf das startbare Projekt ist erlaubt, damit es vor dem Test gebaut ist).
- **R3 Ordnerordnung**: die obersten Ordner unter `Source/KanbanE.BL/` heißen nicht `Operations`, `Integrations`, `Models`, `Interfaces`, `Common`, `Shared`, `Helpers`, `Utils`, `Services`, `Extensions`, `Dtos`.
- **R4 SQL nur im Provider**: ein Typ der BL, der `Microsoft.Data.SqlClient` verwendet, liegt im Namespace eines Topic-Ordners `Datenzugriff` oder `Migrationen` oder ist ein `Repository`-Typ eines Fachthemas.
- **R5 Testspiegel**: jeder oberste Ordner von `KanbanE.BL.Tests` und `KanbanE.BL.IntegrationTests` (ausgenommen `Testhilfen`, `Architektur`) hat einen gleichnamigen Ordner in `KanbanE.BL`.

Der Test liest die Solution und die Ordner über eine API-Klasse (Pfad ab `AppContext.BaseDirectory` aufwärts bis `Source/kanbanE.sln`), nicht über feste absolute Pfade. Er war je Regel einmal rot (Ordner anlegen bzw. Referenz hinzufügen), sonst ist er kein Wächter.

*Befehle der Umgebung* (`AI-Team/factory.md`, Abschnitt „Umgebung") folgen dieser Ablage: Gate und Tests über `Source/kanbanE.sln`, Start und Veröffentlichen über `Source/KanbanE.Web`, Browser-Installation über `Source/KanbanE.Tools`, Akzeptanztests über `Source/KanbanE.AcceptanceTests`. Die wörtliche Fassung reicht der architekt dem Director als Vorschlag ein.

## Quellen / Bezuege

- Betreiber-Entscheidungen 2026-11-28 (Projektnamen englisch; `KanbanE.Tests`/`.IntegrationTests`; Schnitt nach Hausvorlage ohne Blazor; „BL nach Topics"); protokolliert in `AI-Team/factory.md`, „Umgebung", und in der Wurzel des Modells
- `~/.claude/app-architectures/dotnet-server-side-blazor/01-project-structure.md` (Solution Layout, Projekt-Abhängigkeiten), `05-testing-strategy.md` (Testprojekte spiegeln die BL); `~/.claude/app-architectures/dotnet-cli-tool/ARCHITECTURE.md` (Dependency Rule, `<Domain>/` mit Repository, `Result`)
- `~/.claude/commands/architektur/_modell.md` („Ordnersorten": Topic, Aggregat, Gruppierung, Vertragssammlung); Skill `csharp-stil` (C03 IODA, C05 Host-Adapter, C07, C10, C18, C21); `Coding-Style/thematische-ordner-statt-technischer-typen.md`
- R00002 (`Zertifikate`, `Instanz`, `KanbanE.BL`); Vision Leitplanken 1, 10, 13
- [ADR-0001: Solution-Schnitt und Test-Framework](0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt; [ADR-0002: Datenzugriff und Migrationen](0002-datenzugriff-und-migrationen.md), [ADR-0004: Konfiguration](0004-konfiguration.md) — Pfade nachgeführt; [ADR-0003](0003-oberflaeche-eingebettet.md), [ADR-0008](0008-zertifikatsablage-san-liste-und-treiberpruefung.md)
