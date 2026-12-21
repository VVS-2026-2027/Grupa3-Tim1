using System;
using Aplikacija.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aplikacija.Tests.Services;

[TestClass]
public class IzracunajCijenuWhiteBoxTestovi
{
    private static readonly DateTime Dan = new DateTime(2026, 5, 4);
    private readonly PricingService servis = new PricingService();

    // Bazna putanja P1 i grana, kraj je jednak početku.
    [TestMethod]
    public void TC01_IstiTrenutak()
    {
        DateTime pocetak = Dan.AddMinutes(600);
        DateTime kraj = Dan.AddMinutes(600);
        var greska = Assert.ThrowsException<ArgumentException>(
            () => servis.IzracunajCijenu(pocetak, kraj, 10, true));
        Assert.AreEqual("Kraj mora biti poslije pocetka.", greska.Message);
    }

    // Bazna putanja P2 i grana, interval je uredan, ali cijena je negativna.
    [TestMethod]
    public void TC02_NegativnaSatnica()
    {
        DateTime pocetak = Dan.AddMinutes(540);
        DateTime kraj = Dan.AddMinutes(600);
        var greska = Assert.ThrowsException<ArgumentException>(
            () => servis.IzracunajCijenu(pocetak, kraj, -1, true));
        Assert.AreEqual("Cijena po satu ne smije biti negativna.", greska.Message);
    }

    // Bazna putanja P3 i naredbe, nulta cijena uzrokuje rani povratak.
    [TestMethod]
    public void TC03_Besplatno()
    {
        DateTime pocetak = Dan.AddMinutes(540);
        DateTime kraj = Dan.AddMinutes(600);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 0, true);
        Assert.AreEqual(0.0, rezultat, 0.000001);
    }

    // Bazna putanja P4 i petlja, kraj je tačno u 9 pa nema prolaza.
    [TestMethod]
    public void TC04_DoDevet()
    {
        DateTime pocetak = Dan.AddMinutes(480);
        DateTime kraj = Dan.AddMinutes(540);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(10.0, rezultat, 0.000001);
    }

    // Bazna putanja P5 i MC/DC, postoji preklapanje, ali članarina nije aktivna.
    [TestMethod]
    public void TC05_Neclan()
    {
        DateTime pocetak = Dan.AddMinutes(540);
        DateTime kraj = Dan.AddMinutes(720);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, false);
        Assert.AreEqual(30.0, rezultat, 0.000001);
    }

    // Bazna putanja P6 i grana, pomjera se samo lijeva granica.
    [TestMethod]
    public void TC06_SkratiPocetak()
    {
        DateTime pocetak = Dan.AddMinutes(600);
        DateTime kraj = Dan.AddMinutes(720);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, false);
        Assert.AreEqual(20.0, rezultat, 0.000001);
    }

    // Bazna putanja P7 i grana, pomjera se samo desna granica.
    [TestMethod]
    public void TC07_SkratiKraj()
    {
        DateTime pocetak = Dan.AddMinutes(540);
        DateTime kraj = Dan.AddMinutes(660);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, false);
        Assert.AreEqual(20.0, rezultat, 0.000001);
    }

    // Bazna putanja P8, naredbe i MC/DC, član dobija sva tri sata s popustom.
    [TestMethod]
    public void TC08_Clan()
    {
        DateTime pocetak = Dan.AddMinutes(540);
        DateTime kraj = Dan.AddMinutes(720);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(24.0, rezultat, 0.000001);
    }

    // MC/DC i uslovi, član počinje u podne, dužina presjeka je nula.
    [TestMethod]
    public void TC09_OdPodne()
    {
        DateTime pocetak = Dan.AddMinutes(720);
        DateTime kraj = Dan.AddMinutes(780);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(10.0, rezultat, 0.000001);
    }

    // Višestruki uslovi, oba logički netačna, drugi operand se preskače.
    [TestMethod]
    public void TC10_NeclanPoslijePodne()
    {
        DateTime pocetak = Dan.AddMinutes(780);
        DateTime kraj = Dan.AddMinutes(840);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, false);
        Assert.AreEqual(10.0, rezultat, 0.000001);
    }

    // Tok podataka i petlja, obje granice se mijenjaju u jednom prolazu.
    [TestMethod]
    public void TC11_ObjeGranice()
    {
        DateTime pocetak = Dan.AddMinutes(570);
        DateTime kraj = Dan.AddMinutes(630);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(8.0, rezultat, 0.000001);
    }

    // Tok podataka i petlja, dva prolaza sa po pola sata s popustom.
    [TestMethod]
    public void TC12_DvaDana()
    {
        DateTime pocetak = Dan.AddMinutes(690);
        DateTime kraj = Dan.AddMinutes(2010);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(218.0, rezultat, 0.000001);
    }

    // Tok podataka i petlja, tri prolaza daju ukupno devet sati s popustom.
    [TestMethod]
    public void TC13_TriDana()
    {
        DateTime pocetak = Dan.AddMinutes(480);
        DateTime kraj = Dan.AddMinutes(3660);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(512.0, rezultat, 0.000001);
    }

    // Tok podataka, 20 minuta uz popust, zaokruživanje samo na kraju.
    [TestMethod]
    public void TC14_Zaokruzivanje()
    {
        DateTime pocetak = Dan.AddMinutes(600);
        DateTime kraj = Dan.AddMinutes(620);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 5, true);
        Assert.AreEqual(1.33, rezultat, 0.000001);
    }

    // Grana i granica, kraj je prije početka.
    [TestMethod]
    public void TC15_ObrnutiInterval()
    {
        DateTime pocetak = Dan.AddMinutes(660);
        DateTime kraj = Dan.AddMinutes(600);
        var greska = Assert.ThrowsException<ArgumentException>(
            () => servis.IzracunajCijenu(pocetak, kraj, 10, true));
        Assert.AreEqual("Kraj mora biti poslije pocetka.", greska.Message);
    }

    // Tok podataka, pola sata puna cijena i pola sata popust.
    [TestMethod]
    public void TC16_DioPrijeDevet()
    {
        DateTime pocetak = Dan.AddMinutes(510);
        DateTime kraj = Dan.AddMinutes(570);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(9.0, rezultat, 0.000001);
    }

    // Petlja i grana, prvi prolaz preskače upis, drugi dodaje jedan sat.
    [TestMethod]
    public void TC17_PoslijePodneDoSutra()
    {
        DateTime pocetak = Dan.AddMinutes(780);
        DateTime kraj = Dan.AddMinutes(2040);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(208.0, rezultat, 0.000001);
    }

    // Petlja i tok podataka, 30 dana daje 90 sati s popustom.
    [TestMethod]
    public void TC18_DugInterval()
    {
        DateTime pocetak = Dan.AddMinutes(0);
        DateTime kraj = Dan.AddMinutes(43200);
        double rezultat = servis.IzracunajCijenu(pocetak, kraj, 10, true);
        Assert.AreEqual(7020.0, rezultat, 0.000001);
    }
}