# LlmHarness

**Eine eigene Agenten-Harness für Sprachmodelle, in C# / .NET 10.** Gemeint ist die Schicht, die aus einem
Sprachmodell einen Agenten macht: Werkzeuge anbieten, Aufrufe ausführen, Ergebnisse zurückgeben,
Kontext verwalten, Freigaben einholen und alles nachvollziehbar protokollieren.

> Status: **M1, Schritt 1**. Agentenschleife, Werkzeug- und Freigabemodell sowie Tests stehen (M0).
> Ein erster Anthropic-Provider kann eine Textfrage stellen und die Antwort ausgeben (noch ohne Werkzeuge).
> Referenzprojekt. Ziel ist, die Mechanik selbst zu bauen und zu verstehen, statt ein Framework zu benutzen.

## Stand

| Bereich | Stand |
|---|---|
| Fertig | M0: Nachrichtenmodell, `AgentLoop`, Schnittstellen für Anbieter, Werkzeuge und Freigaben |
| Umfang | 339 Zeilen C#: 200 im Kern (`src/Harness.Core`), 139 in den Tests |
| Tests | 5 xUnit-Tests gegen einen geskripteten Provider, Build und Test in GitHub Actions |
| Als Nächstes | M1: erster echter Provider (Anthropic), Streaming, Konsolen-Client |

```mermaid
flowchart LR
    m0["M0<br/>Grundgerüst"] --> m1["M1<br/>Erster Provider"] --> m2["M2<br/>Werkzeuge und Freigaben"] --> m3["M3<br/>Kontext"] --> m4["M4<br/>Nachvollziehbarkeit"] --> m5["M5<br/>Mehrere Agenten"]
    class m0 fertig
    class m1,m2,m3,m4,m5 geplant
    classDef fertig fill:#00a86b,stroke:#000,color:#000
    classDef geplant fill:#fff,stroke:#666,stroke-dasharray:5 4,color:#333
```

Grün: fertig. Gestrichelt: geplant.

## Aufbau

```
              ┌──────────── AgentLoop ─────────────┐
 Nutzer ──►   │  Modell fragen ──► Werkzeugaufrufe │ ──► Ereignisse (CLI, Logs, Tracing)
              │       ▲              │  Freigabe?   │
              │       └── Ergebnisse ◄┘  ausführen   │
              └──────────────┬─────────────────────┘
                             │ ILlmProvider
               Anthropic · weitere Anbieter · ScriptedProvider (Tests)
```

- **Provider-neutral:** Die Schleife kennt nur `ILlmProvider`. Anbieter-Adapter sind eigene Projekte.
- **Nur anhängen:** Der Verlauf wird fortgeschrieben, nie umgeschrieben. Das ist wichtig für Prompt-Caching und nachvollziehbare Läufe.
- **Parallele Werkzeugaufrufe:** Alle Aufrufe eines Zuges laufen gleichzeitig, ihre Ergebnisse gehen in einer Nachricht zurück.
- **Fehler sind Ergebnisse:** Unbekannte Werkzeuge, Ausnahmen und verweigerte Freigaben gehen als `IsError` an das Modell zurück, statt den Lauf abzubrechen.
- **Grenzen:** `MaxTurns` verhindert endlose Schleifen.

### Ablauf eines Laufs

```mermaid
flowchart TD
    start(["Nutzer-Nachricht"]) --> ask["Modell fragen<br/>ILlmProvider"]
    ask --> calls{"Werkzeugaufrufe?<br/>StopReason ToolUse"}
    calls -->|nein| done(["Fertig<br/>RunFinishedEvent"])
    calls -->|ja| perm{"Freigabe?<br/>IPermissionPolicy"}
    perm -->|erlaubt| run["Alle Aufrufe parallel ausführen<br/>ITool, Task.WhenAll"]
    perm -->|verweigert| err["Fehlerergebnis<br/>IsError"]
    run -->|"unbekannt oder Ausnahme"| err
    run --> append["Ergebnisse als eine Nachricht anhängen"]
    err --> append
    append -->|"nächster Zug, höchstens MaxTurns (25)"| ask
    append -.->|"MaxTurns erreicht"| abort(["Abbruch<br/>RunAbortedEvent"])
```

