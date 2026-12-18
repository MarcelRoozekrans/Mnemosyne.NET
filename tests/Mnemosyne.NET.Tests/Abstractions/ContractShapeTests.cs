using System.Reflection;
using System.Xml.Linq;
using Mnemosyne.NET.Abstractions;
using Mnemosyne.NET.Abstractions.Validation;
using Xunit;
using ZeroAlloc.Results;

namespace Mnemosyne.NET.Tests.Abstractions;

public class ContractShapeTests
{
    private static readonly string?[] AbstractionsFriends =
    [
        "Mnemosyne.NET.Tests",
        "Mnemosyne.NET",
        "Mnemosyne.NET.PostgreSql",
        "Mnemosyne.NET.Minos",
        "Mnemosyne.NET.Sentinel",
        "Mnemosyne.NET.AgentFramework",
    ];

    private static readonly string?[] AbstractionsPackages = ["ZeroAlloc.Results"];

    private static readonly Type[] Contracts =
    [
        typeof(IReasonletMemory),
        typeof(IReasonletStore),
        typeof(IReasonletSelector),
        typeof(IIntentExtractor),
        typeof(IReasonletEvaluator),
    ];

    [Fact]
    public void EveryAsyncMemberFollowsTheHouseStyle()
    {
        foreach (var contract in Contracts)
        {
            // Property accessors are checked by TheStoreExposesItsDimensionsReadOnly.
            var methods = Array.FindAll(contract.GetMethods(), m => !m.IsSpecialName);
            Assert.NotEmpty(methods);
            foreach (var m in methods)
            {
                var label = contract.Name + "." + m.Name;
                Assert.True(m.Name.EndsWith("Async", StringComparison.Ordinal), label + " must end with Async");

                var rt = m.ReturnType;
                Assert.True(rt.IsGenericType && rt.GetGenericTypeDefinition() == typeof(ValueTask<>), label + " must return ValueTask<>");
                var inner = rt.GetGenericArguments()[0];
                Assert.True(inner.IsGenericType, label + " must wrap a ZeroAlloc result");
                var def = inner.GetGenericTypeDefinition();
                var args = inner.GetGenericArguments();
                if (def == typeof(Result<,>))
                {
                    Assert.Equal(typeof(MnemosyneError), args[1]);
                }
                else
                {
                    Assert.Equal(typeof(UnitResult<>), def);
                    Assert.Equal(typeof(MnemosyneError), args[0]);
                }

                var parameters = m.GetParameters();
                Assert.True(parameters.Length > 0, label + " must take a CancellationToken ct");
                var last = parameters[^1];
                Assert.True(last.ParameterType == typeof(CancellationToken), label + " last parameter must be a CancellationToken");
                Assert.True(string.Equals(last.Name, "ct", StringComparison.Ordinal), label + " last parameter must be named ct");
                Assert.False(last.HasDefaultValue, label + " ct must have no default");
            }
        }
    }

    [Theory]
    [InlineData(typeof(ReasonletCapture))]
    [InlineData(typeof(ReasonletNode))]
    [InlineData(typeof(ReasonletEdge))]
    [InlineData(typeof(ReasonletGraph))]
    [InlineData(typeof(ReasonletDefinition))]
    [InlineData(typeof(ReasonletProvenance))]
    [InlineData(typeof(ReasonletQuery))]
    [InlineData(typeof(ReasonletErasureResult))]
    [InlineData(typeof(ReasonletRetention))]
    [InlineData(typeof(ReasonletPruneResult))]
    [InlineData(typeof(ReasonletRun))]
    [InlineData(typeof(ReasonletEvaluationRequest))]
    public void GrowableRecordsAreInitOnly(Type record)
    {
        var constructors = record.GetConstructors();
        Assert.Single(constructors);
        Assert.Empty(constructors[0].GetParameters());
    }

    [Fact]
    public void TheStoreExposesItsDimensionsReadOnly()
    {
        var properties = typeof(IReasonletStore).GetProperties();
        var dimensions = Assert.Single(properties);
        Assert.Equal("Dimensions", dimensions.Name);
        Assert.Equal(typeof(int), dimensions.PropertyType);
        Assert.True(dimensions.CanRead);
        Assert.False(dimensions.CanWrite);
        foreach (var contract in Contracts.Where(c => c != typeof(IReasonletStore)))
        {
            Assert.Empty(contract.GetProperties());
        }
    }

