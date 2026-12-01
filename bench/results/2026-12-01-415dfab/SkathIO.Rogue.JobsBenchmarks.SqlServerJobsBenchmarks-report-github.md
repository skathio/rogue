```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 0.80GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 2.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                 | Jobs | Mean    | Error    | StdDev   | Ratio | RatioSD | Gen0       | Gen1      | Allocated | Alloc Ratio |
|--------------------------------------- |----- |--------:|---------:|---------:|------:|--------:|-----------:|----------:|----------:|------------:|
| Hangfire_EnqueueEach_AndRun            | 1000 | 2.915 m | 6.5902 m | 0.3612 m |  1.00 |    0.00 | 46000.0000 | 3000.0000 | 135.99 MB |        1.00 |
| Rogue_EnqueueEach_AndRun               | 1000 | 1.741 m | 2.3498 m | 0.1288 m |  0.60 |    0.08 |  9000.0000 |         - |  28.49 MB |        0.21 |
| Rogue_EnqueueMany_AndRun               | 1000 | 1.363 m | 0.8906 m | 0.0488 m |  0.47 |    0.05 |  6000.0000 |         - |  18.61 MB |        0.14 |
| Rogue_EnqueueMany_ScopePerBatch_AndRun | 1000 | 1.440 m | 1.6354 m | 0.0896 m |  0.50 |    0.06 |  6000.0000 |         - |  18.69 MB |        0.14 |
