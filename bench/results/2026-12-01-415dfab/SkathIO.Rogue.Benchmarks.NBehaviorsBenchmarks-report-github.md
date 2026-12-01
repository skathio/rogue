```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                          | Mean     | Error   | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |---------:|--------:|---------:|------:|--------:|-------:|----------:|------------:|
| Rogue_1Behavior                 | 346.5 ns | 5.65 ns |  5.55 ns |  1.00 |    0.00 | 0.2651 |     832 B |        1.00 |
| Rogue_3Behaviors                | 343.9 ns | 6.86 ns | 13.85 ns |  0.99 |    0.04 | 0.2651 |     832 B |        1.00 |
| Rogue_5Behaviors                | 342.2 ns | 2.83 ns |  2.36 ns |  0.99 |    0.02 | 0.2651 |     832 B |        1.00 |
| Rogue_1Behavior_Chain_Concrete  | 296.1 ns | 2.86 ns |  2.53 ns |  0.85 |    0.01 | 0.2651 |     832 B |        1.00 |
| Rogue_3Behaviors_Chain_Concrete | 298.2 ns | 2.50 ns |  2.22 ns |  0.86 |    0.01 | 0.2651 |     832 B |        1.00 |
| Rogue_5Behaviors_Chain_Concrete | 302.4 ns | 2.75 ns |  2.29 ns |  0.87 |    0.01 | 0.2651 |     832 B |        1.00 |
