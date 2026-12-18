using Mnemosyne.NET.Abstractions;
using Npgsql;
using Xunit;

namespace Mnemosyne.NET.PostgreSql.Tests;

public sealed class EraseTests(PgVectorFixture fixture) : IClassFixture<PgVectorFixture>
{
    private const string SubjectA = "subject-a";
    private const string SubjectB = "subject-b";

    private static readonly ReasonletOutcome Outcome = new(true, TimeSpan.FromMilliseconds(10), 0.5);
    private static readonly ReasonletFeedback Feedback = new(0.5, 0.5, 0.5);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ErasingAScopeRemovesEverythingInItCountsExactlyAndLeavesOtherScopesAlone()
    {
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var root = await RememberAsync(store, scope, "root", SubjectA);
        var child = await RememberAsync(store, scope, "child", SubjectB, root.Id);
        var other = await RememberAsync(store, scope, "other", SubjectB);
        var run = await AppendAsync(store, scope, root.Id, SubjectB);
        await AppendAsync(store, scope, other.Id, null);
        Assert.True((await store.AppendFeedbackAsync(scope, run, Feedback, Ct)).IsSuccess);
        Assert.True((await store.AppendFeedbackAsync(scope, child.Execution, Feedback, Ct)).IsSuccess);

        var otherScope = PgVectorFixture.NewScope();
        var kept = await RememberAsync(store, otherScope, "kept", SubjectA);
        await RememberAsync(store, otherScope, "kept-child", SubjectA, kept.Id);
        Assert.True((await store.AppendFeedbackAsync(otherScope, kept.Execution, Feedback, Ct)).IsSuccess);

        var result = await store.EraseAsync(new ReasonletErasure(scope, null), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((3, 5), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal((0L, 0L, 0L), await CountsAsync(scope));
        Assert.Equal((2L, 2L, 1L), await CountsAsync(otherScope));
    }

    [Fact]
    public async Task ErasingASubjectKeepsOtherSubjectsReasonletsAndRemovesRunsThatFollowTheirProcedure()
    {
        // R is A's root, C is B's child of R, and K is B's own root.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var r = await RememberAsync(store, scope, "r", SubjectA);
        var c = await RememberAsync(store, scope, "c", SubjectB, r.Id);
        var k = await RememberAsync(store, scope, "k", SubjectB);

        // Removed: B's run of A's R goes with R, and A's runs of B's kept C and K go because they are A's.
        var bOnR = await AppendAsync(store, scope, r.Id, SubjectB);
        var aOnC = await AppendAsync(store, scope, c.Id, SubjectA);
        await AppendAsync(store, scope, k.Id, SubjectA);
        Assert.True((await store.AppendFeedbackAsync(scope, bOnR, Feedback, Ct)).IsSuccess);
        Assert.True((await store.AppendFeedbackAsync(scope, aOnC, Feedback, Ct)).IsSuccess);

        // Kept: B's own runs of C and K, an anonymous run of K, and their feedback.
        var bOnK = await AppendAsync(store, scope, k.Id, SubjectB);
        var anonymousOnK = await AppendAsync(store, scope, k.Id, null);
        Assert.True((await store.AppendFeedbackAsync(scope, c.Execution, Feedback, Ct)).IsSuccess);

        // Another scope's data of subject A is untouched.
        var otherScope = PgVectorFixture.NewScope();
        var elsewhere = await RememberAsync(store, otherScope, "elsewhere", SubjectA);
        await AppendAsync(store, otherScope, elsewhere.Id, SubjectA);

        var result = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((1, 4), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal([c.Id.Value, k.Id.Value], await IdsAsync("SELECT id FROM mnemosyne.reasonlets WHERE scope = $1 ORDER BY created_at", scope.Value));
        Assert.Null(await ParentOfAsync(c.Id));
        Assert.Equal(
            new[] { c.Execution.Value, k.Execution.Value, bOnK.Value, anonymousOnK.Value }.Order(),
            (await IdsAsync("SELECT id FROM mnemosyne.reasonlet_executions WHERE scope = $1", scope.Value)).Order());
        Assert.Equal(
            [c.Execution.Value],
            await IdsAsync("SELECT execution_id FROM mnemosyne.reasonlet_feedback WHERE scope = $1", scope.Value));
        Assert.Equal((1L, 2L, 0L), await CountsAsync(otherScope));
    }

    [Fact]
    public async Task AnOrphanedSubtreeNumbersItsNextVersionWithinItsOwnLineage()
    {
        // R (A) 1.0 <- C (B) 1.1 <- G (B) 1.2, and R <- X (B) 1.3. Erasing A cuts R out, so C and X each top a
        // lineage of their own: C's holds 1.1 and 1.2, so its next child is 1.3; X's holds 1.3, so its next is 1.4.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var r = await RememberAsync(store, scope, "r", SubjectA);
        var c = await RememberAsync(store, scope, "c", SubjectB, r.Id);
        var g = await RememberAsync(store, scope, "g", SubjectB, c.Id);
        var x = await RememberAsync(store, scope, "x", SubjectB, r.Id);
        Assert.Equal(["1.1", "1.2", "1.3"], new[] { c.Version, g.Version, x.Version });

        Assert.True((await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct)).IsSuccess);
        var underG = await RememberAsync(store, scope, "under-g", SubjectB, g.Id);
        var underX = await RememberAsync(store, scope, "under-x", SubjectB, x.Id);

        Assert.Equal((ReasonletCaptureKind.NewVersion, "1.3"), (underG.Kind, underG.Version));
        Assert.Equal((ReasonletCaptureKind.NewVersion, "1.4"), (underX.Kind, underX.Version));
        Assert.Null(await ParentOfAsync(c.Id));
        Assert.Null(await ParentOfAsync(x.Id));
        Assert.Equal(c.Id.Value, await ParentOfAsync(g.Id));
    }

    [Fact]
    public async Task ASubjectWithNothingToEraseRemovesNothing()
    {
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var root = await RememberAsync(store, scope, "root", SubjectB);
        await RememberAsync(store, scope, "child", SubjectB, root.Id);

        var result = await store.EraseAsync(new ReasonletErasure(scope, "nobody"), Ct);

        Assert.Equal((0, 0), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal((2L, 2L, 0L), await CountsAsync(scope));
    }

    [Fact]
    public async Task AnEmptyScopeErasesNothing()
    {
        var store = await MigratedStoreAsync();

        var result = await store.EraseAsync(new ReasonletErasure(PgVectorFixture.NewScope(), null), Ct);

        Assert.Equal((0, 0), (result.Value.Reasonlets, result.Value.Executions));
    }

    [Theory]
    [MemberData(nameof(InvalidErasures))]
    public async Task AnInvalidErasureIsAValidationError(string? scope, string? subject, string message)
    {
        var store = await MigratedStoreAsync();

        var result = await store.EraseAsync(new ReasonletErasure(scope is null ? default : new ReasonletScope(scope), subject), Ct);

        Assert.Equal(MnemosyneErrorCode.Validation, result.Error.Code);
        Assert.Equal(message, result.Error.Message);
    }

    public static TheoryData<string?, string?, string> InvalidErasures() => new()
    {
        { null, null, "Scope.Value: must not be blank" },
        { " ", null, "Scope.Value: must not be blank" },
        { "scope", " ", "SubjectId: must not be blank" },
    };

    [Fact]
    public async Task ANullErasureThrows()
    {
        var store = await MigratedStoreAsync();

        await Assert.ThrowsAsync<ArgumentNullException>(async () => await store.EraseAsync(null!, Ct));
    }

    [Fact]
    public async Task AStoreThatIsNotMigratedIsUnavailable()
    {
        var store = new ReasonletPostgreSqlStore(await fixture.CreateEmptyDatabaseAsync(), new MnemosynePostgreSqlOptions { Dimensions = 3 });

        var result = await store.EraseAsync(new ReasonletErasure(PgVectorFixture.NewScope(), null), Ct);

        Assert.Equal(MnemosyneErrorCode.Unavailable, result.Error.Code);
    }

    [Fact]
    public async Task CancellationThrows()
    {
        var store = await MigratedStoreAsync();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await store.EraseAsync(new ReasonletErasure(PgVectorFixture.NewScope(), null), cancelled.Token));
    }

    [Fact]
    public async Task TheEraseLocksDescendantsFirstSoARememberHoldingAChildIsNotDeadlocked()
    {
        // A remember of a grandchild under C holds C and then asks for R, as the path locks go bottom-up. The erase
        // locks C before R, so it waits behind the remember instead of taking R and closing a deadlock.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var r = await RememberAsync(store, scope, "r", SubjectA);
        var c = await RememberAsync(store, scope, "c", SubjectA, r.Id);

        await using var remember = await fixture.DataSource.OpenConnectionAsync(Ct);
        await using var transaction = await remember.BeginTransactionAsync(Ct);
        await RunAsync(remember, $"SELECT id FROM mnemosyne.reasonlets WHERE id = '{c.Id.Value}' FOR UPDATE");

        var erase = store.EraseAsync(new ReasonletErasure(scope, null), Ct).AsTask();
        await WaitForLockWaitAsync(remember);
        await RunAsync(remember, $"SELECT id FROM mnemosyne.reasonlets WHERE id = '{r.Id.Value}' FOR KEY SHARE");
        await transaction.CommitAsync(Ct);
        var result = await erase;

        Assert.Equal((2, 2), (result.Value.Reasonlets, result.Value.Executions));
    }

    [Fact]
    public async Task AReasonletTheSubjectRemembersWhileTheEraseWaitsSurvivesWithItsExecution()
    {
        // The erase takes its set of A's Reasonlets, then waits for C. A remembers N meanwhile. N is not in the set,
        // so it survives, and so must its first execution: it is A's, but on A's own Reasonlet, which was kept.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var r = await RememberAsync(store, scope, "r", SubjectA);
        var c = await RememberAsync(store, scope, "c", SubjectB, r.Id);

        await using var holder = await fixture.DataSource.OpenConnectionAsync(Ct);
        await using var transaction = await holder.BeginTransactionAsync(Ct);
        await RunAsync(holder, $"SELECT id FROM mnemosyne.reasonlets WHERE id = '{c.Id.Value}' FOR UPDATE");

        var erase = store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct).AsTask();
        await WaitForLockWaitAsync(holder);
        var n = await RememberAsync(store, scope, "n", SubjectA);
        await transaction.CommitAsync(Ct);
        var result = await erase;

        Assert.Equal((1, 1), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal([n.Execution.Value], await IdsAsync("SELECT id FROM mnemosyne.reasonlet_executions WHERE reasonlet_id = $1", n.Id.Value));
        Assert.Null(await ParentOfAsync(c.Id));
    }

    [Fact]
    public async Task AnEraseThatWaitsForAConcurrentAppendKeepsItsCount()
    {
        // K is B's and A ran it, so erasing A subtracts A's run from K. Another transaction appends to K as the store
        // does, inserting B's execution and incrementing K's metrics row, and holds it open. The erase waits for the
        // row; once the append commits, the subtraction must start from the incremented counts, not overwrite them.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var k = await RememberAsync(store, scope, "k", SubjectB);
        await AppendAsync(store, scope, k.Id, SubjectA);

        await using var append = await fixture.DataSource.OpenConnectionAsync(Ct);
        await using var transaction = await append.BeginTransactionAsync(Ct);
        await RunAsync(
            append,
            "INSERT INTO mnemosyne.reasonlet_executions (id, reasonlet_id, scope, executed_at, agent_success, success, duration_ticks, source, subject_id) "
            + $"VALUES (gen_random_uuid(), '{k.Id.Value}', '{scope.Value}', now(), true, true, 0, 'test', '{SubjectB}')");
        await RunAsync(append, $"UPDATE mnemosyne.reasonlet_metrics SET runs = runs + 1, successes = successes + 1 WHERE reasonlet_id = '{k.Id.Value}'");

        var erase = store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct).AsTask();
        await WaitForLockWaitAsync(append);
        await transaction.CommitAsync(Ct);
        var result = await erase;

        Assert.Equal((0, 1), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal(2, await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT runs FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", k.Id.Value));
        Assert.Equal(2, await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT successes FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", k.Id.Value));
    }

    [Fact]
    public async Task ErasingASubjectSubtractsItsRunsFromKeptCounters()
    {
        // K is B's, with two runs by A and one by B besides its remember. The extra five stand for runs that a prune
        // removed: the counters still hold them, so a recount from the executions left would lose them.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var k = await RememberAsync(store, scope, "k", SubjectB);
        await AppendAsync(store, scope, k.Id, SubjectA);
        await AppendAsync(store, scope, k.Id, SubjectA);
        await AppendAsync(store, scope, k.Id, SubjectB);
        await Entries.ExecuteAsync(
            fixture.DataSource, "UPDATE mnemosyne.reasonlet_metrics SET runs = runs + 5, successes = successes + 5 WHERE reasonlet_id = $1", k.Id.Value);
        var before = await MetricsAsync(k.Id);

        var result = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct);

        Assert.Equal((0, 2), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal((before.Runs - 2, before.Successes - 2), await MetricsAsync(k.Id));
    }

    [Fact]
    public async Task ErasingASubjectSubtractsExactlyItsJudgedRunsFromKeptCounters()
    {
        // K is B's. A ran it three times: an agent-only success, a success the judge failed, and a failure a human
        // said worked. B judged a run of its own. The erase removes one agent-only and two judged runs, one of them a
        // judged success, and leaves B's judged success counted.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var k = await RememberAsync(store, scope, "k", SubjectB);
        await AppendAsync(store, scope, k.Id, SubjectA);
        await AppendJudgedAsync(store, scope, k.Id, SubjectA, agent: true, judged: false);
        var raised = await AppendAsync(store, scope, k.Id, SubjectA, new ReasonletOutcome(false, TimeSpan.Zero, null));
        Assert.True((await store.AppendFeedbackAsync(scope, raised, new ReasonletFeedback(0.5, 0.5, 0.5, true), Ct)).IsSuccess);
        await AppendJudgedAsync(store, scope, k.Id, SubjectB, agent: false, judged: true);
        Assert.Equal((5, 4, 3, 2), await AllCountersAsync(k.Id));

        var result = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct);

        Assert.Equal((0, 3), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal((2, 2, 1, 1), await AllCountersAsync(k.Id));
        await AssertMetricsMatchTheExecutionsAsync(scope);
    }

    [Fact]
    public async Task ErasingTheLatestRunRecomputesTheTimestampsFromWhatRemains()
    {
        // A's success is K's latest run and latest success, so both timestamps move back to B's run, the latest left.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var k = await RememberAsync(store, scope, "k", SubjectB);
        var bRun = await AppendAsync(store, scope, k.Id, SubjectB);
        var aRun = await AppendAsync(store, scope, k.Id, SubjectA);
        Assert.Equal((await ExecutedAtAsync(aRun), await ExecutedAtAsync(aRun)), await TimestampsAsync(k.Id));

        Assert.True((await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct)).IsSuccess);

        Assert.Equal((await ExecutedAtAsync(bRun), await ExecutedAtAsync(bRun)), await TimestampsAsync(k.Id));
    }

    [Fact]
    public async Task ErasingEveryRemainingRunFallsBackToTheCreationTimeAndAnUnknownSuccess()
    {
        // B's remember run is deleted as a prune would delete it, so A's two runs are all K has, and the counters still
        // hold B's run. Erasing A's runs leaves no run to recompute from. The stored times are A's own, so they must
        // not stay: the last run falls back to K's creation, which keeps the column non-null, and the last success to
        // null, although the counters still count B's pruned success.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var k = await RememberAsync(store, scope, "k", SubjectB);
        await AppendAsync(store, scope, k.Id, SubjectA);
        await AppendAsync(store, scope, k.Id, SubjectA);
        await Entries.ExecuteAsync(fixture.DataSource, "DELETE FROM mnemosyne.reasonlet_executions WHERE id = $1", k.Execution.Value);

        var result = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct);

        Assert.Equal((0, 2), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal((1, 1), await MetricsAsync(k.Id));
        Assert.Equal(
            await Entries.ScalarAsync<DateTime>(fixture.DataSource, "SELECT created_at FROM mnemosyne.reasonlets WHERE id = $1", k.Id.Value),
            await Entries.ScalarAsync<DateTime>(fixture.DataSource, "SELECT last_executed_at FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", k.Id.Value));
        Assert.True(await Entries.ScalarAsync<bool>(
            fixture.DataSource, "SELECT last_success_at IS NULL FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", k.Id.Value));
    }

    [Fact]
    public async Task NoMetricsTimestampKeepsAnErasedRunsTime()
    {
        // K1 keeps only A's runs once B's remember run is pruned; K2 keeps B's runs, and A's are its latest run and its
        // latest success; K3 keeps B's runs and A's failure is its latest run. After the erase no metrics row of the
        // scope holds the time of any run the erase removed.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var failure = new ReasonletOutcome(false, TimeSpan.FromMilliseconds(10), null);
        var k1 = await RememberAsync(store, scope, "k1", SubjectB);
        var k2 = await RememberAsync(store, scope, "k2", SubjectB);
        var k3 = await RememberAsync(store, scope, "k3", SubjectB);
        await AppendAsync(store, scope, k1.Id, SubjectA);
        await AppendAsync(store, scope, k1.Id, SubjectA, failure);
        await AppendAsync(store, scope, k2.Id, SubjectB);
        await AppendAsync(store, scope, k2.Id, SubjectA);
        await AppendAsync(store, scope, k3.Id, SubjectA);
        await AppendAsync(store, scope, k3.Id, SubjectB, failure);
        await AppendAsync(store, scope, k3.Id, SubjectA, failure);
        await Entries.ExecuteAsync(fixture.DataSource, "DELETE FROM mnemosyne.reasonlet_executions WHERE id = $1", k1.Execution.Value);
        var erasedTimes = await Entries.ScalarAsync<DateTime[]>(
            fixture.DataSource,
            "SELECT array_agg(executed_at) FROM mnemosyne.reasonlet_executions WHERE scope = $1 AND subject_id = $2",
            scope.Value,
            SubjectA);
        Assert.Equal(5, erasedTimes.Length);

        var result = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct);

        Assert.Equal((0, 5), (result.Value.Reasonlets, result.Value.Executions));
        Assert.Equal(0L, await Entries.ScalarAsync<long>(
            fixture.DataSource,
            "SELECT count(*) FROM mnemosyne.reasonlet_metrics WHERE scope = $1 AND (last_executed_at = ANY($2) OR last_success_at = ANY($2))",
            scope.Value,
            erasedTimes));
        Assert.Equal(3L, await Entries.ScalarAsync<long>(
            fixture.DataSource, "SELECT count(*) FROM mnemosyne.reasonlet_metrics WHERE scope = $1", scope.Value));
    }

    [Fact]
    public async Task ADeadlockWithAConcurrentTransactionIsAConflict()
    {
        // The other transaction holds R. The erase locks C, its deepest row, then waits for R; the other transaction
        // then asks for C, closing the cycle. Its long deadlock_timeout makes the erase's backend the one aborted.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var r = await RememberAsync(store, scope, "r", SubjectA);
        var c = await RememberAsync(store, scope, "c", SubjectB, r.Id);

        await using var other = await fixture.DataSource.OpenConnectionAsync(Ct);
        await using var transaction = await other.BeginTransactionAsync(Ct);
        await RunAsync(other, "SET LOCAL deadlock_timeout = '30s'");
        await RunAsync(other, $"SELECT id FROM mnemosyne.reasonlets WHERE id = '{r.Id.Value}' FOR UPDATE");

        var erase = store.EraseAsync(new ReasonletErasure(scope, SubjectA), Ct).AsTask();
        await WaitForLockWaitAsync(other);
        var closeCycle = RunAsync(other, $"SELECT id FROM mnemosyne.reasonlets WHERE id = '{c.Id.Value}' FOR UPDATE");

        var result = await erase;
        await closeCycle;
        await transaction.RollbackAsync(Ct);

        Assert.Equal(MnemosyneErrorCode.Conflict, result.Error.Code);
        Assert.Contains("40P01", result.Error.Detail, StringComparison.Ordinal);
        Assert.Equal((2L, 2L, 0L), await CountsAsync(scope));
    }

    [Fact(Timeout = 5_000)]
    public async Task ADeepLineageIsErasedInLinearTime()
    {
        var ct = TestContext.Current.CancellationToken;
        // A 1,000-deep chain of A's, with B's children under its middle and its leaf. A walk up from every row, each
        // carrying its path, is cubic in depth: seconds at this depth, and out of temp space at 2,000.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var (middle, leaf) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await Entries.ExecuteAsync(
            fixture.DataSource,
            $$"""
            DO $$
            DECLARE previous uuid; current uuid;
            BEGIN
                FOR i IN 0..999 LOOP
                    current := gen_random_uuid();
                    {{InsertSql("current", "previous", "'1.' || i", "'subject-a'")}};
                    IF i = 500 THEN {{InsertSql($"'{middle}'", "current", "'1.1000'", "'subject-b'")}}; END IF;
                    previous := current;
                END LOOP;
                {{InsertSql($"'{leaf}'", "previous", "'1.1001'", "'subject-b'")}};
            END $$
            """);

        var bySubject = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), ct);
        Assert.Equal((1000, 0), (bySubject.Value.Reasonlets, bySubject.Value.Executions));
        Assert.Null(await ParentOfAsync(new ReasonletId(middle)));
        Assert.Null(await ParentOfAsync(new ReasonletId(leaf)));

