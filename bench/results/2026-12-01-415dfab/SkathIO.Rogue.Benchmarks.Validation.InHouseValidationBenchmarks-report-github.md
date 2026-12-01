```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 0.80GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.34 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                   | Mean        | Error     | StdDev     | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |------------:|----------:|-----------:|------------:|------:|--------:|-------:|----------:|------------:|
| FluentValidation_Valid   | 2,577.99 ns | 51.413 ns | 133.630 ns | 2,520.81 ns |  1.00 |    0.00 | 1.2932 |    4064 B |        1.00 |
| RogueValidation_Valid    |    31.95 ns |  0.504 ns |   0.471 ns |    31.81 ns |  0.01 |    0.00 |      - |         - |        0.00 |
| FluentValidation_Invalid | 5,892.29 ns | 35.830 ns |  31.763 ns | 5,885.57 ns |  2.29 |    0.11 | 2.7084 |    8512 B |        2.09 |
| RogueValidation_Invalid  |   305.77 ns |  2.814 ns |   2.632 ns |   304.87 ns |  0.12 |    0.01 | 0.2828 |     888 B |        0.22 |
