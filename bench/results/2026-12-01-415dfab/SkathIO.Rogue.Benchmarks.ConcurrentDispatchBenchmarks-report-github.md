```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method         | Concurrency | Mean        | Error     | StdDev    | Median      | Gen0    | Completed Work Items | Lock Contentions | Allocated |
|--------------- |------------ |------------:|----------:|----------:|------------:|--------:|---------------------:|-----------------:|----------:|
| **ConcurrentSend** | **1**           |    **888.1 ns** |  **17.68 ns** |  **49.00 ns** |    **870.1 ns** |  **0.8154** |                    **-** |                **-** |    **2.5 KB** |
| **ConcurrentSend** | **4**           |  **3,119.9 ns** |  **18.07 ns** |  **14.11 ns** |  **3,119.8 ns** |  **3.0861** |                    **-** |                **-** |   **9.46 KB** |
| **ConcurrentSend** | **8**           |  **6,462.5 ns** |  **58.79 ns** |  **52.11 ns** |  **6,465.8 ns** |  **6.1111** |                    **-** |                **-** |  **18.74 KB** |
| **ConcurrentSend** | **16**          | **13,244.4 ns** | **127.09 ns** | **112.66 ns** | **13,252.2 ns** | **12.1765** |                    **-** |                **-** |   **37.3 KB** |
