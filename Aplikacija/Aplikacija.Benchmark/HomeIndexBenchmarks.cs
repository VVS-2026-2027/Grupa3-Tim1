using Aplikacija.Controllers;
using Aplikacija.Models;
using Aplikacija.Tests.Helpers;
using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Aplikacija.Benchmark;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 12, iterationCount: 20, invocationCount: 256)]
public class HomeIndexBenchmarks
{
    private TestBaza baza = null!;

    [GlobalSetup]
    public void Pripremi()
    {
        baza = new TestBaza();
        var sada = DateTime.Now;
        var podaci = new List<object>
        {
            TestObjekti.Uloga("User"), TestObjekti.Uloga("Employee"), TestObjekti.Uloga("Administrator"),
            TestObjekti.DodjelaUloge("u1", "Administrator"),
            new LoyaltyProgram { KorisnikId = "u1", UkupniBodovi = 75 }
        };

        // 50 neaktivnih članarina, od toga 40 u ulozi User i 10 u ulozi Employee.
        for (int i = 1; i <= 100; i++)
        {
            string id = $"u{i}";
            podaci.Add(TestObjekti.NoviKorisnik(id, clanarinaAktivna: i % 2 != 0));
            podaci.Add(TestObjekti.DodjelaUloge(id, i % 5 == 0 ? "Employee" : "User"));
        }

        // Nema brisanja između poziva. Isti skup podataka ostaje u otvorenoj SQLite bazi.
        for (int i = 1; i <= 12; i++)
        {
            podaci.Add(new Takmicenje { Naziv = $"T{i}", Igra = "CS2", Datum = sada.Date.AddDays(i) });
            podaci.Add(TestObjekti.Uredjaj("PC", i));
            podaci.Add(new Sesija
            {
                Id = i, UredjajId = i, KorisnikId = $"u{i}", Status = StatusSesije.Aktivna,
                VrijemePocetka = sada.AddHours(-2), VrijemeZavrsetka = sada.AddHours(2)
            });
            podaci.Add(new Narudzba
            {
                KorisnikId = $"u{i}", SesijaId = i, Proizvod = "Čaj", VrijemeSlanja = sada.AddMinutes(-i)
            });
        }

        baza.Dodaj(podaci.ToArray());
    }

    // Svaki zahtjev ima vlastiti EF kontekst, Identity i ViewData.
    private async Task<IActionResult> Izvrsi(Func<HomeController, Task<IActionResult>> akcija)
    {
        using var kontekst = baza.NoviKontekst();
        using var manager = TestObjekti.NapraviUserManager(kontekst);
        using var kontroler = new HomeController(kontekst, manager, null!, null!, null!)
        {
            ControllerContext = TestObjekti.KontekstKontrolera(
                TestObjekti.Principal("u1", "Administrator", "User"))
        };

        return await akcija(kontroler);
    }

    [Benchmark(Baseline = true)]
    public Task<IActionResult> Index() => Izvrsi(c => c.Index());

    [Benchmark]
    public Task<IActionResult> Index1() => Izvrsi(c => c.Index1());

    [Benchmark]
    public Task<IActionResult> Index2() => Izvrsi(c => c.Index2());

    [Benchmark]
    public Task<IActionResult> Index3() => Izvrsi(c => c.Index3());

    [Benchmark]
    public Task<IActionResult> Index4() => Izvrsi(c => c.Index4());

    [GlobalCleanup]
    public void Zatvori() => baza.Dispose();
}
