using System.Security.Claims;
using Aplikacija.Controllers;
using Aplikacija.Models;
using Aplikacija.Tests.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aplikacija.Tests.Controllers;

[TestClass]
public class IndexWhiteBoxTestovi
{
    private static HomeController Kontroler(TestBaza baza, ClaimsPrincipal principal) =>
        new(baza.Context, TestObjekti.NapraviUserManager(baza.Context), null!, null!, null!)
        {
            ControllerContext = TestObjekti.KontekstKontrolera(principal)
        };

    protected virtual Task<IActionResult> Pozovi(HomeController kontroler) => kontroler.Index();

    private static T Podatak<T>(HomeController kontroler, string kljuc)
    {
        Assert.IsInstanceOfType<T>(kontroler.ViewData[kljuc], kljuc);
        return (T)kontroler.ViewData[kljuc]!;
    }

    private static Takmicenje Turnir(int dan) =>
        new() { Naziv = $"T{dan}", Igra = "CS2", Datum = DateTime.Today.AddDays(dan) };

    private static Sesija Termin(int id, string korisnik, StatusSesije status = StatusSesije.Aktivna,
        int pocetak = -2, int kraj = 2)
    {
        var sada = DateTime.Now;
        return new Sesija
        {
            Id = id, KorisnikId = korisnik, UredjajId = 10, Status = status,
            VrijemePocetka = sada.AddHours(pocetak), VrijemeZavrsetka = sada.AddHours(kraj)
        };
    }

    private static Narudzba Naruci(int id, int sesija) => new()
    {
        Id = id, KorisnikId = "u", SesijaId = sesija, Proizvod = "Čaj",
        VrijemeSlanja = DateTime.Today.AddMinutes(id)
    };

    private static void SamoTakmicenja(HomeController kontroler)
    {
        CollectionAssert.AreEquivalent(new[] { "Takmicenja" }, kontroler.ViewData.Keys.ToArray());
        Assert.AreEqual(0, Podatak<List<Takmicenje>>(kontroler, "Takmicenja").Count);
    }

    // TC-01 | Branch, path P1: anonimni posjetilac preskače sva tri bloka i nema brisanja.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Gost_BezTakmicenja()
    {
        using var baza = new TestBaza();
        var c = Kontroler(baza, TestObjekti.Anoniman());

        Assert.IsInstanceOfType<ViewResult>(await Pozovi(c));
        SamoTakmicenja(c);
        Assert.AreEqual(0, baza.Context.BrojSnimanja);
    }

    // TC-02 | Statement, data flow, P2: brisanje jučerašnjeg zapisa, granica danas i Take(10).
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Gost_BrisanjeISortiranje()
    {
        using var baza = new TestBaza();
        baza.Dodaj(Enumerable.Range(-1, 13).Reverse().Select(Turnir).ToArray());
        var c = Kontroler(baza, TestObjekti.Anoniman());

        await Pozovi(c);

        var lista = Podatak<List<Takmicenje>>(c, "Takmicenja");
        CollectionAssert.AreEqual(Enumerable.Range(0, 10).Select(i => $"T{i}").ToArray(),
            lista.Select(t => t.Naziv).ToArray());
        Assert.AreEqual(1, baza.Context.BrojSnimanja);
        using var provjera = baza.NoviKontekst();
        Assert.AreEqual(12, await provjera.Takmicenje.CountAsync());
        Assert.IsFalse(await provjera.Takmicenje.AnyAsync(t => t.Datum < DateTime.Today));
    }

