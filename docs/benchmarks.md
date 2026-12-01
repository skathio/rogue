# Benchmarks

Methodology, scenario definitions, and the raw per-run data live in
[`bench/RESULTS.md`](../bench/RESULTS.md) and `bench/results/<date>-<sha>/`. This page summarizes the
setup and the headline findings.

**Status of the numbers:** the competitive comparison in `bench/RESULTS.md` is populated from committed
baseline runs (newest: `bench/results/2026-12-01-415dfab/`, a full BenchmarkDotNet run of the core and
validation suites on .NET 11 for 3.0.0). The headline finding: **Rogue meets or
beats MediatR on every currently-measured head-to-head scenario** — single-handler `Send` (both the
mean and the generated concrete fast path), the untyped object path, notification fan-out at
N = 2 / 5 / 20, a 10-item stream (410.1 ns / 336 B against 689.7 ns / 592 B), and (new in 1.1.0) validated `Send` with a real `FluentValidation` behavior on both
sides — on both wall-clock and allocated bytes, plus a structural **~18.6× cold-start** lead (no
runtime assembly scan; the 2.0.0 run on .NET 10 measured ~20.7×). The portable `ISender.Send<T>` interface path allocates **48 B** (one
`ValueTask<T>` box by design — see [Allocation profile](#allocation-profile)); the generated concrete
path adds **0 B** of its own.

## Setup

- Harness: BenchmarkDotNet 0.16.0-preview.2 (0.15.8, the latest stable release, does not run on
  .NET 11), default job (no `--job short`) for the 3.0.0 baseline. The jobs
  results are a ShortRun (3 iterations, 3 warmup, 1 launch) from the same day.
- SDK: .NET 11.0.100 SDK, .NET 11.0.0 runtime (X64 RyuJIT x86-64-v3).
- Hardware: a laptop with an Intel Core i7-6700HQ (Skylake, 4 physical / 8 logical cores) on
  Ubuntu 24.04.5 LTS. Docker, and so the SQL Server database of the jobs benchmarks, runs on its
  spinning disk (7,200 rpm), not an SSD. Expect shorter times on a server, above all for SQL Server.
- Competitor: **MediatR 12.5.0** (Apache-2.0). martinothamar/Mediator was dropped from the suite on
  2026-06-17; the README's feature table still cites it as a positioning comparison, but it is
  no longer a benchmarked dependency. MediatR is deliberately held below v13 (which moved to a
  commercial license) — see [governance](governance.md#dependency-policy).
- Source: `bench/SkathIO.Rogue.Benchmarks` (core scenarios) and
  `bench/SkathIO.Rogue.Benchmarks.Validation` (the validation comparison, new in 1.1.0 — kept in a
  separate project so referencing `SkathIO.Rogue.Validation.FluentValidation` doesn't auto-weave
  `ValidationBehavior<,>` into the core suite's requests; see
  [Auto-discovery from referenced assemblies](behaviors.md#auto-discovery-from-referenced-assemblies)).
  Run with:

  ```bash
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks -- --filter '*'
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Validation -- --filter '*'
  ```

  Add `--job short` for a quicker, noisier sweep. The jobs suite, `bench/SkathIO.Rogue.Benchmarks.Jobs`,
  is run the same way; its SQL Server class needs a connection string, see
  [`bench/RESULTS.md`](../bench/RESULTS.md#jobs-and-validation).

## Scenarios

The suite covers typed `Send` with zero behaviors, cold-start (first dispatch including DI build),
`Send` + pipeline behaviors, the untyped object path (and its scaling at 25 handler types — evidence
that the generated `switch` stays O(1)), notification fan-out at N = 2 / 5 / 20, a 10-item
stream, `Send` through a real `FluentValidation` validation behavior (steady-state, valid payload —
new in 1.1.0), and a Rogue-only concurrent-dispatch sweep (`Task.WhenAll` over N = 1 / 4 / 8 / 16
independent DI scopes, with `[ThreadingDiagnoser]`). The stream is measured against MediatR's own
`IStreamRequest<T>` and `CreateStream`, enumerating all ten items on both sides. Some cells are `n/a`:
the concurrency and pipeline-depth sweeps are Rogue-only scaling checks, not comparisons.

## Allocation profile

Rogue's typed dispatch is designed for a zero-allocation concrete path. The published benchmark
exercises the **`ISender.Send<T>` interface path**, which boxes one `ValueTask<T>` by design (measured
48 B for a behavior-free `Send`). The 0-byte claim is on the generated concrete `Send_X` method and is
verified by the unit test `PipelineExecutorTests.Execute_NoBehaviors_ZeroAllocations` via
`GC.GetAllocatedBytesForCurrentThread` (asserting a 0-byte per-operation delta over 1000 iterations),
because that method is internal to the generated assembly and not reachable from a consumer benchmark.
The generated concrete fast path (`RogueDispatcher.Send{Request}`) is the fastest Rogue dispatch
(~30 ns) and adds no allocation of its own; any residual bytes there are the consumer's transient
handler resolution, not dispatch overhead. `bench/RESULTS.md` states this plainly — do not read the
published interface-path number as the concrete-path number.

## Validation engines

`InHouseValidationBenchmarks` in `bench/SkathIO.Rogue.Benchmarks.Validation` checks the same order
(a nested customer and three lines) with `SkathIO.Rogue.Validation`'s generated validator and with
FluentValidation 12's `Validate`, outside dispatch, on a valid order and on one with two broken lines.
These are committed results, from the full run in `bench/results/2026-12-01-415dfab/`:

| Method | Mean | Allocated |
|--------|-----:|----------:|
| FluentValidation, valid | 2,578 ns | 4,064 B |
| SkathIO.Rogue.Validation, valid | **32.0 ns** | **0 B** |
| FluentValidation, two broken lines | 5,892 ns | 8,512 B |
| SkathIO.Rogue.Validation, two broken lines | **306 ns** | **888 B** |

The generated validator is about 80 times faster on a valid order and allocates nothing; on the
broken order it is about 19 times faster with about a tenth of the allocation. The same run has the
validated `Send` through a FluentValidation behavior: Rogue 485.5 ns / 1.11 KB against MediatR
517.5 ns / 1.26 KB.

```bash
dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Validation -- --filter '*InHouseValidation*'
```

## Jobs: Rogue vs Hangfire

`bench/SkathIO.Rogue.Benchmarks.Jobs` enqueues N small jobs and waits until every one has run, against
Hangfire.InMemory 1.0.0 and Hangfire.SqlServer 1.8.25 (Hangfire.Core is LGPL-3.0, bench only, in no
shipped package). Hangfire enqueues one job at a time, since bulk enqueue is a Hangfire Pro
feature; Rogue is measured with `Enqueue` per job, with `EnqueueMany`, and with `EnqueueMany` plus `JobsOptions.ScopePerBatch`.
Allocation is process-wide for the whole operation, the worker included. These are committed results
from a ShortRun on .NET 11 in `bench/results/2026-12-01-415dfab/`.

**In-memory store, against Hangfire.InMemory**, time and allocation per job:

| Jobs | Hangfire | Rogue, `Enqueue` each | Rogue, `EnqueueMany` | Rogue, `EnqueueMany`, scope per batch |
|-----:|---------:|----------------------:|---------------------:|--------------------------------------:|
| 1,000   | 47.0 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **3.8 µs** / 1.4 KB | **3.6 µs** / **1.1 KB** |
| 10,000  | 52.0 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **4.3 µs** / 1.4 KB | **3.8 µs** / **1.1 KB** |
| 100,000 | 47.6 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **5.7 µs** / 1.4 KB | **4.9 µs** / **1.1 KB** |

At 100,000 jobs Rogue is 8 to 17 times faster than Hangfire.InMemory and allocates 22 to 34 times less.

**SQL Server store, against Hangfire.SqlServer, 1,000 jobs** (SQL Server 2022 in Docker):

| Method | Mean | Allocated | Ratio |
|--------|-----:|----------:|------:|
| Hangfire, `Enqueue` each | 2.92 min | 136.0 MB | 1.00 |
| Rogue, `Enqueue` each | **1.74 min** | **28.5 MB** | 0.60 |
| Rogue, `EnqueueMany` | **1.36 min** | **18.6 MB** | 0.47 |
| Rogue, `EnqueueMany`, scope per batch | **1.44 min** | **18.7 MB** | 0.50 |

On this laptop both frameworks wait on the spinning disk for every committed transaction, so these
times count commits per job more than CPU cost: Rogue finishes in about half Hangfire's time
and allocates a fifth to a seventh as much. Do not read 80 to 100 ms per job as Rogue's cost on an SSD
or a server. [`bench/RESULTS.md`](../bench/RESULTS.md#jobs-rogue-vs-hangfire) has the full setup,
error bands and caveats.

## Honesty: reporting where Rogue is not fastest

We commit to documenting — honestly and in the open — any realistic scenario where Rogue does **not**
win. This was originally the **notification fan-out**: before the fan-out optimization, Rogue was
~7% slower than MediatR at Publish N=5 and ~24% slower at N=20.

**That gap is now closed.** Making `IEventPublisher.Publish` generic over the event type removed the
per-handler wrapper, its closure, and a boxed enumerator, and caching the publisher plus a
telemetry-gated fast path removed the remaining per-call overhead — flipping both scenarios on both axes:

| Scenario | Rogue | MediatR |
|----------|-------|---------|
| Publish N=2 | **122.6 ns / 112 B** | 195.7 ns / 440 B |
| Publish N=5 | **245.2 ns / 208 B** | 382.9 ns / 872 B |
| Publish N=20 | **880.4 ns / 688 B** | 1,274.2 ns / 3,032 B |

As of the current baseline there is **no measured head-to-head scenario where MediatR beats Rogue**.
The honesty commitment stands regardless: if a future change (or a higher fan-out N) reintroduces a
loss, it must be reported here and in `bench/RESULTS.md` in the same plain terms. The superseded
"Rogue is slower" figures are retained verbatim in `bench/RESULTS.md` as the historical record and the
"before" baseline the optimization work improved on.

## CI regression gate

The `bench-smoke` CI job parses the BenchmarkDotNet report artifact and reports the measured
interface-path allocation for visibility, gating pass/fail on the committed contract in
`.bench/thresholds.json` (the concrete path's 0-byte promise, plus a dynamic interface-path allocation
ceiling). Wall-clock latency is recorded for visibility only — it is not a hard gate, because
shared-runner timing is unreliable.
