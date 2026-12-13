using AI.Sentinel;
using Microsoft.Agents.AI;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Minos;
using Mnemosyne.NET;
using Mnemosyne.NET.Abstractions;
using Mnemosyne.NET.AgentFramework;
using Mnemosyne.NET.Minos;
using Mnemosyne.NET.PostgreSql;
using Mnemosyne.NET.Sentinel;
using Npgsql;
using ZeroAlloc.Results;

namespace Mnemosyne.NET.AotSmoke;

/// <summary>A capture guard that blocks every capture.</summary>
internal sealed class BlockingGuard : ICaptureGuard
{
    public ValueTask<Result<CaptureVerdict, MnemosyneError>> InspectAsync(ReasonletCapture capture, CancellationToken ct) =>
        ValueTask.FromResult<Result<CaptureVerdict, MnemosyneError>>(CaptureVerdict.Block("aot-guard", "blocks-all"));
}

/// <summary>A store that throws on every call, for a path that must stop before the store.</summary>
internal sealed class UnreachableStore : IReasonletStore
{
    public int Dimensions => 3;

    public ValueTask<Result<ReasonletReceipt, MnemosyneError>> RememberAsync(ReasonletStoreEntry entry, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<ReasonletDefinition, MnemosyneError>> GetAsync(ReasonletScope scope, ReasonletId id, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<ReasonletRunReceipt, MnemosyneError>> AppendExecutionAsync(ReasonletScope scope, ReasonletId id, ReasonletOutcome outcome, ReasonletProvenance provenance, ReasonletEvaluation? evaluation, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<UnitResult<MnemosyneError>> AppendFeedbackAsync(ReasonletScope scope, ExecutionId execution, ReasonletFeedback feedback, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<IReadOnlyList<ReasonletCandidate>, MnemosyneError>> SearchAsync(ReasonletScope scope, ReadOnlyMemory<float> embedding, string? intent, int limit, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<ReasonletErasureResult, MnemosyneError>> EraseAsync(ReasonletErasure erasure, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<ReasonletPruneResult, MnemosyneError>> PruneAsync(ReasonletRetention retention, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<UnitResult<MnemosyneError>> ApproveAsync(ReasonletScope scope, ReasonletId id, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<UnitResult<MnemosyneError>> RejectAsync(ReasonletScope scope, ReasonletId id, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<IReadOnlyList<ReasonletReview>, MnemosyneError>> ListPendingAsync(ReasonletScope scope, int limit, ReasonletId? after, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<IReadOnlyList<ReasonletRecord>, MnemosyneError>> ListSubjectReasonletsAsync(ReasonletScope scope, string subjectId, int limit, ReasonletId? after, CancellationToken ct) => throw new InvalidOperationException();

    public ValueTask<Result<IReadOnlyList<ReasonletExecutionRecord>, MnemosyneError>> ListSubjectExecutionsAsync(ReasonletScope scope, string subjectId, int limit, ExecutionId? after, CancellationToken ct) => throw new InvalidOperationException();
}

/// <summary>An embedding generator that throws, for a path that must stop before the embedding.</summary>
internal sealed class UnreachableEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>An evaluator that judges every run a success with a score of 0.75.</summary>
internal sealed class ApprovingEvaluator : IReasonletEvaluator
{
    public const string Name = "aot-judge";

    public ValueTask<Result<ReasonletEvaluation, MnemosyneError>> EvaluateAsync(ReasonletEvaluationRequest request, CancellationToken ct) =>
        ValueTask.FromResult<Result<ReasonletEvaluation, MnemosyneError>>(new ReasonletEvaluation(true, 0.75, Name));
}

/// <summary>
/// A Minos decision client that answers the judge's Noul with 0.9, as Minos's testing guide describes. It echoes the
/// request's own definition, so the response matches whatever question set asked. The one answer must match the question
/// set's single Noul: a second question makes the response constructor throw, so the smoke fails loudly with exit 34.
/// </summary>
internal sealed class ApprovingDecisionClient : IDecisionClient
{
    public ValueTask<Result<DecisionResponse, DecisionError>> EvaluateAsync(DecisionRequest request, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(Result<DecisionResponse, DecisionError>.Success(
            new DecisionResponse(request.Definition, [QuestionAnswer.Noul(0.9)], model: "aot-fake")));

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>A chat client that replies to every request with a verdict of worked at 0.9 confidence.</summary>
internal sealed class ApprovingChatClient : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, """{"worked":true,"confidence":0.9}""")));

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>An embedding generator that embeds every text as the same 3-dimension vector.</summary>
internal sealed class FixedEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private static readonly float[] Vector = [1f, 0f, 0f];

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(_ => new Embedding<float>(Vector))));

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>An in-memory memory that returns one match for every recall and keeps the last capture it was given.</summary>
internal sealed class RecordingMemory(ReasonletGraph graph) : IReasonletMemory
{
    private int _recalls;
    private int _remembers;

    public ReasonletId MatchId { get; } = ReasonletId.New();

    public int Recalls => Volatile.Read(ref _recalls);

    public int Remembers => Volatile.Read(ref _remembers);

    public ReasonletCapture? Captured { get; private set; }

    public ValueTask<Result<ReasonletReceipt, MnemosyneError>> RememberAsync(ReasonletCapture capture, CancellationToken ct)
    {
        Captured = capture;
        Interlocked.Increment(ref _remembers);
        return ValueTask.FromResult<Result<ReasonletReceipt, MnemosyneError>>(new ReasonletReceipt
        {
            Id = MatchId,
            Version = "1.1",
            Execution = ExecutionId.New(),
            Kind = ReasonletCaptureKind.NewVersion,
            Status = ReasonletStatus.Active,
            Source = ReasonletVerdictSource.Agent,
            Success = true,
        });
    }

    public ValueTask<Result<IReadOnlyList<ReasonletMatch>, MnemosyneError>> RecallAsync(ReasonletQuery query, CancellationToken ct)
    {
        Interlocked.Increment(ref _recalls);
        IReadOnlyList<ReasonletMatch> matches =
        [
            new ReasonletMatch
            {
                Reasonlet = new ReasonletDefinition
                {
                    Id = MatchId,
                    Scope = query.Scope,
                    Name = "refund-order",
                    Intent = "refund an order",
                    Version = "1.0",
                    Graph = graph,
                    Provenance = new ReasonletProvenance { Source = "aot-smoke" },
                    Status = ReasonletStatus.Active,
                    CreatedAt = DateTimeOffset.UnixEpoch,
                },
                Score = new ReasonletScore(0.9, 0.8, 1, 0.9),
                Evidence = new ReasonletEvidence { Runs = 3, JudgedRuns = 0, UsesParentPrior = false },
                LineageId = MatchId,
            },
        ];
        return ValueTask.FromResult<Result<IReadOnlyList<ReasonletMatch>, MnemosyneError>>(Result<IReadOnlyList<ReasonletMatch>, MnemosyneError>.Success(matches));
    }

    public ValueTask<Result<ReasonletRunReceipt, MnemosyneError>> RecordExecutionAsync(ReasonletRun run, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<UnitResult<MnemosyneError>> RecordFeedbackAsync(ReasonletScope scope, ExecutionId execution, ReasonletFeedback feedback, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<Result<ReasonletErasureResult, MnemosyneError>> EraseAsync(ReasonletErasure erasure, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<UnitResult<MnemosyneError>> ApproveAsync(ReasonletScope scope, ReasonletId id, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<UnitResult<MnemosyneError>> RejectAsync(ReasonletScope scope, ReasonletId id, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<Result<IReadOnlyList<ReasonletReview>, MnemosyneError>> ListPendingAsync(ReasonletScope scope, int limit, ReasonletId? after, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<Result<IReadOnlyList<ReasonletRecord>, MnemosyneError>> ListSubjectReasonletsAsync(ReasonletScope scope, string subjectId, int limit, ReasonletId? after, CancellationToken ct) => throw new NotSupportedException();

    public ValueTask<Result<IReadOnlyList<ReasonletExecutionRecord>, MnemosyneError>> ListSubjectExecutionsAsync(ReasonletScope scope, string subjectId, int limit, ExecutionId? after, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>A tool written by hand, so that nothing goes through reflection under native AOT.</summary>
internal sealed class EchoTool : AIFunction
{
    private static readonly System.Text.Json.JsonElement Schema =
        System.Text.Json.JsonElement.Parse("""{"type":"object","properties":{},"additionalProperties":false}""");

    public override string Name => "echo";

    public override string Description => "Returns a fixed text.";

    public override System.Text.Json.JsonElement JsonSchema => Schema;

    protected override ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken) =>
        ValueTask.FromResult<object?>("echoed");
}

/// <summary>
/// A chat client that first calls find_procedure and echo together, then answers once it sees their results. It records
/// whether the find_procedure result it was handed is a JSON array.
/// </summary>
internal sealed class ScriptedToolClient : IChatClient
{
    public bool FindProcedureReturnedArray { get; private set; }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var results = messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>().ToArray();
        if (results.Length == 0)
        {
            return Task.FromResult(new ChatResponse(new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent("c1", ReasonletTools.FindProcedureName, new Dictionary<string, object?>(StringComparer.Ordinal) { ["question"] = "refund an order" }),
                    new FunctionCallContent("c2", "echo", new Dictionary<string, object?>(StringComparer.Ordinal)),
                ])));
        }

        var lookup = results.FirstOrDefault(result => string.Equals(result.CallId, "c1", StringComparison.Ordinal));
        FindProcedureReturnedArray = lookup?.Result is System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.Array };
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Done.")) { ResponseId = "aot-run" });
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>
/// A chat client under a <c>ChatClientAgent</c>: it calls find_procedure and echo together, then answers once it sees their
/// results. It records whether any request carried instructions.
/// </summary>
internal sealed class AgentStubClient : IChatClient
{
    private readonly HashSet<string> _runsWithSuggestion = [with(global::System.StringComparer.Ordinal)];
    private readonly Lock _gate = new();

    /// <summary>Gets how many distinct runs, told apart by their user question, had the suggestion in Instructions.</summary>
    public int RunsWithSuggestion
    {
        get
        {
            lock (_gate)
            {
                return _runsWithSuggestion.Count;
            }
        }
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(options?.Instructions) && options.Instructions.Contains("refund-order", StringComparison.Ordinal))
        {
            var question = messages.LastOrDefault(message => message.Role == ChatRole.User)?.Text ?? string.Empty;
            lock (_gate)
            {
                _runsWithSuggestion.Add(question);
            }
        }

        var answered = messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>().Any();
        if (!answered)
        {
            return Task.FromResult(new ChatResponse(new ChatMessage(
                ChatRole.Assistant,
                [
                    new FunctionCallContent("c1", ReasonletTools.FindProcedureName, new Dictionary<string, object?>(StringComparer.Ordinal) { ["question"] = "refund an order" }),
                    new FunctionCallContent("c2", "echo", new Dictionary<string, object?>(StringComparer.Ordinal)),
                ])));
        }

        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Done.")));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

/// <summary>
/// Listens to the Mnemosyne activities and metrics while the PostgreSQL smoke runs, so the instrumentation executes
/// under native AOT. Only names, verdict sources and a count of measurements are kept.
/// </summary>
internal sealed class SmokeTelemetry : IDisposable
{
    private static readonly string[] ExpectedActivities =
        ["mnemosyne.migrate", "mnemosyne.remember", "mnemosyne.search", "mnemosyne.erase", "mnemosyne.prune"];

    private static readonly string[] ExpectedSources =
        ["mnemosyne.execution.append=evaluator", "mnemosyne.feedback.append=feedback"];

    private readonly System.Collections.Concurrent.ConcurrentBag<string> _activityNames = [];
    private readonly System.Collections.Concurrent.ConcurrentBag<string> _verdictSources = [];
    private readonly ActivityListener _activityListener;
    private readonly MeterListener _meterListener;
    private int _measurements;

    public SmokeTelemetry()
    {
        _activityListener = new ActivityListener
        {
            ShouldListenTo = source => string.Equals(source.Name, MnemosyneTelemetry.ActivitySourceName, StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                _activityNames.Add(activity.OperationName);
                if (activity.GetTagItem("mnemosyne.verdict_source") is string source)
                {
                    _verdictSources.Add($"{activity.OperationName}={source}");
                }
            },
        };
        ActivitySource.AddActivityListener(_activityListener);
        _meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (string.Equals(instrument.Meter.Name, MnemosyneTelemetry.MeterName, StringComparison.Ordinal))
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        _meterListener.SetMeasurementEventCallback<long>((_, _, _, _) => Interlocked.Increment(ref _measurements));
        _meterListener.SetMeasurementEventCallback<double>((_, _, _, _) => Interlocked.Increment(ref _measurements));
        _meterListener.Start();
    }

    /// <summary>Checks what the smoke emitted, and returns 0 or the exit code of the first thing missing.</summary>
    public int Check()
    {
        // Every operation stopped an activity, and the prune and erase among them: check the names, not just a count.
        var missing = ExpectedActivities.Where(name => !_activityNames.Contains(name, StringComparer.Ordinal)).ToArray();
        if (missing.Length > 0)
        {
            Console.Error.WriteLine($"No activity was captured for: {string.Join(", ", missing)}");
            return 21;
        }

        if (!_activityNames.Contains("mnemosyne.recall", StringComparer.Ordinal))
        {
            Console.Error.WriteLine("No activity was captured for: mnemosyne.recall");
            return 27;
        }

        if (!_activityNames.Contains("mnemosyne.evaluate", StringComparer.Ordinal))
        {
            Console.Error.WriteLine("No activity was captured for: mnemosyne.evaluate");
            return 32;
        }

        // The judged run and the human verdict on it, as the store tagged them.
        var missingSources = ExpectedSources.Where(source => !_verdictSources.Contains(source, StringComparer.Ordinal)).ToArray();
        if (missingSources.Length > 0)
        {
            Console.Error.WriteLine($"No verdict source tag was captured for: {string.Join(", ", missingSources)}");
            return 33;
        }

        var measurements = Volatile.Read(ref _measurements);
        if (measurements == 0)
        {
            Console.Error.WriteLine("No metric measurement was captured.");
            return 22;
        }

        Console.WriteLine($"PostgreSQL smoke passed ({_activityNames.Count} activities, {measurements} measurements captured).");
        return 0;
    }

    public void Dispose()
    {
        _meterListener.Dispose();
        _activityListener.Dispose();
    }
}
