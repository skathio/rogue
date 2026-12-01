```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                      | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Rogue_SendObject_1Handler   |  79.44 ns | 1.431 ns | 1.470 ns |  1.00 |    0.00 | 0.0153 |      48 B |        1.00 |
| MediatR_SendObject          | 128.28 ns | 2.425 ns | 2.268 ns |  1.62 |    0.04 | 0.0918 |     288 B |        6.00 |
| Rogue_SendObject_25Handlers |  75.65 ns | 1.071 ns | 0.895 ns |  0.95 |    0.02 | 0.0153 |      48 B |        1.00 |
