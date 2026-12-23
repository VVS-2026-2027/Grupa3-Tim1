using System;

namespace Aplikacija.Models;

public partial class PricingService
{
    public double IzracunajCijenu1(DateTime pocetak, DateTime kraj, double cijenaPoSatu,
        bool clanarinaAktivna = false)
    {
        if (kraj <= pocetak)
            throw new ArgumentException("Kraj mora biti poslije pocetka.");
        if (cijenaPoSatu < 0)
            throw new ArgumentException("Cijena po satu ne smije biti negativna.");
        if (cijenaPoSatu == 0)
            return 0;

        long snizeniTikovi = 0;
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
                snizeniTikovi += doKada - od;

            jutro += TimeSpan.TicksPerDay;
        }

        double sviSati = (kraj - pocetak).TotalHours;
        double snizeniSati = TimeSpan.FromTicks(snizeniTikovi).TotalHours;
        return Math.Round((sviSati - 0.20 * snizeniSati) * cijenaPoSatu, BrojDecimala);
    }

    public double IzracunajCijenu2(DateTime pocetak, DateTime kraj, double cijenaPoSatu,
        bool clanarinaAktivna = false)
    {
        if (kraj <= pocetak)
            throw new ArgumentException("Kraj mora biti poslije pocetka.");
        if (cijenaPoSatu < 0)
            throw new ArgumentException("Cijena po satu ne smije biti negativna.");
        if (cijenaPoSatu == 0)
            return 0;

        if (!clanarinaAktivna)
            return Math.Round((kraj - pocetak).TotalHours * cijenaPoSatu, BrojDecimala);

        long snizeniTikovi = 0;
        long jutro = pocetak.Date.Ticks + 9 * TimeSpan.TicksPerHour;
        while (jutro < kraj.Ticks)
        {
            long od = jutro;
            long doKada = jutro + 3 * TimeSpan.TicksPerHour;
            if (od < pocetak.Ticks)
                od = pocetak.Ticks;
            if (doKada > kraj.Ticks)
                doKada = kraj.Ticks;

            if (od < doKada)
                snizeniTikovi += doKada - od;

            jutro += TimeSpan.TicksPerDay;
        }

        double sviSati = (kraj - pocetak).TotalHours;
        double snizeniSati = TimeSpan.FromTicks(snizeniTikovi).TotalHours;
        return Math.Round((sviSati - 0.20 * snizeniSati) * cijenaPoSatu, BrojDecimala);
    }

    public double IzracunajCijenu3(DateTime pocetak, DateTime kraj, double cijenaPoSatu,
        bool clanarinaAktivna = false)
    {
        if (kraj <= pocetak)
            throw new ArgumentException("Kraj mora biti poslije pocetka.");
        if (cijenaPoSatu < 0)
            throw new ArgumentException("Cijena po satu ne smije biti negativna.");
        if (cijenaPoSatu == 0)
            return 0;

        if (!clanarinaAktivna)
            return Math.Round((kraj - pocetak).TotalHours * cijenaPoSatu, BrojDecimala);

        long dan = TimeSpan.TicksPerDay;
        long pocetakJutra = 9 * TimeSpan.TicksPerHour;
        long trajanjeJutra = 3 * TimeSpan.TicksPerHour;
        long prijePocetka = pocetak.Ticks / dan * trajanjeJutra
            + Math.Clamp(pocetak.Ticks % dan - pocetakJutra, 0L, trajanjeJutra);
        long prijeKraja = kraj.Ticks / dan * trajanjeJutra
            + Math.Clamp(kraj.Ticks % dan - pocetakJutra, 0L, trajanjeJutra);
        long snizeniTikovi = prijeKraja - prijePocetka;
        double sviSati = (kraj - pocetak).TotalHours;
        double snizeniSati = TimeSpan.FromTicks(snizeniTikovi).TotalHours;
        return Math.Round((sviSati - 0.20 * snizeniSati) * cijenaPoSatu, BrojDecimala);
    }

    private const long PocetakPopusta = 9 * TimeSpan.TicksPerHour;
    private const long TrajanjePopusta = 3 * TimeSpan.TicksPerHour;
    private const double StopaPopusta = 0.20;

    public double IzracunajCijenu4(DateTime pocetak, DateTime kraj, double cijenaPoSatu,
        bool clanarinaAktivna = false)
    {
        ProvjeriUlaz(pocetak, kraj, cijenaPoSatu);
        if (cijenaPoSatu == 0)
            return 0;

        double sviSati = (kraj - pocetak).TotalHours;
        double snizeniSati = 0;
        if (clanarinaAktivna)
        {
            long trajanje = JutarnjiTikoviDo(kraj) - JutarnjiTikoviDo(pocetak);
            snizeniSati = TimeSpan.FromTicks(trajanje).TotalHours;
        }

        double naplativiSati = sviSati - StopaPopusta * snizeniSati;
        return Math.Round(naplativiSati * cijenaPoSatu, BrojDecimala);
    }

    private static long JutarnjiTikoviDo(DateTime trenutak)
    {
        long puniDani = trenutak.Ticks / TimeSpan.TicksPerDay;
        long danas = trenutak.TimeOfDay.Ticks - PocetakPopusta;
        return puniDani * TrajanjePopusta + Math.Clamp(danas, 0L, TrajanjePopusta);
    }

    private static void ProvjeriUlaz(DateTime pocetak, DateTime kraj, double cijenaPoSatu)
    {
        if (kraj <= pocetak)
            throw new ArgumentException("Kraj mora biti poslije pocetka.");
        if (cijenaPoSatu < 0)
            throw new ArgumentException("Cijena po satu ne smije biti negativna.");
    }
}