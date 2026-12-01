# SkathIO.Rogue — Benchmark Results

Measured comparison of SkathIO.Rogue against MediatR, plus Rogue-only scaling checks. Numbers come
from committed BenchmarkDotNet runs; the raw per-class artifacts live under `bench/results/<date>-<sha>/`.

## Methodology

- **Harness:** BenchmarkDotNet 0.16.0-preview.2, default job (BenchmarkDotNet picks the warmup and
  iteration counts until the result is stable; no `--job short`). A preview, because 0.15.8, the
  latest stable release, does not run on .NET 11.
- **SDK / runtime:** .NET 11.0.100 SDK, .NET 11.0.0 runtime (X64 RyuJIT x86-64-v3).
- **Hardware / OS:** a laptop, an Intel Core i7-6700HQ (Skylake, 2.60 GHz, 4 physical / 8 logical
  cores), Ubuntu 24.04.5 LTS. Its Docker data, and so the SQL Server database used by the jobs
  benchmarks, sit on a spinning disk (7,200 rpm), not an SSD. BenchmarkDotNet could not raise its
  process priority (no permission), so other work on the laptop can show in the times.
- **Competitor:** MediatR 12.5.0 (Apache-2.0). Comparison-only; not a runtime dependency of any
  package. Held below v13 deliberately (MediatR 13+ moved to a commercial license) — see
  [governance](../docs/governance.md#dependency-policy).
- **Raw artifacts:** `bench/results/2026-12-01-415dfab/`, the 3.0.0 baseline: a full (non-ShortRun)
  run of every class in `bench/SkathIO.Rogue.Benchmarks` and `bench/SkathIO.Rogue.Benchmarks.Validation`
  at commit `415dfab`, on .NET 11. The 2.0.0 baseline, the same suites on .NET 10
  (`bench/results/2026-11-22-696836e/`, with the stream benchmark rerun in
  `bench/results/2026-11-22-ed39edf/`), and earlier
  baselines (`2026-07-13-1bb0b86`, `2026-06-19-cb81a30`, `2026-06-20-a734d6f`, etc.) are retained
  for history. For the jobs benchmarks, see [Jobs and validation](#jobs-and-validation) below.
- **Reproduce:**

  ```bash
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks -- --filter '*'
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Validation -- --filter '*'
  ```

  The full core suite took 12 minutes on this laptop and the validation suite 3. Add `--job short`
  for a quicker, noisier sweep.

  The validation comparison lives in a separate project deliberately — referencing
  `SkathIO.Rogue.Validation.FluentValidation` from the shared benchmark project would auto-weave
  `ValidationBehavior<,>` into every request in that compilation (the same open-generic-behavior
  scan documented in the [behaviors guide](../docs/behaviors.md#auto-discovery-from-referenced-assemblies)),
  silently perturbing the zero-alloc benchmarks above.

> The error bands of this full run are a few percent of the mean; the earlier ShortRun baselines had
> much wider ones. Allocation counts (deterministic, from `[MemoryDiagnoser]`) are exact either way.
> Earlier pre-optimization baselines are preserved in git history and summarized in the
> [CHANGELOG](../CHANGELOG.md).

## Results — Rogue vs MediatR

Mean wall-clock and allocated bytes per operation. Lower is better. **Bold** marks the winner per row.

| # | Scenario | Rogue | MediatR | Verdict |
|---|----------|-------|---------|---------|
| 1 | NoBehavior `Send` (typed, 0 behaviors), `ISender` path | **86.11 ns** / **48 B** | 105.58 ns / 216 B | Rogue faster + fewer B |
| 1c | NoBehavior, generated concrete path (`SendPingRequest`) | **31.66 ns** / 48 B | n/a | Rogue-only fast lane |
| 2 | Cold-start (first dispatch incl. DI build) | **22.44 µs** / **26.03 KB** | 416.15 µs / 614.77 KB | **Rogue ~18.6×** (no runtime scan) |
| 3 | Object-path (untyped `Send(object)`, 1 handler) | **79.44 ns** / **48 B** | 128.28 ns / 288 B | Rogue faster + fewer B |
| 3b | Object-path at 25 handler types | 75.65 ns / 48 B | n/a | O(1) scaling (1 vs 25 within noise) |
| 4 | Publish — 2 event handlers | **122.6 ns** / **112 B** | 195.7 ns / 440 B | Rogue faster + fewer B |
| 5 | Publish — 5 event handlers | **245.2 ns** / **208 B** | 382.9 ns / 872 B | Rogue faster + fewer B |
| 6 | Publish — 20 event handlers | **880.4 ns** / **688 B** | 1,274.2 ns / 3,032 B | Rogue faster + fewer B |
| 7 | CreateStream (10 items, enumerated) | **410.1 ns** / **336 B** | 689.7 ns / 592 B | Rogue faster + fewer B |
| 8 | Validated `Send` (real `FluentValidation` rule, valid payload, steady-state) | **485.5 ns** / **1.11 KB** | 517.5 ns / 1.26 KB | Rogue faster + fewer B |

As ratios of MediatR's figure to Rogue's: cold start ~18.6× faster with 24× less allocated; typed
`Send` 1.2× faster with 4.5× less allocated (216 B against 48 B); untyped `Send` 1.6× faster; publish
to 2 handlers 1.6× faster, to 5 handlers 1.6× faster, and to 20 handlers 1.4× faster with 4.4× less
allocated; a 10-item stream 1.7× faster with 1.8× less allocated.

Across the currently-measured head-to-head scenarios, Rogue meets or beats MediatR on **both** wall-clock
and allocation, plus the structural ~18.6× cold-start lead. The 2.0.0 run on .NET 10 measured that
lead as ~20.7× (20.02 µs against 414.24 µs). Most allocations are slightly lower on .NET 11 than on
.NET 10: a typed `Send` is unchanged for Rogue at 48 B and down from 224 B to 216 B for MediatR, and
Rogue's behavior chain is down from 872 B to 832 B, its stream from 344 B to 336 B and its validated
`Send` from 1.13 KB to 1.11 KB. MediatR's cold start is the exception, up from 611.51 KB to
614.77 KB.

Row 8 (added in 1.1.0) is a head-to-head with a real `FluentValidation` behavior in the
pipeline on both sides (Rogue's `ValidationBehavior<,>` vs. a hand-rolled MediatR
`IPipelineBehavior<,>` using the same validator and rule, matching semantics as closely as possible
— MediatR has no built-in validation). This is the scenario 1.1.0's DI-lifetime fix is about: a
pipeline behavior with a Scoped dependency (`IValidator<T>`), exercised at steady state with a
valid payload (the throwing/invalid path is deliberately not benchmarked —
exception-path costs are not representative under BenchmarkDotNet).

## Allocation note

Rogue's typed dispatch is designed for a zero-allocation concrete path:

- The published `ISender.Send<T>` interface path boxes exactly one `ValueTask<T>` by design (**48 B**).
- The generated concrete path (`RogueDispatcher.Send{Request}`) adds **0 B** of its own — the residual
  48 B in row 1c is the consumer's choice to register the handler as `Transient` (a fresh instance per
  dispatch), not dispatch overhead. The 0-byte dispatch core is verified by a unit test asserting a
  0-byte per-operation delta over 1000 iterations via `GC.GetAllocatedBytesForCurrentThread`.

Do not read the published interface-path number as the concrete-path number.

## Where Rogue is not the fastest

We commit to documenting any realistic scenario where Rogue does **not** win. As of this baseline, there
is **no measured head-to-head scenario where MediatR beats Rogue** — including the notification fan-out
(N = 2 / 5 / 20), which an earlier release lost on time and which the fan-out rewrite closed on both
axes. If a future change (or a higher fan-out N) reintroduces a loss, it will be reported here in the
same plain terms.

## Rogue-only scaling checks

These have no MediatR equivalent and must not be read as comparisons.

**Pipeline-depth scaling.** Dispatching with N = 1 / 3 / 5 closed pipeline behaviors, latency is flat
across depth (no per-behavior heap growth) and allocation is flat at 832 B:

| Family | N=1 | N=3 | N=5 | Allocated |
|--------|----:|----:|----:|----------:|
| `ISender.Send` | 346.5 ns | 343.9 ns | 342.2 ns | 832 B |
| concrete path (`SendChainPingRequest`) | 296.1 ns | 298.2 ns | 302.4 ns | 832 B |

The 832 B is honest: the statically-typed behavior chain removes the per-call pipeline-state boxing, but
each chain link's forwarding lambda plus the transient handler/behavior instances still allocate.

**Concurrency.** Concurrent `Send` across N held DI scopes via `Task.WhenAll`
(`[ThreadingDiagnoser]` + `[MemoryDiagnoser]`):

| Concurrency | Mean | Allocated | Lock Contentions |
|------------:|-----:|----------:|-----------------:|
| 1  |    888.1 ns |  2.50 KB | 0 |
| 4  |  3,119.9 ns |  9.46 KB | 0 |
| 8  |  6,462.5 ns | 18.74 KB | 0 |
| 16 | 13,244.4 ns | 37.30 KB | 0 |

Latency and allocation scale linearly, with **zero lock contention** at every level — the generated
dispatcher holds no shared mutable state.

## Jobs and validation

The jobs benchmarks come from a local ShortRun of every class in `bench/SkathIO.Rogue.Benchmarks.Jobs`
on 2026-12-01, on .NET 11. Their raw BenchmarkDotNet reports (GitHub Markdown, CSV and HTML for each
class) are in `bench/results/2026-12-01-415dfab/`, next to the full run of the core and validation
suites the validation tables below come from. The earlier jobs ShortRun on .NET 10, from
2026-11-21, stays committed in `bench/results/2026-11-21-284630b/` for history.

- **Machine:** a laptop, an MSI GE72VR 6RF: Intel Core i7-6700HQ (Skylake, 2.60 GHz, 4 physical /
  8 logical cores), 15 GiB of RAM as the OS reports it, Ubuntu 24.04.5 LTS. The Docker data, and so
  the SQL Server database files, are on its spinning disk (HGST HTS721010A9E630, 7,200 rpm), not on
  an SSD.
- **SDK / runtime:** .NET 11.0.100 SDK, .NET 11.0.0 runtime (X64 RyuJIT x86-64-v3), BenchmarkDotNet
  0.16.0-preview.2, ShortRun job (3 iterations, 3 warmup, 1 launch). BenchmarkDotNet could not raise its process
  priority (no permission), so other work on the laptop can show in the times.
- **Code:** commit `415dfab`.
- **Baselines:** Hangfire.InMemory 1.0.0 and Hangfire.SqlServer 1.8.25 (Hangfire.Core LGPL-3.0, bench
  only, in no shipped package). SQL Server 2022 (16.0.4325.4, image
  `mcr.microsoft.com/mssql/server:2022-latest`) in a local Docker container. Both frameworks use the
  same database, each in a schema of its own, and Hangfire uses the SQL Server settings its
  documentation recommends.
- **Reproduce:**

  ```bash
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Jobs -- --filter '*InMemoryJobsBenchmarks*' --job short
  ROGUE_BENCH_SQLSERVER='Server=…;Database=…;User Id=…;Password=…;TrustServerCertificate=True' \
    dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Jobs -- --filter '*SqlServerJobsBenchmarks*' --job short
  dotnet run -c Release --project bench/SkathIO.Rogue.Benchmarks.Validation -- --filter '*' --job short
  ```

  Give the SQL Server run an empty database. Jobs left over from an interrupted run are picked up
  by the next one and break its job count.

### Jobs: Rogue vs Hangfire

Each operation enqueues N small jobs and waits until every one has run, with the storage and worker
started once per benchmark at their defaults. Hangfire enqueues one job at a time, because it has no
bulk enqueue outside Hangfire Pro. Rogue is measured with one `Enqueue` per job, with one
`EnqueueMany`, and with `EnqueueMany` plus one service scope per claimed batch. Allocation is
process-wide for the whole operation, the worker included.

**In-memory store, against Hangfire.InMemory.** Time and allocation per job:

| Jobs | Hangfire | Rogue, `Enqueue` each | Rogue, `EnqueueMany` | Rogue, `EnqueueMany`, scope per batch |
|-----:|---------:|----------------------:|---------------------:|--------------------------------------:|
| 1,000   | 47.0 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **3.8 µs** / 1.4 KB | **3.6 µs** / **1.1 KB** |
| 10,000  | 52.0 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **4.3 µs** / 1.4 KB | **3.8 µs** / **1.1 KB** |
| 100,000 | 47.6 µs / 37.7 KB | **2.9 µs** / 1.7 KB | **5.7 µs** / 1.4 KB | **4.9 µs** / **1.1 KB** |

At 100,000 jobs Hangfire.InMemory took 4.76 s and allocated 3.60 GB. Rogue took 0.29 to 0.57 s
and allocated 107 to 167 MB: 8 to 17 times faster, with 22 to 34 times less allocated. One `Enqueue`
per job is now Rogue's fastest path in memory, 16 to 18 times faster than Hangfire.InMemory at every
size (2.9 µs against 47.0 to 52.0 µs per job). In the 2026-11-21 run, on .NET 10 and before the
wake-up fix described below, it was the slowest of the three. Per job, Rogue with `EnqueueMany` and
a scope per batch is 13× faster than Hangfire.InMemory at 1,000 jobs (3.6 µs against 47.0 µs),
13.8× faster at 10,000 and 9.6× faster at 100,000. `EnqueueMany` with a scope per batch still allocates least,
34× less than Hangfire.InMemory (1.1 KB against 37.7 KB). The 100,000-job `EnqueueMany` rows have
wide error bands (ShortRun).

**SQL Server store, against Hangfire.SqlServer, 1,000 jobs.** Mean per operation and allocated:

| Method | Mean | Per job | Allocated | Ratio |
|--------|-----:|--------:|----------:|------:|
| Hangfire, `Enqueue` each | 2.92 min | 175 ms | 136.0 MB | 1.00 |
| Rogue, `Enqueue` each | **1.74 min** | 104 ms | **28.5 MB** | 0.60 |
| Rogue, `EnqueueMany` | **1.36 min** | 82 ms | **18.6 MB** | 0.47 |
| Rogue, `EnqueueMany`, scope per batch | **1.44 min** | 86 ms | **18.7 MB** | 0.50 |

On this laptop both frameworks are bound by the disk: every committed transaction waits for the
spinning disk, so these times say more about how many commits each framework makes per job than
about its own CPU cost. Rogue finishes in about half Hangfire's time: with `EnqueueMany` and a scope per batch it is
2× faster (1.44 min against 2.92 min) and allocates 7× less (18.7 MB against 136.0 MB). Bulk enqueue helps
less than in memory because, at this size, each job's claim and completion still wait on the disk.
Expect much shorter times on an SSD or a server, and do not read 80 to 100 ms per job as Rogue's cost on
real hardware. The error bands are wide (ShortRun, 3 iterations of minutes each). Allocation counts
everything the process allocated during an operation, so a longer operation also counts more
background polling.

The SQL Server class runs 1,000 jobs only. On this disk one Hangfire operation of 1,000 jobs took
about 3 minutes, so 10,000 and 100,000 would have taken hours to days for each benchmark.

**Exceptions on the one-at-a-time path.** In the 2026-11-21 run, BenchmarkDotNet counted
first-chance exceptions during Rogue's `Enqueue`-each benchmarks: about one per job on SQL Server
and about 0.3 per job in memory (none with `EnqueueMany`). They came from the worker's wake-up
signal: `JobSignal.Pulse()` caught the `SemaphoreFullException` that `SemaphoreSlim.Release()`
throws when a wake-up is already pending. `Pulse()` now releases only when no wake-up is pending,
so it throws nothing. The 2026-12-01 run above is the first committed run of that code, and also the
first on .NET 11, so the two changes are not measured apart: in memory, `Enqueue`-each took 2.9 µs per
job, against 5.0 to 6.7 µs in the 2026-11-21 run. This run was not made with `--exceptions`.

### Validation

From the full run in `bench/results/2026-12-01-415dfab/`, on .NET 11.

**Generated validation against FluentValidation, without dispatch** (`InHouseValidationBenchmarks`).
The same order, with a nested customer and three lines, checked by SkathIO.Rogue.Validation's
generated method and by FluentValidation 12's `Validate`:

| Scenario | FluentValidation | SkathIO.Rogue.Validation | Verdict |
|----------|-----------------:|-------------------------:|---------|
| Valid order | 2,578 ns / 4,064 B | **32.0 ns** / **0 B** | about 80 times faster, allocates nothing |
| Order with two broken lines | 5,892 ns / 8,512 B | **306 ns** / **888 B** | about 19 times faster, 10 times less allocated |

**Validated `Send`, Rogue against MediatR** (`ValidationBenchmarks`). The same FluentValidation rule
runs as a pipeline behavior on both sides, on a valid payload:

| Method | Mean | Allocated |
|--------|-----:|----------:|
| Rogue, `ValidationBehavior<,>` | **485.5 ns** | **1.11 KB** |
| MediatR, hand-written validation behavior | 517.5 ns | 1.26 KB |

These are row 8 of the table above: Rogue is about 6% faster, with standard deviations of 6 ns on
both sides. The 2.0.0 run on .NET 10 measured 521.4 ns against 543.8 ns, a 4% lead; the allocation
gap is unchanged.