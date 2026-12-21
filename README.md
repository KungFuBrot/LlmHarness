# LlmHarness

**My own agent harness for language models, in C# / .NET 10.** That means the layer that turns a
language model into an agent: offering tools, executing calls, returning results,
managing context, asking for permission and logging everything traceably.

> Status: **M1, step 1**. Agent loop, tool and permission model and tests are in place (M0).
> A first Anthropic provider can ask a text question and print the answer (no tools yet).
> Reference project. The goal is to build and understand the mechanics myself instead of using a framework.

## Progress

| Area | State |
|---|---|
| Done | M0: message model, `AgentLoop`, interfaces for providers, tools and permissions |
| Size (M0) | 339 lines of C#: 200 in the core (`src/Harness.Core`), 139 in the tests |
| Tests | 5 xUnit tests against a scripted provider, build and test in GitHub Actions |
| Next | Rest of M1: streaming, stop reasons, console client |

```mermaid
flowchart LR
    m0["M0<br/>Foundation"] --> m1["M1<br/>First provider"] --> m2["M2<br/>Tools and permissions"] --> m3["M3<br/>Context"] --> m4["M4<br/>Observability"] --> m5["M5<br/>Multiple agents"]
    class m0 done
    class m1,m2,m3,m4,m5 planned
    classDef done fill:#00a86b,stroke:#000,color:#000
    classDef planned fill:#fff,stroke:#666,stroke-dasharray:5 4,color:#333
```

Green: done. Dashed: planned.

## Architecture

```
              ┌──────────── AgentLoop ─────────────┐
 User    ──►  │  ask model   ──►   tool calls      │ ──► events (CLI, logs, tracing)
              │       ▲              │ permission? │
              │       └─── results ◄─┘  execute    │
              └──────────────┬─────────────────────┘
                             │ ILlmProvider
               Anthropic · other providers · ScriptedProvider (tests)
```

- **Provider-neutral:** The loop only knows `ILlmProvider`. Provider adapters are separate projects.
- **Append only:** The history is extended, never rewritten. This matters for prompt caching and traceable runs.
- **Parallel tool calls:** All calls of a turn run at the same time, their results go back in one message.
- **Errors are results:** Unknown tools, exceptions and denied permissions go back to the model as `IsError` instead of aborting the run.
- **Limits:** `MaxTurns` prevents endless loops.

### Flow of a run

```mermaid
flowchart TD
    start(["User message"]) --> ask["Ask model<br/>ILlmProvider"]
    ask --> calls{"Tool calls?<br/>StopReason ToolUse"}
    calls -->|no| done(["Finished<br/>RunFinishedEvent"])
    calls -->|yes| perm{"Permitted?<br/>IPermissionPolicy"}
    perm -->|allowed| run["Run all calls in parallel<br/>ITool, Task.WhenAll"]
    perm -->|denied| err["Error result<br/>IsError"]
    run -->|"unknown or exception"| err
    run --> append["Append results as one message"]
    err --> append
    append -->|"next turn, at most MaxTurns (25)"| ask
    append -.->|"MaxTurns reached"| abort(["Abort<br/>RunAbortedEvent"])
```

Every step appears as an event in the `RunAsync` stream: `AssistantMessageEvent`, `ToolCalledEvent`,
`ToolFinishedEvent` and finally `RunFinishedEvent` or `RunAbortedEvent`, each with the token usage.

### Files

| Path | Content |
|---|---|
| `src/Harness.Core/Messages.cs` | Message model: `TextPart`, `ToolCallPart`, `ToolResultPart`, `StopReason`, `Usage` |
| `src/Harness.Core/Abstractions.cs` | `ILlmProvider`, `ITool`, `IPermissionPolicy`, `ToolResult` |
| `src/Harness.Core/AgentLoop.cs` | The loop, `AgentOptions` and the event types |
| `tests/Harness.Tests/AgentLoopTests.cs` | Tests with `ScriptedProvider` |
| `docs/roadmap.md` | Milestones M0 to M5 (German) |

## Tests

| Test | Checks |
|---|---|
| `Executes_tool_and_feeds_result_back` | The tool runs and the result goes back to the model |
| `Parallel_calls_are_answered_in_one_message` | Parallel calls are answered in one message |
| `Unknown_tool_and_exceptions_become_error_results` | Unknown tools and exceptions become error results |
| `Denied_permission_does_not_run_the_tool` | A denied tool does not run |
| `Stops_at_max_turns` | The run ends at `MaxTurns` |

## Run

```bash
dotnet test
```

Hello world with a real model (needs the environment variable `ANTHROPIC_API_KEY`):

```bash
dotnet run --project src/Harness.Cli -- "Say hello"
```

## Roadmap

| Milestone | Content | Status |
|---|---|---|
| M0 – Foundation | Message model, `AgentLoop` with parallel calls, error handling, permissions, `MaxTurns`, event stream, tests | done |
| M1 – First real provider | `Harness.Providers.Anthropic` with the official C# SDK, streaming, stop reasons `refusal` and `max_tokens`, console client | in progress |
| M2 – Tools and permissions | Schemas from C# types, input validation, file and shell tools in a sandbox, approval in the terminal | planned |
| M3 – Context | Token budget, prompt caching, history compaction | planned |
| M4 – Observability | Record and replay runs as JSONL, OpenTelemetry, small evaluation suite | planned |
| M5 – Multiple agents | Sub-agents as tools, use in the Snapmaker project | planned |

Details: [docs/roadmap.md](docs/roadmap.md).

## History

| Date | Commit (original German message, translated) | Content |
|---|---|---|
| 2026-11-10 | M0: agent loop with tools, permissions, tests and roadmap | Message model, `AgentLoop`, interfaces, 5 tests, CI (12 files, +970 lines) |

## Use

The harness is the basis for the agent in [SnapmakerPhysicalAI](https://github.com/KungFuBrot/SnapmakerPhysicalAI):
machine commands are registered there as tools, and dangerous actions go through the permission policy.
Planned there (phase 5) are tools such as `get_state`, `capture_image`, `plan_drawing`, `simulate_job` and
`execute_job`, the last one only after approval by a human.