    // TC-03 | Condition, MC/DC, P3: Employee bez admin uloge, status, početak i kraj sesije.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Radnik_SamoDesetNajnovijih()
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u"), TestObjekti.Uredjaj("PC"), Termin(1, "u"),
            Termin(2, "u", StatusSesije.Pauzirana), Termin(3, "u", pocetak: 1),
            Termin(4, "u", kraj: -1));
        baza.Dodaj(Enumerable.Range(1, 11).Select(i => Naruci(i, 1)).ToArray());
        baza.Dodaj(Naruci(12, 2), Naruci(13, 3), Naruci(14, 4));
        var c = Kontroler(baza, TestObjekti.Principal("radnik", "Employee"));

        await Pozovi(c);

        var lista = Podatak<List<Narudzba>>(c, "AktivneNarudzbe");
        CollectionAssert.AreEqual(Enumerable.Range(2, 10).Reverse().ToArray(),
            lista.Select(n => n.Id).ToArray());
        Assert.IsTrue(lista.All(n => n.Korisnik.Id == "u" && n.Sesija.Uredjaj.Id == 10));
        Assert.IsFalse(c.ViewData.ContainsKey("PendingUsers"));
        Assert.IsFalse(c.ViewData.ContainsKey("ClanarinaAktivna"));
    }

    // TC-04 | Loop 0, MC/DC, P4: administrator bez korisnika dobija obje prazne liste.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Admin_NulaKorisnika()
    {
        using var baza = new TestBaza();
        var c = Kontroler(baza, TestObjekti.Principal("a", "Administrator"));

        await Pozovi(c);

        Assert.AreEqual(0, Podatak<List<Korisnik>>(c, "PendingUsers").Count);
        Assert.AreEqual(0, Podatak<List<Narudzba>>(c, "AktivneNarudzbe").Count);
    }

    // TC-05 | Loop 1, MC/DC, P5: samo aktivna članarina ili samo odsustvo uloge sprečava dodavanje.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    [DataRow(true, "User")]
    [DataRow(false, "Employee")]
    public async Task Admin_PreskaceJednog(bool aktivna, string uloga)
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u", clanarinaAktivna: aktivna),
            TestObjekti.Uloga(uloga), TestObjekti.DodjelaUloge("u", uloga));
        var c = Kontroler(baza, TestObjekti.Principal("a", "Administrator"));

        await Pozovi(c);

        Assert.AreEqual(0, Podatak<List<Korisnik>>(c, "PendingUsers").Count);
    }

    // TC-06 | Loop 1, MC/DC, data flow, P6: neaktivni User ulazi u PendingUsers tačno jednom.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Admin_DodajeJednog()
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u"), TestObjekti.Uloga("User"),
            TestObjekti.DodjelaUloge("u", "User"));
        var c = Kontroler(baza, TestObjekti.Principal("a", "Administrator"));

        await Pozovi(c);

        Assert.AreEqual("u", Podatak<List<Korisnik>>(c, "PendingUsers").Single().Id);
    }

    // TC-07 | Branch, data flow, P7: postoje bodovi, ali članarina nije aktivna. Sesija se provjerava.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task User_BezClanarineSaSesijom()
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u"), TestObjekti.Uredjaj("PC"), Termin(1, "u"),
            new LoyaltyProgram { KorisnikId = "u", UkupniBodovi = 75 });
        var c = Kontroler(baza, TestObjekti.Principal("u", "User"));

        await Pozovi(c);

        Assert.IsFalse(Podatak<bool>(c, "ClanarinaAktivna"));
        Assert.IsFalse(c.ViewData.ContainsKey("LoyaltyPoints"));
        Assert.IsTrue(Podatak<bool>(c, "ImaAktivnuSesiju"));
    }

    // TC-08 | Condition, data flow, P8: uz članarinu prikazati vlastite bodove ili 0 za izostali zapis.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    [DataRow(true, 75)]
    [DataRow(false, 0)]
    public async Task User_BodoviIliNula(bool program, int ocekivano)
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u", clanarinaAktivna: true),
            TestObjekti.NoviKorisnik("drugi"), new LoyaltyProgram { KorisnikId = "drugi", UkupniBodovi = 90 });
        if (program)
            baza.Dodaj(new LoyaltyProgram { KorisnikId = "u", UkupniBodovi = 75 });
        var c = Kontroler(baza, TestObjekti.Principal("u", "User"));

        await Pozovi(c);

        Assert.IsTrue(Podatak<bool>(c, "ClanarinaAktivna"));
        Assert.AreEqual(ocekivano, Podatak<int>(c, "LoyaltyPoints"));
        Assert.IsFalse(Podatak<bool>(c, "ImaAktivnuSesiju"));
    }

    // TC-09 | Condition, kratki spoj: bez identiteta se ne smije čitati IsAuthenticated.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task BezIdentiteta_PreskaceUloge()
    {
        using var baza = new TestBaza();
        var principal = new ClaimsPrincipal();
        Assert.IsNull(principal.Identity);
        var c = Kontroler(baza, principal);

        await Pozovi(c);

        SamoTakmicenja(c);
    }

    // TC-10 | MC/DC: ista uloga kao u TC-03, 04 ili 07 uz isključenu autentifikaciju.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    [DataRow("Administrator")]
    [DataRow("User")]
    [DataRow("Employee")]
    public async Task BezPrijave_IgnoriseUlogu(string uloga)
    {
        using var baza = new TestBaza();
        var identitet = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "u"), new Claim(ClaimTypes.Role, uloga)
        });
        var c = Kontroler(baza, new ClaimsPrincipal(identitet));

        await Pozovi(c);

        SamoTakmicenja(c);
    }

    // TC-11 | MC/DC: prijava važi, ali nijedna uloga nije dodijeljena (2, 9 i 14 su netačni).
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Prijavljen_BezUloga()
    {
        using var baza = new TestBaza();
        var c = Kontroler(baza, TestObjekti.Principal("u"));

        await Pozovi(c);

        SamoTakmicenja(c);
    }

    // TC-12 | Loop > 1, data flow: tri prolaza, obje povratne grane i istovremene uloge.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task AdminIUser_ViseProlaza()
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.Uloga("User"), TestObjekti.Uloga("Administrator"),
            TestObjekti.NoviKorisnik("a"), TestObjekti.NoviKorisnik("b"),
            TestObjekti.NoviKorisnik("c", clanarinaAktivna: true),
            TestObjekti.DodjelaUloge("a", "Administrator"), TestObjekti.DodjelaUloge("a", "User"),
            TestObjekti.DodjelaUloge("b", "User"), TestObjekti.DodjelaUloge("c", "User"), Turnir(-1));
        var c = Kontroler(baza, TestObjekti.Principal("a", "Administrator", "User"));

        await Pozovi(c);

        CollectionAssert.AreEquivalent(new[] { "a", "b" },
            Podatak<List<Korisnik>>(c, "PendingUsers").Select(k => k.Id).ToArray());
        Assert.IsFalse(Podatak<bool>(c, "ClanarinaAktivna"));
        Assert.AreEqual(0, Podatak<List<Narudzba>>(c, "AktivneNarudzbe").Count);
        Assert.AreEqual(1, baza.Context.BrojSnimanja);
    }

    // TC-13 | Condition, MC/DC: u svakom redu mijenja se po jedan uslov u predikatu AnyAsync.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    [DataRow("u", StatusSesije.Aktivna, -2, 2, true)]
    [DataRow("drugi", StatusSesije.Aktivna, -2, 2, false)]
    [DataRow("u", StatusSesije.Zavrsena, -2, 2, false)]
    [DataRow("u", StatusSesije.Aktivna, 1, 2, false)]
    [DataRow("u", StatusSesije.Aktivna, -2, -1, false)]
    public async Task User_UsloviSesije(string vlasnik, StatusSesije status, int od, int doSata, bool ocekuje)
    {
        using var baza = new TestBaza();
        baza.Dodaj(TestObjekti.NoviKorisnik("u"), TestObjekti.NoviKorisnik("drugi"),
            TestObjekti.Uredjaj("PC"), Termin(1, vlasnik, status, od, doSata));
        var c = Kontroler(baza, TestObjekti.Principal("u", "User"));

        await Pozovi(c);

        Assert.AreEqual(ocekuje, Podatak<bool>(c, "ImaAktivnuSesiju"));
    }

    // TC-14 | Data flow: nepostojeći ID prekida početnu metodu u 10 prije brisanja turnira.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task User_NedostajeProfil()
    {
        using var baza = new TestBaza();
        baza.Dodaj(Turnir(-1));
        var c = Kontroler(baza, TestObjekti.Principal("nema", "User"));

        await Assert.ThrowsExceptionAsync<NullReferenceException>(() => Pozovi(c));

        Assert.AreEqual(0, baza.Context.BrojSnimanja);
        Assert.IsFalse(c.ViewData.ContainsKey("Takmicenja"));
    }

    // TC-15 | Data flow: greška snimanja prekida tok u 18, stari zapis ostaje u bazi.
    [Owner("Mubarak Appa Bugis"), TestMethod]
    public async Task Gost_GreskaSnimanja()
    {
        using var baza = new TestBaza();
        baza.Dodaj(Turnir(-1));
        var greska = new DbUpdateException("Test snimanja");
        baza.Context.GreskaPriSnimanju = greska;
        var c = Kontroler(baza, TestObjekti.Anoniman());

        Assert.AreSame(greska, await Assert.ThrowsExceptionAsync<DbUpdateException>(() => Pozovi(c)));

        using var provjera = baza.NoviKontekst();
        Assert.AreEqual(1, await provjera.Takmicenje.CountAsync());
        Assert.IsFalse(c.ViewData.ContainsKey("Takmicenja"));
    }
}
