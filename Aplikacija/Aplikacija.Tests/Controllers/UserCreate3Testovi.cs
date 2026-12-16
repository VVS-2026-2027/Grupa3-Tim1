using System.Security.Claims;
using Aplikacija.Controllers;
using Aplikacija.Models;
using Aplikacija.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aplikacija.Tests.Controllers;

[TestClass]
public class UserCreate3Testovi
{
    private const string UserId = "user-1";
    private static readonly DateTime Dan = new DateTime(2026, 12, 20);
    private ApplicationDbContext _context;
    private RezervacijaController _controller;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new ApplicationDbContext(options);
        _controller = new RezervacijaController(_context);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "test"));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [TestCleanup]
    public void Cleanup() => _context.Dispose();

    // Ako ApplicationDbContext nema posebne DbSet-ove PC/PlayStation/XBox (nego samo Uredjaj),
    // koristi _context.SeedDevice("PC", id, cijena) ili _context.Uredjaj.Add(new PC { ... }).
    private void DodajPC(int id, double cijena) =>
        _context.SeedDevice("PC", id, cijena);

    private void DodajRezervaciju(int uredjajId, double odSat, double doSat,
    StatusRezervacije status = StatusRezervacije.Aktivna) =>
    _context.Rezervacija.Add(new Rezervacija
    {
        KorisnikId = UserId,
        UredjajId = uredjajId,
        Status = status,
        VrijemeOd = Dan.AddHours(odSat),
        VrijemeDo = Dan.AddHours(doSat)
    });

    private void DodajLoyalty(int bodovi) =>
        _context.LoyaltyProgram.Add(new LoyaltyProgram { KorisnikId = UserId, UkupniBodovi = bodovi });

    // WHITE BOX: pokrivenost grana, operator ?? (lijeva strana null: datum == null)
    [TestMethod]
    public async Task T01_DatumNull_KoristiDanasnjiDatum()
    {
        await _controller.UserCreate3(null);

        Assert.AreEqual(DateTime.Today, (DateTime)_controller.ViewBag.OdabraniDatum);
    }

    // WHITE BOX: bazna putanja BP1 + pokrivenost iskaza/grana: deviceType == "PC" (odluke 2 i 15 TRUE),
    // petlja bez zauzetih sati (odluka 11 FALSE), loyalty postoji (odluka 21 TRUE)
    [TestMethod]
    public async Task T02_PC_BezRezervacija_NemaZauzetihSati_CijenaIBodoviPostavljeni()
    {
        DodajPC(1, 5); DodajPC(2, 5); DodajLoyalty(120);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PC", 14);

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        Assert.AreEqual(0, zauzeti.Count);
        Assert.AreEqual(5.0, (double)_controller.ViewBag.CijenaPoSatu);
        Assert.AreEqual(120, (int)_controller.ViewBag.LoyaltyPoints);
        Assert.AreEqual(50, (int)_controller.ViewBag.PointsPerKM);
        Assert.AreEqual("PC", (string)_controller.ViewBag.SelectedDeviceType);
        Assert.AreEqual(14, (int?)_controller.ViewBag.SelectedHour);
    }

    // WHITE BOX: bazna putanja BP2 + pokrivenost uslova: A = FALSE, B = TRUE (brojZauzetih >= Count)
    // sat 10 zauzet na oba računara; sat 11 ima 1 od 2 (A = FALSE, B = FALSE) pa nije zauzet
    [TestMethod]
    public async Task T03_PC_SviUredjajiZauzetiUSatu10_Sat10Zauzet_Sat11Slobodan()
    {
        DodajPC(1, 5); DodajPC(2, 5);
        DodajRezervaciju(1, 10, 11); DodajRezervaciju(2, 10, 11);
        DodajRezervaciju(1, 11, 12);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PC");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        CollectionAssert.AreEqual(new List<int> { 10 }, zauzeti);
    }

    // WHITE BOX: bazna putanja BP4 + pokrivenost grana: deviceType == "PlayStation" (odluke 4 i 17 TRUE)
    [TestMethod]
    public async Task T04_PlayStation_JedanUredjajZauzetUSatu12_CijenaPS()
    {
        _context.SeedDevice("PlayStation", 100, 8);
        DodajRezervaciju(100, 12, 13);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PlayStation");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        CollectionAssert.AreEqual(new List<int> { 12 }, zauzeti);
        Assert.AreEqual(8.0, (double)_controller.ViewBag.CijenaPoSatu);
    }

    // WHITE BOX: bazna putanja BP5 + pokrivenost grana: deviceType == "XBox" (odluke 6 i 19 TRUE)
    [TestMethod]
    public async Task T05_XBox_JedanUredjajZauzetUSatu15_CijenaXBox()
    {
        _context.SeedDevice("XBox", 200, 7);
        DodajRezervaciju(200, 15, 16);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "XBox");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        CollectionAssert.AreEqual(new List<int> { 15 }, zauzeti);
        Assert.AreEqual(7.0, (double)_controller.ViewBag.CijenaPoSatu);
    }

    // WHITE BOX: bazna putanja BP6 + pokrivenost uslova (A = TRUE, B se ne računa - short-circuit)
    // + testiranje petlje: izvrši se svih 13 iteracija (sati 9..21); sve odluke za uređaje FALSE
    [TestMethod]
    public async Task T06_NepoznatUredjaj_PrazanSpisak_SviSatiZauzeti_CijenaNula()
    {
        await _controller.UserCreate3(Dan, "Switch");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        CollectionAssert.AreEqual(Enumerable.Range(9, 13).ToList(), zauzeti);
        Assert.AreEqual(0.0, (double)_controller.ViewBag.CijenaPoSatu);
    }

    // WHITE BOX: bazna putanja BP3 + pokrivenost grana: loyalty == null (odluka 21 FALSE)
    [TestMethod]
    public async Task T07_BezLoyaltyZapisa_BodoviNula()
    {
        DodajPC(1, 5);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PC");

        Assert.AreEqual(0, (int)_controller.ViewBag.LoyaltyPoints);
    }

    // WHITE BOX: testiranje petlje (granice): prva iteracija (sat 9) i zadnja (sat 21) rade,
    // rezervacija 22:00-23:00 je van opsega petlje i ne smije uticati
    [TestMethod]
    public async Task T08_GraniceNiza_Sat9I21Zauzeti_Sat22Ignorisan()
    {
        DodajPC(1, 5);
        DodajRezervaciju(1, 9, 10); DodajRezervaciju(1, 21, 22); DodajRezervaciju(1, 22, 23);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PC");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        CollectionAssert.AreEqual(new List<int> { 9, 21 }, zauzeti);
    }

    // WHITE BOX: pokrivenost uslova nad && u lambdi Where (Status, VrijemeOd < vrijemeDo, VrijemeDo > vrijemeOd);
    // test sata 9, jedan uređaj PC; svaki red mijenja jedan uslov
    [DataTestMethod]
    [DataRow(8.0, 9.0, true, false, DisplayName = "VrijemeDo == vrijemeOd (granica) - slobodan")]
    [DataRow(10.0, 11.0, true, false, DisplayName = "VrijemeOd == vrijemeDo (granica) - slobodan")]
    [DataRow(8.5, 9.5, true, true, DisplayName = "preklapanje početka - zauzet")]
    [DataRow(9.0, 10.0, true, true, DisplayName = "tačno poklapanje - zauzet")]
    [DataRow(9.0, 10.0, false, false, DisplayName = "status nije Aktivna - slobodan")]
    public async Task T09_UslovRezervacije_Sat9(double od, double doSat, bool aktivna, bool ocekujeZauzet)
    {
        DodajPC(1, 5);
        DodajRezervaciju(1, od, doSat, aktivna ? StatusRezervacije.Aktivna : StatusRezervacije.Otkazana);
        await _context.SaveChangesAsync();

        await _controller.UserCreate3(Dan, "PC");

        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        Assert.AreEqual(ocekujeZauzet, zauzeti.Contains(9));
    }

    // WHITE BOX: tok podataka (def-use): cijenaPoSatu definisana inicijalizacijom (0) i nikad prepisana
    // jer je PC tabela prazna (FirstOrDefault vraća 0); uredjajIds ostaje prazan (Count == 0)
    [TestMethod]
    public async Task T10_PCTabelaPrazna_CijenaNula_SviSatiZauzeti()
    {
        await _controller.UserCreate3(Dan, "PC");

        Assert.AreEqual(0.0, (double)_controller.ViewBag.CijenaPoSatu);
        List<int> zauzeti = _controller.ViewBag.ZauzetiSati;
        Assert.AreEqual(13, zauzeti.Count);
    }
}
