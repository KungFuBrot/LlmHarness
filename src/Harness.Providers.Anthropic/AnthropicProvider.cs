// Die Typen des SDK heißen teilweise genauso wie unsere eigenen (z. B. StopReason, Usage).
// Mit einem Alias ("Sdk.") ist im Code immer klar, welche Seite gemeint ist.
// "global::" ist nötig, weil unser eigener Namespace ebenfalls auf ".Anthropic" endet.
using Harness.Core;
using AnthropicClient = global::Anthropic.AnthropicClient;
using Sdk = global::Anthropic.Models.Messages;

namespace Harness.Providers.Anthropic;

/// <summary>
/// Schritt 1 ("Hello World"): ein minimaler Adapter von unserer Harness zur Anthropic-API.
///
/// Die Aufgabe eines Providers ist reine Übersetzung:
///   1. unser <see cref="LlmRequest"/>  →  Anfrage im Format des SDK
///   2. ein HTTP-Aufruf an POST /v1/messages (macht das SDK für uns)
///   3. Antwort des SDK  →  unsere <see cref="LlmResponse"/>
///
/// Bewusst weggelassen (kommt Schritt für Schritt):
///   - Werkzeuge (Tool-Definitionen mitschicken, tool_use-Blöcke zurückübersetzen)
///   - Streaming (Text erscheint Stück für Stück statt am Ende)
///   - Thinking-Blöcke im Verlauf zurückgeben
/// </summary>
public sealed class AnthropicProvider : ILlmProvider
{
    // Der Client kapselt HTTP, Wiederholungen bei Fehlern und die Authentifizierung.
    // Ohne Parameter liest er den API-Schlüssel aus der Umgebungsvariablen ANTHROPIC_API_KEY.
    private readonly AnthropicClient _client = new();

    private readonly string _model;

    public AnthropicProvider(string model = "claude-opus-5-5")
    {
        _model = model;
    }

    public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken ct = default)
    {
        // --- 1. Unsere Anfrage in das SDK-Format übersetzen ---
        var parameters = new Sdk.MessageCreateParams
        {
            Model = _model,

            // Obergrenze für die Länge der Antwort (in Tokens, grob ¾ Wort pro Token).
            // Wird sie erreicht, bricht das Modell mitten im Satz ab (StopReason.MaxTokens).
            MaxTokens = 16000,

            Messages = request.Messages.Select(ToSdkMessage).ToList(),
        };

        // Der System-Prompt steht bei Anthropic nicht in der Nachrichtenliste, sondern in einem eigenen Feld.
        if (!string.IsNullOrEmpty(request.SystemPrompt))
            parameters = parameters with { System = request.SystemPrompt };

        // --- 2. Das Modell aufrufen ---
        Sdk.Message response = await _client.Messages.Create(parameters, cancellationToken: ct);

        // --- 3. Die Antwort in unser Format zurückübersetzen ---
        // Die Antwort besteht aus "Content-Blöcken". Für Hello World nehmen wir nur Text-Blöcke.
        // (Claude Opus 5.5 denkt immer kurz nach; diese Thinking-Blöcke ignorieren wir vorerst.)
        var parts = new List<ContentPart>();
        foreach (Sdk.ContentBlock block in response.Content)
        {
            if (block.TryPickText(out Sdk.TextBlock? text))
                parts.Add(new TextPart(text.Text));
        }

        return new LlmResponse(
            new ChatMessage(Role.Assistant, parts),
            // Raw() liefert den Wert so, wie er im JSON der API steht, z. B. "end_turn".
            ToOurStopReason(response.StopReason?.Raw()),
            new Usage((int)response.Usage.InputTokens, (int)response.Usage.OutputTokens));
    }

    /// <summary>Eine unserer Nachrichten als SDK-Nachricht. Vorerst nur reiner Text.</summary>
    private static Sdk.MessageParam ToSdkMessage(ChatMessage message)
    {
        if (message.Parts.Any(p => p is not TextPart))
            throw new NotSupportedException("Schritt 1 kann nur Text senden. Werkzeuge folgen im nächsten Schritt.");

        return message.Role == Role.User
            ? new Sdk.UserMessageParam { Content = message.Text }
            : new Sdk.AssistantMessageParam { Content = message.Text };
    }

    /// <summary>
    /// Warum hat das Modell aufgehört?
    /// Das ist für die Agentenschleife die wichtigste Information: Nur bei "tool_use" geht es weiter.
    /// </summary>
    private static StopReason ToOurStopReason(string? reason) => reason switch
    {
        "tool_use" => StopReason.ToolUse,     // Modell will ein Werkzeug benutzen
        "max_tokens" => StopReason.MaxTokens, // Antwort wurde abgeschnitten
        "refusal" => StopReason.Refusal,      // Modell lehnt die Anfrage ab
        _ => StopReason.EndTurn,              // "end_turn": Modell ist fertig
    };
}
