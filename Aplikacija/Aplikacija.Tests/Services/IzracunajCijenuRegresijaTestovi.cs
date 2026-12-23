using System;
using System.Collections.Generic;
using Aplikacija.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aplikacija.Tests.Services;

[TestClass]
public class IzracunajCijenuRegresijaTestovi
{
    private readonly PricingService servis = new PricingService();

    private IEnumerable<Func<DateTime, DateTime, double, bool, double>> Varijante()
    {
        yield return servis.IzracunajCijenu1;
        yield return servis.IzracunajCijenu2;
        yield return servis.IzracunajCijenu3;
        yield return servis.IzracunajCijenu4;
    }

    // Regresija i granične vrijednosti, uključujući djeliće sekunde i posljednji dan.
    [TestMethod]
    public void IstiIznosiZaRazliciteIntervale()
    {
        var dan = new DateTime(2026, 5, 4);
        var trenuci = new[] { dan, dan.AddHours(9).AddTicks(-1), dan.AddHours(9),
            dan.AddHours(9).AddTicks(1), dan.AddHours(11.5), dan.AddHours(12),
            dan.AddHours(12).AddTicks(1), dan.AddHours(23.5),
            DateTime.MaxValue.Date.AddHours(10) };
        foreach (var izracunaj in Varijante())
            foreach (var pocetak in trenuci)
                foreach (bool clan in new[] { false, true })
                    foreach (double cijena in new[] { 0.0, 5.0, 7.35 })
                        foreach (int minute in new[] { 1, 20, 60, 180, 1440, 43200 })
                        {
                            var kraj = pocetak.Date == DateTime.MaxValue.Date
                                ? DateTime.MaxValue : pocetak.AddMinutes(minute);
                            double ocekivano = servis.IzracunajCijenu(pocetak, kraj, cijena, clan);
                            Assert.AreEqual(ocekivano, izracunaj(pocetak, kraj, cijena, clan),
                                $"{izracunaj.Method.Name}, {pocetak:O}, {kraj:O}, {cijena}, {clan}");
                        }
    }

    // Regresija i grane, redoslijed validacije i poruke moraju ostati isti.
    [TestMethod]
    public void IstiIzuzeciIPoruke()
    {
        var dan = new DateTime(2026, 5, 4);
        foreach (var izracunaj in Varijante())
            foreach (bool clan in new[] { false, true })
                foreach (var (minute, cijena) in new[] { (0, 5.0), (-1, -1.0), (60, -1.0) })
                {
                    var kraj = dan.AddMinutes(minute);
                    var ocekivano = Assert.ThrowsException<ArgumentException>(
                        () => servis.IzracunajCijenu(dan, kraj, cijena, clan));
                    var stvarno = Assert.ThrowsException<ArgumentException>(
                        () => izracunaj(dan, kraj, cijena, clan));
                    Assert.AreEqual(ocekivano.Message, stvarno.Message, izracunaj.Method.Name);
                }
    }
}