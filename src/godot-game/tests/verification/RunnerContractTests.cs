using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;
/// <summary>Exercises real child-process failures and evidence reconciliation before accepting proof results.</summary>
[Trait("Group", "runner")]
public sealed class RunnerContractTests
{
    /// <summary>Required check reruns use fresh identities and preserve actual input bytes.</summary>
    [Fact, Trait("Case", "edge.rule-03.idempotency")]
    public void Reconcile_RequiredCheckReruns_PreservesInputsAndFreshness()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "pass");
        string file = Path.Combine(path1: fixture.Root, path2: "approved.cs");
        string before = RunnerProcessFixture.Hash(file: file);
        fixture.Run().Exit.ShouldBe(expected: 0);
        JsonNode first = fixture.Summary();
        fixture.Run().Exit.ShouldBe(expected: 0);
        JsonNode second = fixture.Summary();
        RequiredText(row: first, name: "nonce").ShouldNotBe(expected: RequiredText(row: second, name: "nonce"),
                comparer: StringComparer.Ordinal);
        RequiredText(row: first, name: "input").ShouldBe(expected: RequiredText(row: second, name: "input"));
        RequiredText(row: first, name: "status").ShouldBe(expected: "pass");
        RequiredText(row: second, name: "status").ShouldBe(expected: "pass");
        RunnerProcessFixture.Hash(file: file).ShouldBe(expected: before);
        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: "edge.rule-03.idempotency", diagnostic: "REPEATED_CHECK_INPUTS_IMMUTABLE",
                location: "two actual independent runner invocations with distinct nonces and unchanged source bytes");
    }

    /// <summary>Concurrent required checks reject mixed evidence and retain one actual completed result set.</summary>
    [Fact, Trait("Case", "edge.rule-03.concurrency")]
    public void Reconcile_ConcurrentRequiredChecks_RejectsMixedEvidence()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "concurrent");
        using Process first = fixture.Start();
        AwaitReady(fixture: fixture);
        (int Exit, string Output) competing = fixture.Run();
        competing.Exit.ShouldBe(expected: 1);
        competing.Output.ShouldContain(expected: "CHECK_LOCKED");
        RunnerProcessFixture.Finish(child: first).Exit.ShouldBe(expected: 0);
        JsonNode summary = fixture.Summary();
        RequiredText(row: summary, name: "status").ShouldBe(expected: "pass");
        (summary["results"] ?? throw new InvalidDataException(message: "RESULTS_REQUIRED"))
                .AsArray().Count.ShouldBe(expected: 1);
        Directory.GetFiles(path: Path.Combine(path1: fixture.Root, path2: WorkspacePaths.VerificationRuns),
                searchPattern: "summary.json", searchOption: SearchOption.AllDirectories).Length.ShouldBe(expected: 1);
        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: "edge.rule-03.concurrency", diagnostic: "CONCURRENT_CHECK_EVIDENCE_ISOLATED",
                location: "actual competitor rejected; one completed subject/result set and no live children");
    }

    /// <summary>Requires TOOL_MISSING when the isolated runner executable does not exist.</summary>
    [Fact, Trait("Case", "runner.process.missing-executable")]
    public void Reconcile_RealMissingExecutable_Rejected()
    {
        ProcessRejects(id: "runner.process.missing-executable", mode: "missing-executable", diagnostic: "TOOL_MISSING");
    }

    /// <summary>Requires SELECTION_UNKNOWN when the requested case is not among the discovered tests.</summary>
    [Fact, Trait("Case", "runner.process.zero-discovery")]
    public void Reconcile_RealZeroDiscovery_Rejected()
    {
        ProcessRejects(id: "runner.process.zero-discovery", mode: "zero", diagnostic: "SELECTION_UNKNOWN");
    }

    /// <summary>Requires TEST_SKIPPED for the intentionally skipped isolated control.</summary>
    [Fact, Trait("Case", "runner.process.skip")]
    public void Reconcile_RealSkip_Rejected()
    {
        ProcessRejects(id: "runner.process.skip", mode: "skip", diagnostic: "TEST_SKIPPED");
    }

    /// <summary>Requires REPORT_MISSING when a real child exits before producing a report.</summary>
    [Fact, Trait("Case", "runner.process.crash")]
    public void Reconcile_RealCrash_Rejected()
    {
        ProcessRejects(id: "runner.process.crash", mode: "crash", diagnostic: "REPORT_MISSING");
    }

    /// <summary>Requires a child timeout and verifies cleanup of its running descendant.</summary>
    [Fact, Trait("Case", "runner.process.timeout")]
    public void Run_TimedOutChild_KillsDescendants()
    {
        ProcessRejects(id: "runner.process.timeout", mode: "timeout", diagnostic: "CHILD_TIMEOUT");
    }

    /// <summary>Rejects a real child result whose required subject log was deleted.</summary>
    [Fact, Trait("Case", "runner.process.deleted-log")]
    public void Reconcile_RealDeletedLog_Rejected()
    {
        ProcessRejects(id: "runner.process.deleted-log", mode: "deleted-log", diagnostic: "EVIDENCE_MISSING");
    }

    /// <summary>Rejects a real child execution whose proof result was deleted.</summary>
    [Fact, Trait("Case", "runner.process.deleted-result")]
    public void Reconcile_RealDeletedResult_Rejected()
    {
        ProcessRejects(id: "runner.process.deleted-result", mode: "deleted-result", diagnostic: "RESULT_MISSING");
    }

    /// <summary>Rejects two real proof files claiming the same required case.</summary>
    [Fact, Trait("Case", "runner.process.duplicate")]
    public void Reconcile_RealDuplicateResult_Rejected()
    {
        ProcessRejects(id: "runner.process.duplicate", mode: "duplicate", diagnostic: "RESULT_DUPLICATE");
    }

    /// <summary>Rejects a real proof file carrying another invocation nonce.</summary>
    [Fact, Trait("Case", "runner.process.nonce")]
    public void Reconcile_RealWrongNonce_Rejected()
    {
        ProcessRejects(id: "runner.process.nonce", mode: "nonce", diagnostic: "NONCE_MISMATCH");
    }

    /// <summary>Prevents publication after a child modifies an approved source input.</summary>
    [Fact, Trait("Case", "runner.process.source")]
    public void Publish_ChangedSource_RejectsStaleEvidence()
    {
        ProcessRejects(id: "runner.process.source", mode: "source", diagnostic: "SOURCE_CHANGED");
    }

    /// <summary>Prevents publication after a child modifies an approved document input.</summary>
    [Fact, Trait("Case", "runner.process.document")]
    public void Publish_ChangedDocument_RejectsStaleEvidence()
    {
        ProcessRejects(id: "runner.process.document", mode: "document", diagnostic: "SOURCE_CHANGED");
    }

    /// <summary>Checks repeated unchanged runs produce identical normalized verdicts.</summary>
    [Fact, Trait("Case", "runner.process.repeat")]
    public void Reconcile_UnchangedRuns_HaveIdenticalNormalizedVerdicts()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "pass");
        fixture.Run().Exit.ShouldBe(expected: 0);
        JsonNode first = fixture.Summary();
        fixture.Run().Exit.ShouldBe(expected: 0);
        JsonNode second = fixture.Summary();
        (first["nonce"] ?? throw new System.InvalidOperationException(message: "Required proof value is null"))
                .GetValue<string>().ShouldNotBe(expected: (second["nonce"]
                        ?? throw new System.InvalidOperationException(message: "Required proof value is null"))
                        .GetValue<string>(), comparer: StringComparer.Ordinal);
        foreach (string? key in new[]
        {
            "status",
            "input",
            "tool",
            "platform",
            "selected",
            "results",
            "failures"
        }

        )
        {
            if (StringComparer.Ordinal.Equals(x: key, y: "results"))
            {
                foreach (JsonNode? row in (first[key] ?? throw new System.InvalidOperationException(
                        message: "Required proof value is null")).AsArray())
                {
                    (row ?? throw new System.InvalidOperationException(message: "Required proof value is null"))
                            .AsObject().Remove(propertyName: "report");
                }

                foreach (JsonNode? row in (second[key] ?? throw new System.InvalidOperationException(
                        message: "Required proof value is null")).AsArray())
                {
                    (row ?? throw new System.InvalidOperationException(message: "Required proof value is null"))
                            .AsObject().Remove(propertyName: "report");
                }
            }

            (first[key] ?? throw new System.InvalidOperationException(message: "Required proof value is null"))
                    .ToJsonString().ShouldBe(expected: (second[key]
                            ?? throw new System.InvalidOperationException(
                                    message: "Required proof value is null")).ToJsonString(), customMessage: key);
        }

        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: "runner.process.repeat", diagnostic: "NORMALIZED_EQUAL",
                location: "two complete real C# runs");
    }

    /// <summary>Requires fresh evidence instead of accepting a previous run result.</summary>
    [Fact, Trait("Case", "runner.process.stale")]
    public void Reconcile_NewRun_RejectsBorrowedPriorArtifacts()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "pass");
        fixture.Run().Exit.ShouldBe(expected: 0);
        string prior = Directory.GetFiles(path: Path.Combine(path1: fixture.Root, path2: WorkspacePaths
                .VerificationRuns), searchPattern: "fixture.pass.proof.json", searchOption: SearchOption
                        .AllDirectories).Single();
        File.Copy(sourceFileName: prior, destFileName: Path.Combine(path1: fixture.Root, path2: "prior.proof.json"));
        using Process child = fixture.StartMode(mode: "stale");
        (int Exit, string Output) result = RunnerProcessFixture.Finish(child: child);
        result.Exit.ShouldBe(expected: 1);
        result.Output.ShouldContain(expected: "NONCE_MISMATCH");
        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: "runner.process.stale", diagnostic: "NONCE_MISMATCH",
                location: "fresh run with prior proof file");
    }

    /// <summary>Checks a second full invocation is rejected while the first owns the runner lock.</summary>
    [Fact, Trait("Case", "runner.process.concurrent")]
    public void Run_ConcurrentFullInvocation_ReportsAlreadyRunning()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "concurrent");
        using Process first = fixture.Start();
        AwaitReady(fixture: fixture);
        (int Exit, string Output) second = fixture.Run();
        second.Exit.ShouldBe(expected: 1);
        second.Output.ShouldContain(expected: "CHECK_LOCKED");
        (int Exit, string Output) firstResult = RunnerProcessFixture.Finish(child: first);
        firstResult.Exit.ShouldBe(expected: 0);
        (fixture.Summary()["status"] ?? throw new System.InvalidOperationException(
                message: "Required proof value is null")).GetValue<string>().ShouldBe(expected: "pass");
        (fixture.Summary()["selected"] ?? throw new System.InvalidOperationException(
                message: "Required proof value is null")).AsArray().Count.ShouldBe(expected: 1);
        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: "runner.process.concurrent", diagnostic: "CHECK_LOCKED",
                location: "competing --all invocation");
    }

    /// <summary>Kills an active run and verifies it cannot publish or supply a later passing result.</summary>
    [Fact, Trait("Case", "runner.process.interrupted")]
    public void Publish_InterruptedRun_RejectsSuccessAndBorrowedEvidence()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "hold");
        using Process first = fixture.Start();
        AwaitReady(fixture: fixture);
        first.Kill(entireProcessTree: true);
        first.WaitForExit(milliseconds: 1000).ShouldBeTrue();
        Directory.GetFiles(path: Path.Combine(path1: fixture.Root, path2: WorkspacePaths.VerificationRuns),
                searchPattern: "summary.json", searchOption: SearchOption.AllDirectories).ShouldBeEmpty();
        AssertPidsExited(fixture: fixture);
        fixture.Run().Output.ShouldContain(expected: "CHECK_LOCKED");
        File.Delete(path: Path.Combine(path1: fixture.Root, path2: WorkspacePaths.CheckLock));
        using Process next = fixture.StartMode(mode: "pass");
        RunnerProcessFixture.Finish(child: next).Exit.ShouldBe(expected: 0);
        Directory.GetFiles(path: Path.Combine(path1: fixture.Root, path2: WorkspacePaths.VerificationRuns),
                searchPattern: "summary.json", searchOption: SearchOption.AllDirectories).Length.ShouldBe(expected: 1);
        ProofProtocol.Record(id: "runner.process.interrupted", diagnostic: "NO_PARTIAL_PUBLICATION",
                location: "killed real coordinator and fresh rerun");
    }

    /// <summary>Runs the deliberate failing assertion and checks that its diagnostic remains visible.</summary>
    [Fact, Trait("Case", "runner.process.assertion")]
    public void Reconcile_RealAssertionFailure_ReportsActionableFailure()
    {
        using var fixture = RunnerProcessFixture.Create(mode: "assertion");
        (int Exit, string Output) result = fixture.Run();
        result.Exit.ShouldBe(expected: 1);
        result.Output.ShouldContain(expected: "TEST_FAILED");
        result.Output.ShouldContain(expected: "INTENDED_ASSERTION_FAILURE");
        result.Output.ShouldContain(expected: "[log](");
        ProofProtocol.Record(id: "runner.process.assertion", diagnostic: "TEST_FAILED",
                location: "RunnerProcessFixture.Run_ExplicitChild_EmitsSelectedResult");
    }

    /// <summary>Rejects reconciliation when a required case has no result.</summary>
    [Fact]
    [Trait("Case", "runner.missing-result")]
    public void Reconcile_MissingRequiredResult_Rejected()
    {
        (int Exit, string Output) result = ProofProtocol.Node(
                script: ("const c=require('./src/godot-game/tools/verification/check.cjs'); try { c.re"
                        + "concile([{id:'required'}], [], {}); process.exitCode=0;"
                        + " } catch(e) { console.log(e.diagnostic); process.exitCo" + "de=1; }"));
        result.Exit.ShouldBe(expected: 1, customMessage: "missing required evidence must reject acceptance");
        result.Output.ShouldContain(expected: "RESULT_MISSING");
        ProofProtocol.Record(id: "runner.missing-result", diagnostic: "RESULT_MISSING", location: "required");
    }

    /// <summary>Publishes one fresh positive C# assertion result as the runner control.</summary>
    [Fact]
    [Trait("Case", "runner.assertion-pass")]
    public void Assert_RealControl_Passes()
    {
        (2 + 2).ShouldBe(expected: 4);
        ProofProtocol.Record(id: "runner.assertion-pass");
    }

    /// <summary>Rejects repeated case results before set conversion could hide the duplicate.</summary>
    [Fact, Trait("Case", "runner.duplicate-result")]
    public void Reconcile_DuplicateResult_RejectedBeforeSetConversion()
    {
        RejectMutation(id: "runner.duplicate-result", mutation: "results.push(results[0])",
                expected: "RESULT_DUPLICATE");
    }

    /// <summary>Prevents an unknown case identity from satisfying a required case.</summary>
    [Fact, Trait("Case", "runner.unknown-result")]
    public void Reconcile_UnknownResult_RejectsSubstitutedObligation()
    {
        RejectMutation(id: "runner.unknown-result", mutation: "results[0].id='unknown'", expected: "RESULT_UNKNOWN");
    }

    /// <summary>Rejects a result whose nonce belongs to another invocation.</summary>
    [Fact, Trait("Case", "runner.wrong-nonce")]
    public void Reconcile_WrongNonce_RejectsReusedEvidence()
    {
        RejectMutation(id: "runner.wrong-nonce", mutation: "results[0].nonce='old'", expected: "NONCE_MISMATCH");
    }

    /// <summary>Rejects a result whose input fingerprint differs from the current inputs.</summary>
    [Fact, Trait("Case", "runner.changed-input")]
    public void Reconcile_ChangedInput_RejectsBorrowedEvidence()
    {
        RejectMutation(id: "runner.changed-input", mutation: "results[0].input='changed'", expected: "INPUT_MISMATCH");
    }

    /// <summary>Rejects a result produced by a different tool identity.</summary>
    [Fact, Trait("Case", "runner.wrong-tool")]
    public void Reconcile_WrongTool_RejectsBorrowedEvidence()
    {
        RejectMutation(id: "runner.wrong-tool", mutation: "results[0].tool='different'", expected: "TOOL_MISMATCH");
    }

    /// <summary>Rejects a result produced for a different platform identity.</summary>
    [Fact, Trait("Case", "runner.wrong-platform")]
    public void Reconcile_WrongPlatform_RejectsBorrowedEvidence()
    {
        RejectMutation(id: "runner.wrong-platform", mutation: "results[0].platform='different'",
                expected: "PLATFORM_MISMATCH");
    }

    /// <summary>Prevents a skipped status from satisfying a required passing case.</summary>
    [Fact, Trait("Case", "runner.skipped-result")]
    public void Reconcile_SkippedResult_Rejected()
    {
        RejectMutation(id: "runner.skipped-result", mutation: "results[0].status='skipped'",
                expected: "RESULT_NOT_PASS");
    }

    /// <summary>Prevents a blocked status from satisfying a required passing case.</summary>
    [Fact, Trait("Case", "runner.blocked-result")]
    public void Reconcile_BlockedResult_Rejected()
    {
        RejectMutation(id: "runner.blocked-result", mutation: "results[0].status='blocked'",
                expected: "RESULT_NOT_PASS");
    }

    /// <summary>Requires a nonempty evidence list for an accepted result.</summary>
    [Fact, Trait("Case", "runner.empty-evidence")]
    public void Reconcile_EmptyEvidence_Rejected()
    {
        RejectMutation(id: "runner.empty-evidence", mutation: "results[0].evidence=[]", expected: "EVIDENCE_MISSING");
    }

    /// <summary>Rejects an evidence path that traverses outside the current run directory.</summary>
    [Fact, Trait("Case", "runner.escaping-evidence")]
    public void Reconcile_EscapingEvidence_RejectsOutsidePath()
    {
        RejectMutation(id: "runner.escaping-evidence", mutation: "results[0].evidence=['../outside.log']",
                expected: "PATH_ESCAPE");
    }

    /// <summary>Requires discovery and execution prerequisites before accepting negative evidence.</summary>
    [Fact, Trait("Case", "runner.missing-prerequisite")]
    public void Reconcile_NegativeEvidence_RequiresSuccessfulInfrastructure()
    {
        RejectMutation(id: "runner.missing-prerequisite", mutation: "results[0].prerequisites=['build']",
                expected: "SUBJECT_EVIDENCE");
    }

    /// <summary>Rejects unknown, incomplete, conflicting and empty CLI selections and malformed assembly listings,
    /// keeps control cases out of the full selection, and accepts the fixture-only options --timeout-ms and --inputs
    /// only when the runner's own fixtures set KZ_PROOF_MUTATION.</summary>
    [Fact, Trait("Case", "runner.selection")]
    public void Reconcile_WrongAndEmptySelections_Rejected()
    {
        string script = ("delete process.env.KZ_PROOF_MUTATION;"
                + "const c=require('./src/godot-game/tools/verification/check.cjs');"
                + "const rows=[{id:'a.one',group:'rules',test:'T.A'},{id:'b.two',group:'docs',test:'T.B'},"
                + "{id:'ctl.one',group:'control',test:'T.C'}];"
                + "const run=a=>c.select(rows,c.parse(a)).map(r=>r.id).join();"
                + "const bad=[['--group','unknown'],['--case','unknown'],['--case'],['--unknown'],"
                + "['--all','--case','a.one'],['--cases','a.one,a.one'],['--cases','a.one,unknown'],"
                + "['--list','--list'],['--phase','1'],['--timeout-ms','0'],['--timeout-ms','x'],"
                + "['--inputs','x'],['--all','--inputs','src'],['--all','--timeout-ms','1800'],[]];"
                + "for(const args of bad){let rejected=false;try{run(args)}catch{rejected=true}"
                + "if(!rejected){console.log('ACCEPTED '+args);process.exitCode=1}}"
                + "const same=(a,b)=>{if(a!==b){console.log('GOT '+a+' EXPECTED '+b);process.exitCode=1}};"
                + "process.env.KZ_PROOF_MUTATION='';"
                + "same(c.parse(['--all','--timeout-ms','1800']).timeoutMs,1800);"
                + "same(String(c.parse(['--all','--inputs','a,b']).inputs),'a,b');"
                + "for(const args of [['--timeout-ms','0'],['--all','--timeout-ms','x']]){let rejected=false;"
                + "try{c.parse(args)}catch{rejected=true}"
                + "if(!rejected){console.log('ACCEPTED '+args);process.exitCode=1}}"
                + "delete process.env.KZ_PROOF_MUTATION;"
                + "same(run(['--all']),'a.one,b.two');same(run(['--case','ctl.one']),'ctl.one');"
                + "same(run(['--group','control']),'ctl.one');same(run(['--cases','b.two,a.one']),'b.two,a.one');"
                + "same(run(['--list']),'a.one,b.two,ctl.one');"
                + "let empty;try{c.select([],c.parse(['--all']))}catch(e){empty=e.diagnostic}"
                + "same(empty,'SELECTION_EMPTY');"
                + "const d=f=>{try{f();return 'ACCEPTED'}catch(e){return e.diagnostic}};"
                + "const t=(id,group)=>({displayName:'T.'+id,traits:[...(id?[{key:'Case',value:id}]:[]),"
                + "...(group?[{key:'Group',value:group}]:[])]});"
                + "same(d(()=>c.fromListing({tests:[]})),'DISCOVERY_EMPTY');"
                + "same(d(()=>c.fromListing({tests:[t(null,'rules')]})),'DISCOVERY_CASE');"
                + "same(d(()=>c.fromListing({tests:[t('a.one',null)]})),'DISCOVERY_GROUP');"
                + "same(d(()=>c.fromListing({tests:[t('a.one','rules'),t('a.one','docs')]})),'DISCOVERY_DUPLICATE');"
                + "console.log('SELECTION_REJECTED')");
        (int Exit, string Output) result = ProofProtocol.Node(script: script);
        result.Exit.ShouldBe(expected: 0, customMessage: result.Output);
        result.Output.ShouldContain(expected: "SELECTION_REJECTED");
        ProofProtocol.Record(id: "runner.selection", diagnostic: "SELECTION_REJECTED", location: "CLI selection");
    }

    private static string RequiredText(JsonNode row, string name)
    {
        return row[name]?.GetValue<string>()
                ?? throw new InvalidDataException(message: "RESULT_FIELD_REQUIRED " + name);
    }

    private static void ProcessRejects(string id, string mode, string diagnostic)
    {
        using var fixture = RunnerProcessFixture.Create(mode: mode);
        string source = Path.Combine(path1: fixture.Root, path2: "approved.cs");
        string document = Path.Combine(path1: fixture.Root, path2: "approved.md");
        string sourceHash = RunnerProcessFixture.Hash(file: source);
        string documentHash = RunnerProcessFixture.Hash(file: document);
        (int Exit, string Output) result = fixture.Run();
        result.Exit.ShouldBe(expected: 1);
        result.Output.ShouldContain(expected: diagnostic);
        if (StringComparer.Ordinal.Equals(x: mode, y: "timeout"))
        {
            File.ReadAllText(path: Path.Combine(path1: fixture.Root, path2: "descendant.ready")).ShouldBe(
                    expected: File.ReadAllText(path: Path.Combine(path1: fixture.Root, path2: "descendant.pid")));
        }

        (fixture.Summary()["status"] ?? throw new System.InvalidOperationException(
                message: "Required proof value is null")).GetValue<string>().ShouldBe(expected: "fail");
        if (!StringComparer.Ordinal.Equals(x: mode, y: "source"))
        {
            RunnerProcessFixture.Hash(file: source).ShouldBe(expected: sourceHash);
        }

        if (!StringComparer.Ordinal.Equals(x: mode, y: "document"))
        {
            RunnerProcessFixture.Hash(file: document).ShouldBe(expected: documentHash);
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "source"))
        {
            File.WriteAllText(path: source, contents: "// Approved isolated fixture source\n");
        }

        if (StringComparer.Ordinal.Equals(x: mode, y: "document"))
        {
            File.WriteAllText(path: document, contents: "Approved isolated fixture document.\n");
        }

        RunnerProcessFixture.Hash(file: source).ShouldBe(expected: sourceHash);
        RunnerProcessFixture.Hash(file: document).ShouldBe(expected: documentHash);
        AssertPidsExited(fixture: fixture);
        ProofProtocol.Record(id: id, diagnostic: diagnostic, location: "isolated normal entry point");
    }

    private static void AssertPidsExited(RunnerProcessFixture fixture)
    {
        foreach (string file in Directory.GetFiles(path: fixture.Root, searchPattern: "*.pid"))
        {
            int pid = int.Parse(s: File.ReadAllText(path: file), provider: System.Globalization.CultureInfo
                    .InvariantCulture);
            bool exited = false;
            try
            {
                using var process = Process.GetProcessById(processId: pid);
                exited = process.WaitForExit(milliseconds: 1000);
            }
            catch (ArgumentException)
            {
                exited = true;
            }

            exited.ShouldBeTrue(customMessage: "child PID " + pid + " must exit");
        }
    }

    private static void AwaitReady(RunnerProcessFixture fixture)
    {
        string ready = Path.Combine(path1: fixture.Root, path2: "child.pid");
        var watch = Stopwatch.StartNew();
        while (!File.Exists(path: ready) && watch.ElapsedMilliseconds < 20000)
        {
            Thread.Sleep(millisecondsTimeout: 10);
        }

        File.Exists(path: ready).ShouldBeTrue(
                customMessage: "real child must start before concurrency/interruption mutation");
    }

    private static void RejectMutation(string id, string mutation, string expected)
    {
        string script = ("const c=require('./src/godot-game/tools/verification/check.cjs'); const fs=r"
                + "equire('node:fs'); const os=require('node:os'); const p" + "ath=require('node:path'); ")
                + ("const directory=fs.mkdtempSync(path.join(process.env.TE"
                        + "MP||os.tmpdir(),'reconcile-')); fs.writeFileSync(path.j"
                        + "oin(directory,'subject.log'),'subject diagnostic'); ")
                + ("const selected=[{id:'required'}]; const context={nonce:'fresh',input:'input',too"
                        + "l:'tool',platform:'platform',directory}; ")
                + ("let results=[{id:'required',nonce:'fresh',input:'input'"
                        + ",tool:'tool',platform:'platform',status:'pass',diagnost"
                        + "ic:'EXPECTED',location:'subject.cs:3',prerequisites:['b"
                        + "uild','discovery','execution'],evidence:['subject.log']" + "}]; ") + mutation
                + ("; try { c.reconcile(selected,results,context); console."
                        + "log('ACCEPTED'); } catch(e) { console.log(e.diagnostic)" + "; process.exitCode=1; }");
        (int Exit, string Output) result = ProofProtocol.Node(script: script);
        result.Exit.ShouldBe(expected: 1);
        result.Output.Trim().ShouldBe(expected: expected);
        ProofProtocol.Record(id: id, diagnostic: expected, location: "subject.cs:3");
    }
}
