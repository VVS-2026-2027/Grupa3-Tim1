using System.Diagnostics;
using System.Reflection;
using Aplikacija.Controllers;
using Aplikacija.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Aplikacija.Benchmark;

// Posebno pokretanje bez BenchmarkDotNeta, tako da brojanje ne utiče na mjerenje vremena.
internal static class HomeIndexProvjera
{
    public static async Task PokreniAsync()
    {
        var b = new HomeIndexBenchmarks();
        b.Pripremi();
        try
        {
            using var brojac = new BrojacNaredbi();
            using var pretplata = DiagnosticListener.AllListeners.Subscribe(brojac);
            Func<Task<IActionResult>>[] pozivi = [b.Index, b.Index1, b.Index2, b.Index3, b.Index4];
            foreach (var poziv in pozivi)
            {
                brojac.Broj = 0;
                var rezultat = (ViewResult)await poziv();
                string naziv = poziv.Method.Name;
                var metoda = typeof(HomeController).GetMethod(naziv)!;
                bool nonAction = metoda.IsDefined(typeof(NonActionAttribute));
                var podaci = rezultat.ViewData;
                var cekaju = (List<Korisnik>)podaci["PendingUsers"]!;
                var narudzbe = (List<Narudzba>)podaci["AktivneNarudzbe"]!;
                var turniri = (List<Takmicenje>)podaci["Takmicenja"]!;

                var ocekivani = Enumerable.Range(1, 100).Where(i => i % 2 == 0 && i % 5 != 0);
                if (nonAction != (naziv != nameof(HomeController.Index))
                    || !cekaju.Select(k => k.Id).Order().SequenceEqual(ocekivani.Select(i => $"u{i}").Order())
                    || !narudzbe.Select(n => n.Sesija.Uredjaj.Id).SequenceEqual(Enumerable.Range(1, 10))
                    || !turniri.Select(t => t.Naziv).SequenceEqual(Enumerable.Range(1, 10).Select(i => $"T{i}"))
                    || podaci["ClanarinaAktivna"] is not true || podaci["ImaAktivnuSesiju"] is not true
                    || podaci["LoyaltyPoints"] is not 75 || brojac.Broj == 0)
                    throw new InvalidOperationException($"Neuspješna provjera metode {naziv}.");

                Console.WriteLine($"{naziv}: SQL={brojac.Broj}, NonAction={nonAction}, pending={cekaju.Count}, " +
                    $"membership={podaci["ClanarinaAktivna"]}, points={podaci["LoyaltyPoints"]}, " +
                    $"session={podaci["ImaAktivnuSesiju"]}, orders={narudzbe.Count}, tournaments={turniri.Count}");
            }
        }
        finally
        {
            b.Zatvori();
        }
    }

    private sealed class BrojacNaredbi : IObserver<DiagnosticListener>,
        IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private IDisposable? pretplata;
        public int Broj { get; set; }

        public void OnNext(DiagnosticListener izvor)
        {
            if (izvor.Name == "Microsoft.EntityFrameworkCore")
                pretplata = izvor.Subscribe(this, ime => ime == RelationalEventId.CommandExecuted.Name);
        }

        public void OnNext(KeyValuePair<string, object?> dogadjaj) => Broj++;
        public void OnCompleted() { }
        public void OnError(Exception greska) => throw new InvalidOperationException("Greška pri brojanju SQL naredbi.", greska);
        public void Dispose() => pretplata?.Dispose();
    }
}