    private static string[] Signature(MethodInfo method) =>
        [.. method.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)];

    [Fact]
    public void RecordExecutionTakesOneRun()
    {
        var method = typeof(IReasonletMemory).GetMethod("RecordExecutionAsync")!;
        Assert.Equal(["ReasonletRun run", "CancellationToken ct"], Signature(method));
        Assert.Equal(typeof(ValueTask<Result<ReasonletRunReceipt, MnemosyneError>>), method.ReturnType);
    }

    [Fact]
    public void TheRunReceiptHasInitOnlyExecutionSourceAndSuccess()
    {
        Assert.False(typeof(ReasonletRunReceipt).IsValueType);
        Assert.Equal(
            ["ExecutionId Execution", "ReasonletVerdictSource Source", "Boolean Success"],
            InitShape(typeof(ReasonletRunReceipt)));
    }

    [Fact]
    public void TheReceiptHasInitOnlyMembersEndingWithTheVerdictOfItsRun()
    {
        Assert.Equal(
            [
                "ReasonletId Id",
                "String Version",
                "ExecutionId Execution",
                "ReasonletCaptureKind Kind",
                "ReasonletStatus Status",
                "ReasonletVerdictSource Source",
                "Boolean Success",
            ],
            InitShape(typeof(ReasonletReceipt)));
    }

    [Fact]
    public void AppendExecutionTakesTheEvaluationLast()
    {
        var method = typeof(IReasonletStore).GetMethod("AppendExecutionAsync")!;
        Assert.Equal(
            [
                "ReasonletScope scope",
                "ReasonletId id",
                "ReasonletOutcome outcome",
                "ReasonletProvenance provenance",
                "Nullable`1 evaluation",
                "CancellationToken ct",
            ],
            Signature(method));
        Assert.Equal(typeof(ReasonletEvaluation?), method.GetParameters()[4].ParameterType);
        Assert.Equal(typeof(ValueTask<Result<ReasonletRunReceipt, MnemosyneError>>), method.ReturnType);
    }

    private static string[] PositionalShape(Type record) =>
        [.. record.GetConstructors().Single(c => c.GetParameters().Length > 1).GetParameters().Select(p => p.ParameterType.Name + " " + p.Name)];

    private static string[] InitShape(Type record, params string[] optional)
    {
        Assert.DoesNotContain(record.GetConstructors(), c => c.GetParameters().Length > 0);
        var properties = record.GetProperties().Where(p => p.DeclaringType == record && !string.Equals(p.Name, "EqualityContract", StringComparison.Ordinal)).ToArray();
        Assert.All(properties, p => Assert.Contains(p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers(), m => string.Equals(m.Name, "IsExternalInit", StringComparison.Ordinal)));
        Assert.All(properties, p => Assert.Equal(!Enumerable.Contains(optional, p.Name, StringComparer.Ordinal), p.IsDefined(typeof(System.Runtime.CompilerServices.RequiredMemberAttribute), true)));
        return [.. properties.Select(p => p.PropertyType.Name + " " + p.Name)];
    }

    [Fact]
    public void TheMatchCarriesTheEvidenceBehindItsScore()
    {
        Assert.False(typeof(ReasonletMatch).IsValueType);
        Assert.Equal(
            ["ReasonletDefinition Reasonlet", "ReasonletScore Score", "ReasonletEvidence Evidence", "ReasonletId LineageId"],
            InitShape(typeof(ReasonletMatch)));
    }

    [Fact]
    public void TheEvidenceIsAnInitOnlyValue()
    {
        Assert.True(typeof(ReasonletEvidence).IsValueType);
        Assert.True(typeof(ReasonletEvidence).IsPublic);
        Assert.Equal("Mnemosyne.NET.Abstractions", typeof(ReasonletEvidence).Namespace);
        Assert.Equal(["Int32 Runs", "Int32 JudgedRuns", "Boolean UsesParentPrior"], InitShape(typeof(ReasonletEvidence)));
    }

    [Fact]
    public void TheMetricsEndWithOptionalJudgedCounters()
    {
        Assert.True(typeof(ReasonletMetrics).IsValueType);
        Assert.Equal(
            ["Int32 Runs", "Int32 Successes", "Nullable`1 LastSuccessAt", "DateTimeOffset LastExecutedAt", "Int32 JudgedRuns", "Int32 JudgedSuccesses"],
            PositionalShape(typeof(ReasonletMetrics)));
        var parameters = typeof(ReasonletMetrics).GetConstructors().Single(c => c.GetParameters().Length > 1).GetParameters();
        foreach (var judged in parameters[^2..])
        {
            Assert.True(judged.HasDefaultValue);
            Assert.Equal(0, Assert.IsType<int>(judged.DefaultValue));
        }
    }

    [Fact]
    public void AppendFeedbackKeepsItsSignature() =>
        Assert.Equal(
            ["ReasonletScope scope", "ExecutionId execution", "ReasonletFeedback feedback", "CancellationToken ct"],
            Signature(typeof(IReasonletStore).GetMethod("AppendFeedbackAsync")!));

    [Fact]
    public void TheEvaluatorJudgesOneRequest()
    {
        var method = Assert.Single(typeof(IReasonletEvaluator).GetMethods());
        Assert.Equal("EvaluateAsync", method.Name);
        Assert.Equal(["ReasonletEvaluationRequest request", "CancellationToken ct"], Signature(method));
        Assert.Equal(typeof(ValueTask<Result<ReasonletEvaluation, MnemosyneError>>), method.ReturnType);
        Assert.True(typeof(IReasonletEvaluator).IsPublic);
        Assert.Equal("Mnemosyne.NET.Abstractions", typeof(IReasonletEvaluator).Namespace);
    }

    [Fact]
    public void TheEvaluationRequestCarriesTheRunAndItsProcedure()
    {
        var properties = typeof(ReasonletEvaluationRequest).GetProperties()
            .Select(p => p.PropertyType.Name + " " + p.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            ["ReasonletGraph Graph", "ReasonletOutcome Outcome", "String Answer", "String Intent", "String Name", "String Question"],
            properties);
    }

    [Fact]
    public void TheEvaluationIsAPositionalValue()
    {
        Assert.True(typeof(ReasonletEvaluation).IsValueType);
        var constructor = Assert.Single(typeof(ReasonletEvaluation).GetConstructors(), c => c.GetParameters().Length > 0);
        Assert.Equal(["Boolean Success", "Double Score", "String Evaluator"], constructor.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name), StringComparer.Ordinal);
    }

    [Fact]
    public void TheRunCarriesAnOptionalQuestionAndAnswer()
    {
        var properties = typeof(ReasonletRun).GetProperties()
            .Select(p => p.PropertyType.Name + " " + p.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            [
                "ReasonletId Id",
                "ReasonletOutcome Outcome",
                "ReasonletProvenance Provenance",
                "ReasonletScope Scope",
                "String Answer",
                "String Question",
            ],
            properties);
        var run = new ReasonletRun { Scope = new ReasonletScope("s"), Id = ReasonletId.New(), Outcome = default, Provenance = TestData.Provenance() };
        Assert.Null(run.Question);
        Assert.Null(run.Answer);
    }

    [Fact]
    public void FeedbackTakesAnOptionalWorkedVerdictLast()
    {
        var parameters = Assert.Single(typeof(ReasonletFeedback).GetConstructors(), c => c.GetParameters().Length > 0).GetParameters();
        var worked = parameters[^1];
        Assert.Equal(4, parameters.Length);
        Assert.Equal("Worked", worked.Name);
        Assert.Equal(typeof(bool?), worked.ParameterType);
        Assert.True(worked.HasDefaultValue);
        Assert.Null(worked.DefaultValue);
    }

    [Fact]
    public void TheStoreEntryHasInitOnlyMembersWithAnOptionalEvaluationThenReviewRequiredLast()
    {
        Assert.Equal(
            [
                "ReasonletCapture Capture",
                "String Intent",
                "String Name",
                "ReadOnlyMemory`1 Embedding",
                "Nullable`1 Evaluation",
                "Boolean ReviewRequired",
            ],
            InitShape(typeof(ReasonletStoreEntry), "Evaluation", "ReviewRequired"));
    }

    [Fact]
    public void TheReviewHasInitOnlyDefinitionAndMetrics() =>
        Assert.Equal(["ReasonletDefinition Definition", "ReasonletMetrics Metrics"], InitShape(typeof(ReasonletReview)));

    [Fact]
    public void ReasonletQueryHasNoProvenance() =>
        Assert.Null(typeof(ReasonletQuery).GetProperty("Provenance"));

    [Theory]
    [InlineData(typeof(IReasonletMemory))]
    [InlineData(typeof(IReasonletStore))]
    public void EraseAsyncReturnsAnErasureResult(Type contract) =>
        Assert.Equal(
            typeof(ValueTask<Result<ReasonletErasureResult, MnemosyneError>>),
            contract.GetMethod("EraseAsync")!.ReturnType);

    [Fact]
    public void ErasureResult_CarriesCounts()
    {
        var result = new ReasonletErasureResult { Reasonlets = 2, Executions = 5 };
        Assert.Equal(2, result.Reasonlets);
        Assert.Equal(5, result.Executions);

        // Init-only so later phases can add members; a with-expression copies the rest.
        var copy = result with { Executions = 6 };
        Assert.Equal(2, copy.Reasonlets);
        Assert.Equal(6, copy.Executions);
    }

    [Fact]
    public void PruneAsyncReturnsAPruneResult() =>
        Assert.Equal(
            typeof(ValueTask<Result<ReasonletPruneResult, MnemosyneError>>),
            typeof(IReasonletStore).GetMethod("PruneAsync")!.ReturnType);

    [Fact]
    public void PruneResult_CarriesCounts()
    {
        var result = new ReasonletPruneResult { Reasonlets = 2, Executions = 5 };
        Assert.Equal(2, result.Reasonlets);
        Assert.Equal(5, result.Executions);

        var copy = result with { Executions = 6 };
        Assert.Equal(2, copy.Reasonlets);
        Assert.Equal(6, copy.Executions);
    }

    [Fact]
    public void CheckHoldsOnlyTheHelpersTheOtherPackagesUse()
    {
        var members = typeof(Check).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(m => m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name)) + ")")
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            [
                "All(ReadOnlySpan`1)",
                "Fail(String, String)",
                "MaxLength(String, Int32, String)",
                "Nested(UnitResult`1, String)",
                "NotBlank(String, String)",
                "NotDefault(ExecutionId, String)",
                "NotDefault(ReasonletId, String)",
                "NotNull(Object, String)",
                "Range(Int32, Int32, Int32, String)",
                "UnitInterval(Double, String)",
                "ValidUtf16(String, String)",
            ],
            members);
        Assert.False(typeof(Check).IsPublic);
        Assert.False(typeof(EvaluationLimits).IsPublic);
        Assert.False(typeof(ReasonletGraphLimits).IsPublic);
    }

    [Fact]
    public void OnlyTheTestProjectAndTheSiblingPackagesSeeAbstractionsInternals()
    {
        var csproj = Path.Combine(RepoConventionsTests.RepoRoot(), "src", "Mnemosyne.NET.Abstractions", "Mnemosyne.NET.Abstractions.csproj");
        var friends = XDocument.Load(csproj).Descendants("InternalsVisibleTo")
            .Select(e => e.Attribute("Include")?.Value)
            .ToArray();
        Assert.Equal(AbstractionsFriends, friends);
    }

    [Fact]
    public void AbstractionsReferencesOnlyZeroAllocResults()
    {
        var csproj = Path.Combine(RepoConventionsTests.RepoRoot(), "src", "Mnemosyne.NET.Abstractions", "Mnemosyne.NET.Abstractions.csproj");
        var packages = XDocument.Load(csproj).Descendants("PackageReference")
            .Select(e => e.Attribute("Include")?.Value)
            .ToArray();
        Assert.Equal(AbstractionsPackages, packages);
    }
}