Jeder Schritt erscheint als Ereignis im Strom von `RunAsync`: `AssistantMessageEvent`, `ToolCalledEvent`,
`ToolFinishedEvent` und am Ende `RunFinishedEvent` oder `RunAbortedEvent`, jeweils mit dem Tokenverbrauch.

### Dateien

| Pfad | Inhalt |
|---|---|
| `src/Harness.Core/Messages.cs` | Nachrichtenmodell: `TextPart`, `ToolCallPart`, `ToolResultPart`, `StopReason`, `Usage` |
| `src/Harness.Core/Abstractions.cs` | `ILlmProvider`, `ITool`, `IPermissionPolicy`, `ToolResult` |
| `src/Harness.Core/AgentLoop.cs` | Die Schleife, `AgentOptions` und die Ereignistypen |
| `tests/Harness.Tests/AgentLoopTests.cs` | Tests mit `ScriptedProvider` |
| `docs/roadmap.md` | Meilensteine M0 bis M5 |

## Tests

| Test | Prüft |
|---|---|
| `Executes_tool_and_feeds_result_back` | Werkzeug wird ausgeführt, das Ergebnis geht ans Modell zurück |
| `Parallel_calls_are_answered_in_one_message` | Parallele Aufrufe werden in einer Nachricht beantwortet |
| `Unknown_tool_and_exceptions_become_error_results` | Unbekannte Werkzeuge und Ausnahmen werden zu Fehlerergebnissen |
| `Denied_permission_does_not_run_the_tool` | Bei verweigerter Freigabe läuft das Werkzeug nicht |
| `Stops_at_max_turns` | Bei `MaxTurns` ist Schluss |

## Starten

```bash
dotnet test
```

Hello World mit einem echten Modell (braucht die Umgebungsvariable `ANTHROPIC_API_KEY`):

```bash
dotnet run --project src/Harness.Cli -- "Sag Hallo auf Deutsch"
```

## Roadmap

| Meilenstein | Inhalt | Status |
|---|---|---|
| M0 – Grundgerüst | Nachrichtenmodell, `AgentLoop` mit parallelen Aufrufen, Fehlerbehandlung, Freigaben, `MaxTurns`, Ereignisstrom, Tests | fertig |
| M1 – Erster echter Provider | `Harness.Providers.Anthropic` mit dem offiziellen C#-SDK, Streaming, Stop-Gründe `refusal` und `max_tokens`, Konsolen-Client | als Nächstes |
| M2 – Werkzeuge und Freigaben | Schemas aus C#-Typen, Eingaben validieren, Datei- und Shell-Werkzeuge in einer Sandbox, Freigabe im Terminal | geplant |
| M3 – Kontext | Token-Budget, Prompt-Caching, Verlauf verdichten | geplant |
| M4 – Nachvollziehbarkeit | Läufe als JSONL aufzeichnen und abspielen, OpenTelemetry, kleine Evaluationssuite | geplant |
| M5 – Mehrere Agenten | Unteragenten als Werkzeug, Einsatz im Snapmaker-Projekt | geplant |

Details: [docs/roadmap.md](docs/roadmap.md).

## Verlauf

| Datum | Commit | Inhalt |
|---|---|---|
| 10.11.2026 | M0: Agentenschleife mit Werkzeugen, Freigaben, Tests und Roadmap | Nachrichtenmodell, `AgentLoop`, Schnittstellen, 5 Tests, CI (12 Dateien, +970 Zeilen) |

## Anwendung

Die Harness ist die Grundlage für den Agenten in [SnapmakerPhysicalAI](https://github.com/KungFuBrot/SnapmakerPhysicalAI):
Dort werden Maschinenbefehle als Werkzeuge registriert, und gefährliche Aktionen laufen über die Freigabe-Policy.
Geplant sind dort (Phase 5) Werkzeuge wie `get_state`, `capture_image`, `plan_drawing`, `simulate_job` und
`execute_job`, letzteres nur nach Freigabe durch den Menschen.
