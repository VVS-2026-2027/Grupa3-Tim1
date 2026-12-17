```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.19044.7943/21H2/November2021Update)
Unknown processor
.NET SDK 11.0.101
  [Host]     : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v3
  Job-HVPYUO : .NET 9.0.23 (9.0.23, 9.0.2326.52216), X64 RyuJIT x86-64-v3

InvocationCount=256  IterationCount=20  LaunchCount=1
WarmupCount=12

```
| Method | Mean     | Error     | StdDev    | Ratio | Gen0     | Gen1    | Allocated  | Alloc Ratio |
|------- |---------:|----------:|----------:|------:|---------:|--------:|-----------:|------------:|
| Index  | 6.855 ms | 0.0575 ms | 0.0662 ms |  1.00 | 222.6563 | 66.4063 | 1841.76 KB |        1.00 |
| Index1 | 4.013 ms | 0.0352 ms | 0.0406 ms |  0.59 | 125.0000 | 31.2500 | 1046.23 KB |        0.57 |
| Index2 | 1.401 ms | 0.0164 ms | 0.0189 ms |  0.20 |  39.0625 |  7.8125 |  349.63 KB |        0.19 |
| Index3 | 1.138 ms | 0.0135 ms | 0.0156 ms |  0.17 |  27.3438 |  3.9063 |  236.45 KB |        0.13 |
| Index4 | 1.119 ms | 0.0144 ms | 0.0165 ms |  0.16 |  27.3438 |  3.9063 |  236.85 KB |        0.13 |