        var byScope = await store.EraseAsync(new ReasonletErasure(scope, null), ct);
        Assert.Equal((2, 0), (byScope.Value.Reasonlets, byScope.Value.Executions));

        string InsertSql(string id, string parent, string version, string subject) =>
            "INSERT INTO mnemosyne.reasonlets (id, scope, name, intent, version, graph, content_hash, parent_id, status, source, subject_id, created_at, embedding) "
            + $"VALUES ({id}, '{scope.Value}', 'n', 'i', {version}, '{{}}', repeat('0', 64), {parent}, 1, 's', {subject}, now(), '[1,0,0]')";
    }

    [Fact(Timeout = 10_000)]
    public async Task RowsOnAHandWrittenParentCycleAreStillErased()
    {
        var ct = TestContext.Current.CancellationToken;
        // No top leads into a cycle, so no walk down gives its rows a depth; they still lock, at depth 0, and go.
        var store = await MigratedStoreAsync();
        var scope = PgVectorFixture.NewScope();
        var a = await RememberAsync(store, scope, "a", SubjectA);
        var b = await RememberAsync(store, scope, "b", SubjectA, a.Id);
        var c = await RememberAsync(store, scope, "c", SubjectB, b.Id);
        await Entries.ExecuteAsync(fixture.DataSource, "UPDATE mnemosyne.reasonlets SET parent_id = $1 WHERE id = $2", b.Id.Value, a.Id.Value);

        var bySubject = await store.EraseAsync(new ReasonletErasure(scope, SubjectA), ct);

        Assert.Equal((2, 2), (bySubject.Value.Reasonlets, bySubject.Value.Executions));
        Assert.Null(await ParentOfAsync(c.Id));
        Assert.Equal((1L, 1L, 0L), await CountsAsync(scope));
    }

    [Fact]
    public async Task OverlappingErasesOfTwoSubjectsBothCompleteAndCountEachRowOnce()
    {
        // R is A's with B's child C, and R2 is B's with A's child C2. Each subject also ran the other's Reasonlets.
        // Each erase deletes its own and cuts the other's, so their lock sets overlap.
        for (var round = 0; round < 10; round++)
        {
            var store = await MigratedStoreAsync();
            var scope = PgVectorFixture.NewScope();
            var r = await RememberAsync(store, scope, "r", SubjectA);
            var c = await RememberAsync(store, scope, "c", SubjectB, r.Id);
            var r2 = await RememberAsync(store, scope, "r2", SubjectB);
            var c2 = await RememberAsync(store, scope, "c2", SubjectA, r2.Id);
            await AppendAsync(store, scope, r2.Id, SubjectA);
            await AppendAsync(store, scope, c.Id, SubjectA);
            await AppendAsync(store, scope, r.Id, SubjectB);
            await AppendAsync(store, scope, c2.Id, SubjectB);

            var results = await Task.WhenAll(
                Task.Run(() => EraseAsync(store, new ReasonletErasure(scope, SubjectA)), Ct),
                Task.Run(() => EraseAsync(store, new ReasonletErasure(scope, SubjectB)), Ct));

            Assert.Equal((4, 8), Totals(results));
            Assert.Equal((0L, 0L, 0L), await CountsAsync(scope));
        }
    }

    [Fact]
    public async Task ErasesThatRemoveTheSameExecutionsBothCompleteAndCountEachOnce()
    {
        // A's R and B's R2 are unlinked, so the erases lock disjoint Reasonlets, but B ran R and A ran R2: each erase
        // removes the other's run with its own Reasonlet and its own run of the other's, so their execution sets overlap.
        for (var round = 0; round < 10; round++)
        {
            var store = await MigratedStoreAsync();
            var scope = PgVectorFixture.NewScope();
            var r = await RememberAsync(store, scope, "r", SubjectA);
            var r2 = await RememberAsync(store, scope, "r2", SubjectB);
            for (var i = 0; i < 20; i++)
            {
                await AppendAsync(store, scope, r2.Id, SubjectA);
                await AppendAsync(store, scope, r.Id, SubjectB);
            }

            var results = await Task.WhenAll(
                Task.Run(() => EraseAsync(store, new ReasonletErasure(scope, SubjectA)), Ct),
                Task.Run(() => EraseAsync(store, new ReasonletErasure(scope, SubjectB)), Ct));

            Assert.Equal((2, 42), Totals(results));
            Assert.Equal((0L, 0L, 0L), await CountsAsync(scope));
        }
    }

    /// <summary>Erases and asserts that it succeeded: overlapping erases lock in one order, so neither may conflict.</summary>
    private static (int Reasonlets, int Executions) Totals(ReasonletErasureResult[] results)
    {
        var (reasonlets, executions) = (0, 0);
        foreach (var result in results)
        {
            reasonlets += result.Reasonlets;
            executions += result.Executions;
        }

        return (reasonlets, executions);
    }

    private static async Task<ReasonletErasureResult> EraseAsync(ReasonletPostgreSqlStore store, ReasonletErasure erasure)
    {
        var result = await store.EraseAsync(erasure, Ct);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.ToString() : null);
        return result.Value;
    }

    private async Task<ReasonletPostgreSqlStore> MigratedStoreAsync()
    {
        var store = fixture.CreateStore();
        Assert.True((await store.MigrateAsync(Ct)).IsSuccess);
        return store;
    }

    private static async Task<ReasonletReceipt> RememberAsync(
        ReasonletPostgreSqlStore store, ReasonletScope scope, string variant, string subject, ReasonletId? parent = null)
    {
        var provenance = new ReasonletProvenance { Source = "test", SubjectId = subject };
        var result = await store.RememberAsync(Entries.Entry(scope, Entries.Graph(variant), parent, provenance: provenance), Ct);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static async Task<ExecutionId> AppendAsync(
        ReasonletPostgreSqlStore store, ReasonletScope scope, ReasonletId id, string? subject, ReasonletOutcome? outcome = null)
    {
        var result = await store.AppendExecutionAsync(scope, id, outcome ?? Outcome, new ReasonletProvenance { Source = "test", SubjectId = subject }, null, Ct);
        Assert.True(result.IsSuccess);
        return result.Value.Execution;
    }

    private static async Task AppendJudgedAsync(
        ReasonletPostgreSqlStore store, ReasonletScope scope, ReasonletId id, string subject, bool agent, bool judged)
    {
        var result = await store.AppendExecutionAsync(
            scope,
            id,
            new ReasonletOutcome(agent, TimeSpan.Zero, null),
            new ReasonletProvenance { Source = "test", SubjectId = subject },
            new ReasonletEvaluation(judged, 0.5, "judge"),
            Ct);
        Assert.True(result.IsSuccess);
    }

    /// <summary>Reads a Reasonlet's run, success, judged run and judged success counters.</summary>
    private async Task<(int Runs, int Successes, int JudgedRuns, int JudgedSuccesses)> AllCountersAsync(ReasonletId id)
    {
        var (runs, successes) = await MetricsAsync(id);
        return (
            runs,
            successes,
            await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT judged_runs FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value),
            await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT judged_successes FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value));
    }

    /// <summary>
    /// Asserts that every Reasonlet of the scope has a metrics row equal to an aggregate of its executions, the judged
    /// counters included: a run is judged when an evaluator or a human gave it a verdict.
    /// </summary>
    private async Task AssertMetricsMatchTheExecutionsAsync(ReasonletScope scope) => Assert.Equal(
        0L,
        await Entries.ScalarAsync<long>(
            fixture.DataSource,
            """
            SELECT count(*) FROM mnemosyne.reasonlets r
            LEFT JOIN mnemosyne.reasonlet_metrics m ON m.reasonlet_id = r.id
            LEFT JOIN LATERAL (SELECT count(*)::int AS runs, (count(*) FILTER (WHERE success))::int AS successes,
                                      (count(*) FILTER (WHERE evaluated_success IS NOT NULL OR feedback_worked IS NOT NULL))::int AS judged_runs,
                                      (count(*) FILTER (WHERE (evaluated_success IS NOT NULL OR feedback_worked IS NOT NULL) AND success))::int
                                          AS judged_successes,
                                      max(executed_at) FILTER (WHERE success) AS last_success_at,
                                      max(executed_at) AS last_executed_at
                               FROM mnemosyne.reasonlet_executions e WHERE e.reasonlet_id = r.id) a ON true
            WHERE r.scope = $1
              AND (m.reasonlet_id IS NULL
                   OR (m.runs, m.successes, m.judged_runs, m.judged_successes) <> (a.runs, a.successes, a.judged_runs, a.judged_successes)
                   OR m.last_success_at IS DISTINCT FROM a.last_success_at
                   OR m.last_executed_at IS DISTINCT FROM a.last_executed_at)
            """,
            scope.Value));

    /// <summary>Counts a scope's Reasonlets, executions and feedback.</summary>
    private async Task<(long Reasonlets, long Executions, long Feedback)> CountsAsync(ReasonletScope scope) => (
        await Entries.ScalarAsync<long>(fixture.DataSource, "SELECT count(*) FROM mnemosyne.reasonlets WHERE scope = $1", scope.Value),
        await Entries.ScalarAsync<long>(fixture.DataSource, "SELECT count(*) FROM mnemosyne.reasonlet_executions WHERE scope = $1", scope.Value),
        await Entries.ScalarAsync<long>(fixture.DataSource, "SELECT count(*) FROM mnemosyne.reasonlet_feedback WHERE scope = $1", scope.Value));

    private async Task<(int Runs, int Successes)> MetricsAsync(ReasonletId id) => (
        await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT runs FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value),
        await Entries.ScalarAsync<int>(fixture.DataSource, "SELECT successes FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value));

    /// <summary>Reads a Reasonlet's last execution and last success times.</summary>
    private async Task<(DateTimeOffset LastExecutedAt, DateTimeOffset LastSuccessAt)> TimestampsAsync(ReasonletId id) => (
        await Entries.TimestampAsync(fixture.DataSource, "SELECT last_executed_at FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value),
        await Entries.TimestampAsync(fixture.DataSource, "SELECT last_success_at FROM mnemosyne.reasonlet_metrics WHERE reasonlet_id = $1", id.Value));

    private Task<DateTimeOffset> ExecutedAtAsync(ExecutionId id) => Entries.TimestampAsync(
        fixture.DataSource, "SELECT executed_at FROM mnemosyne.reasonlet_executions WHERE id = $1", id.Value);

    private async Task<List<Guid>> IdsAsync(string sql, object parameter)
    {
        await using var command = fixture.DataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter { Value = parameter });
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(Ct))
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }

    private async Task<Guid?> ParentOfAsync(ReasonletId id) =>
        await Entries.ScalarAsync<object>(fixture.DataSource, "SELECT parent_id FROM mnemosyne.reasonlets WHERE id = $1", id.Value) as Guid?;

    private static async Task RunAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    /// <summary>Waits until a backend other than <paramref name="other"/>'s is blocked on a lock.</summary>
    private async Task WaitForLockWaitAsync(NpgsqlConnection other)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var waiting = await Entries.ScalarAsync<long, int>(
                fixture.DataSource,
                "SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock' AND pid <> $1",
                other.ProcessID);
            if (waiting > 0)
            {
                return;
            }

            await Task.Delay(25, Ct);
        }

        Assert.Fail("The erase never waited for a lock.");
    }
}
