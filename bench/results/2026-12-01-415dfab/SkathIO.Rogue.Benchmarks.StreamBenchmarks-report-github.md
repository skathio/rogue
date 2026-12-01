```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                       | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Rogue_CreateStream_10Items   | 410.1 ns |  6.49 ns |  5.76 ns |  1.00 |    0.00 | 0.1068 |     336 B |        1.00 |
| MediatR_CreateStream_10Items | 689.7 ns | 13.19 ns | 12.34 ns |  1.68 |    0.04 | 0.1879 |     592 B |        1.76 |
