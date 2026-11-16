// Hello World für die Harness: eine Frage an Claude stellen und die Antwort ausgeben.
//
// Starten (im Ordner LlmHarness):
//   dotnet run --project src/Harness.Cli -- "Sag Hallo auf Deutsch"
//
// Voraussetzung: Die Umgebungsvariable ANTHROPIC_API_KEY enthält deinen API-Schlüssel.

using Harness.Core;
using Harness.Providers.Anthropic;

// 1. Die Frage kommt von der Kommandozeile, sonst nehmen wir einen Standardtext.
var question = args.Length > 0 ? string.Join(" ", args) : "Sag in einem Satz Hallo.";

// 2. Den Provider wählen. Die AgentLoop kennt nur das Interface ILlmProvider.
//    Für Tests steckt man hier einen ScriptedProvider hinein, für echte Läufe diesen hier.
ILlmProvider provider = new AnthropicProvider();

// 3. Die Agentenschleife bauen. Noch ohne Werkzeuge (leere Liste),
//    damit endet jeder Lauf nach genau einem Modellaufruf.
var agent = new AgentLoop(provider, tools: []);

// 4. Der Verlauf ist eine einfache Liste von Nachrichten. Die Schleife hängt die Antworten hinten an.
var conversation = new List<ChatMessage> { ChatMessage.User(question) };

Console.WriteLine($"Du:     {question}");

// 5. Lauf starten. RunAsync liefert nach und nach "Ereignisse", auf die wir reagieren.
await foreach (var ev in agent.RunAsync(conversation))
{
    switch (ev)
    {
        case AssistantMessageEvent msg:
            Console.WriteLine($"Claude: {msg.Message.Text}");
            break;

        case RunFinishedEvent done:
            Console.WriteLine();
            Console.WriteLine($"[Fertig: {done.StopReason}, {done.Turns} Zug, " +
                              $"{done.TotalUsage.InputTokens} Tokens rein, {done.TotalUsage.OutputTokens} Tokens raus]");
            break;
    }
}
