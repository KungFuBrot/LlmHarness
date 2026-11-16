# Roadmap

## M0 – Grundgerüst ✅
- Nachrichtenmodell (Text, Werkzeugaufruf, Werkzeugergebnis), `ILlmProvider`, `ITool`, `IPermissionPolicy`
- `AgentLoop` mit parallelen Aufrufen, Fehlerbehandlung, Freigaben, `MaxTurns`, Ereignisstrom
- Tests mit `ScriptedProvider`

## M1 – Erster echter Provider
Bewusst in kleinen Schritten, jeder Schritt soll für sich verständlich sein.

- [x] **Schritt 1 – Hello World:** `Harness.Providers.Anthropic` (offizielles C#-SDK, NuGet `Anthropic`, Modell `claude-opus-5-5`)
  übersetzt nur Text hin und zurück. `Harness.Cli` stellt eine Frage und gibt die Antwort aus.
- [ ] Schritt 2 – Werkzeuge: Tool-Definitionen mitschicken, `tool_use`-Blöcke in `ToolCallPart` übersetzen,
  Ergebnisse als `tool_result` zurückgeben. Dazu ein erstes Mini-Werkzeug in der CLI (z. B. Uhrzeit).
- [ ] Schritt 3 – Gesprächsverlauf: Thinking-Blöcke unverändert im Verlauf zurückgeben, mehrere Fragen nacheinander in der CLI.
- [ ] Schritt 4 – Streaming: Text erscheint live, Stück für Stück.
- [ ] Schritt 5 – Robustheit: `refusal` (mit serverseitigem Fallback) und `max_tokens` sauber behandeln, API-Fehler abfangen.

## M2 – Werkzeuge und Freigaben
- Werkzeug-Schemas aus C#-Typen erzeugen und Eingaben vor der Ausführung validieren
- Eingebaute Werkzeuge: Dateien lesen/schreiben in einem Sandbox-Ordner, Shell mit Whitelist
- Interaktive Freigabe im Terminal (einmal / immer / nie)

## M3 – Kontext
- Token-Zählung und Budget pro Lauf
- Prompt-Caching (stabiler Präfix: Werkzeuge, System-Prompt, Verlauf)
- Kontext verdichten, wenn der Verlauf zu groß wird

## M4 – Nachvollziehbarkeit
- Läufe als JSONL aufzeichnen und wieder abspielen
- OpenTelemetry-Spans pro Modell- und Werkzeugaufruf
- Kleine Evaluationssuite: feste Aufgaben, Erfolgsquote, Kosten pro gelöster Aufgabe

## M5 – Mehrere Agenten
- Unteragenten als Werkzeug (Aufgabe delegieren, Ergebnis zusammenfassen)
- Einsatz im Snapmaker-Projekt
