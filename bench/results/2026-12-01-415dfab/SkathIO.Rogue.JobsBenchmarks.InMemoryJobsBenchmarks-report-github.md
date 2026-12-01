```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 0.80GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 2.12 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                 | Jobs   | Mean         | Error         | StdDev      | Ratio | Gen0         | Gen1       | Gen2      | Allocated  | Alloc Ratio |
|--------------------------------------- |------- |-------------:|--------------:|------------:|------:|-------------:|-----------:|----------:|-----------:|------------:|
| **Hangfire_EnqueueEach_AndRun**            | **1000**   |    **46.977 ms** |    **11.3075 ms** |   **0.6198 ms** |  **1.00** |   **10666.6667** |   **111.1111** |         **-** |   **36.81 MB** |        **1.00** |
| Rogue_EnqueueEach_AndRun               | 1000   |     2.923 ms |     1.8454 ms |   0.1012 ms |  0.06 |     281.2500 |    46.8750 |   27.3438 |    1.67 MB |        0.05 |
| Rogue_EnqueueMany_AndRun               | 1000   |     3.813 ms |     3.2919 ms |   0.1804 ms |  0.08 |     234.3750 |    50.7813 |   35.1563 |    1.39 MB |        0.04 |
| Rogue_EnqueueMany_ScopePerBatch_AndRun | 1000   |     3.555 ms |     0.6422 ms |   0.0352 ms |  0.08 |     183.5938 |    58.5938 |   39.0625 |    1.09 MB |        0.03 |
|                                        |        |              |               |             |       |              |            |           |            |             |
| **Hangfire_EnqueueEach_AndRun**            | **10000**  |   **519.666 ms** |   **438.5695 ms** |  **24.0395 ms** |  **1.00** |  **107000.0000** |  **1000.0000** |         **-** |  **367.83 MB** |        **1.00** |
| Rogue_EnqueueEach_AndRun               | 10000  |    29.209 ms |    20.3847 ms |   1.1174 ms |  0.06 |    2812.5000 |   468.7500 |  312.5000 |   16.69 MB |        0.05 |
| Rogue_EnqueueMany_AndRun               | 10000  |    42.704 ms |    59.0052 ms |   3.2343 ms |  0.08 |    2583.3333 |  1000.0000 |  500.0000 |   13.84 MB |        0.04 |
| Rogue_EnqueueMany_ScopePerBatch_AndRun | 10000  |    37.751 ms |     0.6164 ms |   0.0338 ms |  0.07 |    1857.1429 |   857.1429 |  214.2857 |   10.85 MB |        0.03 |
|                                        |        |              |               |             |       |              |            |           |            |             |
| **Hangfire_EnqueueEach_AndRun**            | **100000** | **4,763.029 ms** | **2,155.9546 ms** | **118.1751 ms** |  **1.00** | **1075000.0000** | **21000.0000** |         **-** | **3681.46 MB** |        **1.00** |
| Rogue_EnqueueEach_AndRun               | 100000 |   288.479 ms |    39.1843 ms |   2.1478 ms |  0.06 |   29000.0000 |  5500.0000 | 1000.0000 |  166.63 MB |        0.05 |
| Rogue_EnqueueMany_AndRun               | 100000 |   574.971 ms | 1,323.6161 ms |  72.5519 ms |  0.12 |   36000.0000 |  6000.0000 | 1000.0000 |     137 MB |        0.04 |
| Rogue_EnqueueMany_ScopePerBatch_AndRun | 100000 |   493.823 ms | 1,372.0059 ms |  75.2043 ms |  0.10 |   26000.0000 |  6000.0000 | 1000.0000 |  107.06 MB |        0.03 |
