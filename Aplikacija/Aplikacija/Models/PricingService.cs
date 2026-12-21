using System;
using System.Collections.Generic;
using System.Linq;

namespace Aplikacija.Models;

public partial class PricingService
{
    private const int BrojDecimala = 2;

    public int Id { get; set; }

    public double IzracunajCijenu(DateTime pocetak, DateTime kraj, double cijenaPoSatu,
        bool clanarinaAktivna = false)
    {
        if (kraj <= pocetak)
            throw new ArgumentException("Kraj mora biti poslije pocetka.");
        if (cijenaPoSatu < 0)
            throw new ArgumentException("Cijena po satu ne smije biti negativna.");
        if (cijenaPoSatu == 0)
            return 0;

        var trajanja = new List<long>();
        long jutro = pocetak.Date.Ticks + 9 * TimeSpan.TicksPerHour;
        while (jutro < kraj.Ticks)
        {
            long od = jutro;
            long doKada = jutro + 3 * TimeSpan.TicksPerHour;
            if (od < pocetak.Ticks)
                od = pocetak.Ticks;
            if (doKada > kraj.Ticks)
                doKada = kraj.Ticks;

            if (clanarinaAktivna && od < doKada)
                trajanja.Add(doKada - od);

            jutro += TimeSpan.TicksPerDay;
        }

        long snizeniTikovi = trajanja.Sum();
        double sviSati = (kraj - pocetak).TotalHours;
        double snizeniSati = TimeSpan.FromTicks(snizeniTikovi).TotalHours;
        return Math.Round((sviSati - 0.20 * snizeniSati) * cijenaPoSatu, BrojDecimala);
    }
}