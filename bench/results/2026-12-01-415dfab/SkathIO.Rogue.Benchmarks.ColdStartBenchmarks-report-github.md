```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 24.04.5 LTS (Noble Numbat)
Intel Core i7-6700HQ CPU 2.60GHz (Max: 2.70GHz) (Skylake), 1 CPU, 8 logical and 4 physical cores
Memory: 15.5 GB Total, 3.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method            | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0     | Allocated | Alloc Ratio |
|------------------ |----------:|---------:|---------:|------:|--------:|---------:|----------:|------------:|
| Rogue_ColdStart   |  22.44 μs | 0.282 μs | 0.220 μs |  1.00 |    0.00 |   8.4839 |  26.03 KB |        1.00 |
| MediatR_ColdStart | 416.15 μs | 8.108 μs | 7.187 μs | 18.55 |    0.36 | 200.6836 | 614.77 KB |       23.61 |
