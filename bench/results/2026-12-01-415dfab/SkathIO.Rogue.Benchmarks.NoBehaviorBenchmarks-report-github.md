```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                    | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Rogue_NoBehavior          |  86.11 ns | 1.660 ns | 1.776 ns |  1.00 |    0.00 | 0.0153 |      48 B |        1.00 |
| Rogue_NoBehavior_Concrete |  31.66 ns | 0.166 ns | 0.147 ns |  0.37 |    0.01 | 0.0153 |      48 B |        1.00 |
| MediatR_NoBehavior        | 105.58 ns | 0.471 ns | 0.393 ns |  1.23 |    0.02 | 0.0688 |     216 B |        4.50 |
