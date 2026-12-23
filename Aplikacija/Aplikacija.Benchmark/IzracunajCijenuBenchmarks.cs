using System;
using Aplikacija.Models;
using BenchmarkDotNet.Attributes;

namespace Aplikacija.Benchmark;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 5, iterationCount: 20)]
public class IzracunajCijenuBenchmarks
{
    private readonly PricingService servis = new PricingService();
    private readonly DateTime pocetak = new DateTime(2026, 5, 4, 8, 30, 0);
    private DateTime kraj;

    [Params(true, false)]
    public bool Clan { get; set; }

    [Params(3, 720)]
    public int Sati { get; set; }

    [GlobalSetup]
    public void Pripremi() => kraj = pocetak.AddHours(Sati);

    [Benchmark(Baseline = true)]
    public double Prosirena() => servis.IzracunajCijenu(pocetak, kraj, 10, Clan);

    [Benchmark]
    public double Verzija1() => servis.IzracunajCijenu1(pocetak, kraj, 10, Clan);

    [Benchmark]
    public double Verzija2() => servis.IzracunajCijenu2(pocetak, kraj, 10, Clan);

    [Benchmark]
    public double Verzija3() => servis.IzracunajCijenu3(pocetak, kraj, 10, Clan);

    [Benchmark]
    public double Verzija4() => servis.IzracunajCijenu4(pocetak, kraj, 10, Clan);
}