```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                      | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Rogue_Publish_N2            |   122.6 ns |  0.87 ns |  0.73 ns |  1.00 |    0.00 | 0.0355 |     112 B |        1.00 |
| MediatR_Publish_N2          |   195.7 ns |  3.88 ns |  5.57 ns |  1.60 |    0.05 | 0.1402 |     440 B |        3.93 |
| Rogue_Publish_N5            |   245.2 ns |  4.79 ns |  6.06 ns |  2.00 |    0.05 | 0.0663 |     208 B |        1.86 |
| MediatR_Publish_N5          |   382.9 ns |  7.61 ns | 11.62 ns |  3.12 |    0.09 | 0.2780 |     872 B |        7.79 |
| Rogue_Publish_N20_Honesty   |   880.4 ns | 16.94 ns | 19.51 ns |  7.18 |    0.16 | 0.2193 |     688 B |        6.14 |
| MediatR_Publish_N20_Honesty | 1,274.2 ns |  7.93 ns |  6.62 ns | 10.39 |    0.08 | 0.9651 |    3032 B |       27.07 |
