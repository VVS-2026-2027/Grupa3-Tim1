using Aplikacija.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Aplikacija.Controllers
{
    public partial class RezervacijaController
    {

        // 
        // FAZA 1 - CODE TUNING: KEŠIRANJE + LAZY EVALUACIJA (Predavanje 8-1: tuning podataka i logičkih izraza)
        // Lista uređaja se više ne učitava iz baze u SVAKOJ iteraciji petlje po satima,
        // nego se učita tek kad zatreba (lazy) i zapamti (keš) za sve naredne sate.
        // Ponašanje je identično baseline metodi.
        // 
        [NonAction]
        public async Task<IActionResult> ConfirmPayment1(
            DateTime datum,
            string selectedHours,
            string deviceType,
            string paymentMethod,
            double totalPrice,
            int loyaltyPointsToUse)
        {
            var identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var korisnik = await _context.Korisnik
                .FirstOrDefaultAsync(k => k.Id == identityUserId || k.Email == User.Identity.Name);

            if (korisnik == null)
            {
                TempData["Greska"] = "User was not found in the database.";
                return RedirectToAction("UserCreate");
            }

            var userId = korisnik.Id;

            var sati = selectedHours
                .Split(',')
                .Select(int.Parse)
                .ToList();

            int pointsPerKM = 50;

            var loyalty = await _context.LoyaltyProgram
                .FirstOrDefaultAsync(l => l.KorisnikId == userId);

            double loyaltyDiscount = 0;

            if (loyalty != null && loyaltyPointsToUse >= 50)
            {
                if (loyaltyPointsToUse > loyalty.UkupniBodovi)
                {
                    loyaltyPointsToUse = loyalty.UkupniBodovi;
                }

                loyaltyDiscount = loyaltyPointsToUse / (double)pointsPerKM;

                if (loyaltyDiscount > totalPrice)
                {
                    loyaltyDiscount = totalPrice;
                    loyaltyPointsToUse = (int)(loyaltyDiscount * pointsPerKM);
                }

                loyalty.UkupniBodovi -= loyaltyPointsToUse;
                _context.LoyaltyProgram.Update(loyalty);
            }

            double finalPrice = totalPrice - loyaltyDiscount;

            // TUNING: keš lista uređaja (lazy - učitava se tek pri prvoj potrebi)
            List<PC> pcList = null;
            List<PlayStation> psList = null;
            List<XBox> xboxList = null;

            foreach (int sat in sati)
            {
                DateTime vrijemeOd = datum.Date.AddHours(sat);
                DateTime vrijemeDo = vrijemeOd.AddHours(1);

                if (vrijemeOd <= DateTime.Now)
                    continue;

                int slobodanUredjajId = 0;

                if (deviceType == "PC")
                {
                    pcList ??= await _context.PC.ToListAsync();

                    foreach (var pc in pcList)
                    {
                        bool postojiUredjaj = await _context.Uredjaj.AnyAsync(u => u.Id == pc.Id);

                        if (!postojiUredjaj)
                            continue;

                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == pc.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = pc.Id;
                            break;
                        }
                    }
                }
                else if (deviceType == "PlayStation")
                {
                    psList ??= await _context.PlayStation.ToListAsync();

                    foreach (var ps in psList)
                    {
                        bool postojiUredjaj = await _context.Uredjaj.AnyAsync(u => u.Id == ps.Id);

                        if (!postojiUredjaj)
                            continue;

                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == ps.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = ps.Id;
                            break;
                        }
                    }
                }
                else if (deviceType == "XBox")
                {
                    xboxList ??= await _context.XBox.ToListAsync();

                    foreach (var xbox in xboxList)
                    {
                        bool postojiUredjaj = await _context.Uredjaj.AnyAsync(u => u.Id == xbox.Id);

                        if (!postojiUredjaj)
                            continue;

                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == xbox.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = xbox.Id;
                            break;
                        }
                    }
                }

                if (slobodanUredjajId == 0)
                {
                    TempData["Greska"] = "No available device was found for the selected time.";
                    return RedirectToAction("UserCreate");
                }

                var rezervacija = new Rezervacija
                {
                    VrijemeOd = vrijemeOd,
                    VrijemeDo = vrijemeDo,
                    KorisnikId = userId,
                    Status = StatusRezervacije.Aktivna,
                    UredjajId = slobodanUredjajId
                };

                _context.Rezervacija.Add(rezervacija);
                await _context.SaveChangesAsync();

                var placanje = new Placanje
                {
                    Iznos = finalPrice / sati.Count,
                    MetodaPlacanja = paymentMethod,
                    DatumPlacanja = DateTime.Now,
                    KorisnikId = userId,
                    RezervacijaId = rezervacija.Id
                };

                _context.Placanje.Add(placanje);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }

        // 
        // FAZA 2 - CODE TUNING: ELIMINACIJA REDUNDANTNIH IZRAZA + UNAPRIJED IZRAČUNATI REZULTATI
        //          (Predavanje 8-1: tuning izraza; minimiziranje rada unutar petlje)
        //  a) Uklonjena provjera Uredjaj.AnyAsync(u => u.Id == pc.Id): svaki PC/PlayStation/XBox je
        //     naslijeđen iz Uredjaj, pa je rezultat UVIJEK true (mrtva grana, dodatni upit po uređaju).
        //  b) finalPrice / sati.Count računa se jednom (ne u svakoj iteraciji).
        //  c) DateTime.Now se čita jednom prije petlje (invarijanta petlje).
        // 
        [NonAction]
        public async Task<IActionResult> ConfirmPayment2(
            DateTime datum,
            string selectedHours,
            string deviceType,
            string paymentMethod,
            double totalPrice,
            int loyaltyPointsToUse)
        {
            var identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var korisnik = await _context.Korisnik
                .FirstOrDefaultAsync(k => k.Id == identityUserId || k.Email == User.Identity.Name);

            if (korisnik == null)
            {
                TempData["Greska"] = "User was not found in the database.";
                return RedirectToAction("UserCreate");
            }

            var userId = korisnik.Id;

            var sati = selectedHours
                .Split(',')
                .Select(int.Parse)
                .ToList();

            int pointsPerKM = 50;

            var loyalty = await _context.LoyaltyProgram
                .FirstOrDefaultAsync(l => l.KorisnikId == userId);

            double loyaltyDiscount = 0;

            if (loyalty != null && loyaltyPointsToUse >= 50)
            {
                if (loyaltyPointsToUse > loyalty.UkupniBodovi)
                {
                    loyaltyPointsToUse = loyalty.UkupniBodovi;
                }

                loyaltyDiscount = loyaltyPointsToUse / (double)pointsPerKM;

                if (loyaltyDiscount > totalPrice)
                {
                    loyaltyDiscount = totalPrice;
                    loyaltyPointsToUse = (int)(loyaltyDiscount * pointsPerKM);
                }

                loyalty.UkupniBodovi -= loyaltyPointsToUse;
                _context.LoyaltyProgram.Update(loyalty);
            }

            double finalPrice = totalPrice - loyaltyDiscount;

            // TUNING: unaprijed izračunato (izvan petlje)
            double iznosPoSatu = finalPrice / sati.Count;
            DateTime sada = DateTime.Now;

            List<PC> pcList = null;
            List<PlayStation> psList = null;
            List<XBox> xboxList = null;

            foreach (int sat in sati)
            {
                DateTime vrijemeOd = datum.Date.AddHours(sat);
                DateTime vrijemeDo = vrijemeOd.AddHours(1);

                if (vrijemeOd <= sada)
                    continue;

                int slobodanUredjajId = 0;

                if (deviceType == "PC")
                {
                    pcList ??= await _context.PC.ToListAsync();

                    foreach (var pc in pcList)
                    {
                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == pc.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = pc.Id;
                            break;
                        }
                    }
                }
                else if (deviceType == "PlayStation")
                {
                    psList ??= await _context.PlayStation.ToListAsync();

                    foreach (var ps in psList)
                    {
                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == ps.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = ps.Id;
                            break;
                        }
                    }
                }
                else if (deviceType == "XBox")
                {
                    xboxList ??= await _context.XBox.ToListAsync();

                    foreach (var xbox in xboxList)
                    {
                        bool zauzet = await _context.Rezervacija.AnyAsync(r =>
                            r.Status == StatusRezervacije.Aktivna &&
                            r.UredjajId == xbox.Id &&
                            r.VrijemeOd < vrijemeDo &&
                            r.VrijemeDo > vrijemeOd);

                        if (!zauzet)
                        {
                            slobodanUredjajId = xbox.Id;
                            break;
                        }
                    }
                }

                if (slobodanUredjajId == 0)
                {
                    TempData["Greska"] = "No available device was found for the selected time.";
                    return RedirectToAction("UserCreate");
                }

                var rezervacija = new Rezervacija
                {
                    VrijemeOd = vrijemeOd,
                    VrijemeDo = vrijemeDo,
                    KorisnikId = userId,
                    Status = StatusRezervacije.Aktivna,
                    UredjajId = slobodanUredjajId
                };

                _context.Rezervacija.Add(rezervacija);
                await _context.SaveChangesAsync();

                var placanje = new Placanje
                {
                    Iznos = iznosPoSatu,
                    MetodaPlacanja = paymentMethod,
                    DatumPlacanja = DateTime.Now,
                    KorisnikId = userId,
                    RezervacijaId = rezervacija.Id
                };

                _context.Placanje.Add(placanje);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }

        // 
        // FAZA 3 - CODE TUNING: UNSWITCHING + LOOKUP (smanjenje broja upita u petlji)
        //          (Predavanje 8-1: tuning petlji - unswitching; minimiziranje rada unutar petlje)
        //  a) Grananje po deviceType ne zavisi od indeksa petlje -> izvučeno IZVAN petlje po satima
        //     (unswitching): tri duplirane petlje zamijenjene jednom listom Id-eva uređaja.
        //  b) Umjesto jednog AnyAsync upita PO UREĐAJU, jedan upit PO SATU vraća skup zauzetih Id-eva,
        //     a slobodan uređaj se traži u memoriji (lookup).
        //  Redoslijed biranja uređaja (prvi slobodan po redoslijedu) ostaje isti.
        // 
        [NonAction]
        public async Task<IActionResult> ConfirmPayment3(
            DateTime datum,
            string selectedHours,
            string deviceType,
            string paymentMethod,
            double totalPrice,
            int loyaltyPointsToUse)
        {
            var identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var korisnik = await _context.Korisnik
                .FirstOrDefaultAsync(k => k.Id == identityUserId || k.Email == User.Identity.Name);

            if (korisnik == null)
            {
                TempData["Greska"] = "User was not found in the database.";
                return RedirectToAction("UserCreate");
            }

            var userId = korisnik.Id;

            var sati = selectedHours
                .Split(',')
                .Select(int.Parse)
                .ToList();

            int pointsPerKM = 50;

            var loyalty = await _context.LoyaltyProgram
                .FirstOrDefaultAsync(l => l.KorisnikId == userId);

            double loyaltyDiscount = 0;

            if (loyalty != null && loyaltyPointsToUse >= 50)
            {
                if (loyaltyPointsToUse > loyalty.UkupniBodovi)
                {
                    loyaltyPointsToUse = loyalty.UkupniBodovi;
                }

                loyaltyDiscount = loyaltyPointsToUse / (double)pointsPerKM;

                if (loyaltyDiscount > totalPrice)
                {
                    loyaltyDiscount = totalPrice;
                    loyaltyPointsToUse = (int)(loyaltyDiscount * pointsPerKM);
                }

                loyalty.UkupniBodovi -= loyaltyPointsToUse;
                _context.LoyaltyProgram.Update(loyalty);
            }

            double finalPrice = totalPrice - loyaltyDiscount;

            double iznosPoSatu = finalPrice / sati.Count;
            DateTime sada = DateTime.Now;

            // TUNING (unswitching): odluka o tipu uređaja se donosi JEDNOM, prije petlje
            List<int> uredjajIds;

            if (deviceType == "PC")
                uredjajIds = await _context.PC.Select(x => x.Id).ToListAsync();
            else if (deviceType == "PlayStation")
                uredjajIds = await _context.PlayStation.Select(x => x.Id).ToListAsync();
            else if (deviceType == "XBox")
                uredjajIds = await _context.XBox.Select(x => x.Id).ToListAsync();
            else
                uredjajIds = new List<int>();

            foreach (int sat in sati)
            {
                DateTime vrijemeOd = datum.Date.AddHours(sat);
                DateTime vrijemeDo = vrijemeOd.AddHours(1);

                if (vrijemeOd <= sada)
                    continue;

                // TUNING (lookup): jedan upit po satu umjesto jednog upita po uređaju
                var zauzetiIds = await _context.Rezervacija
                    .Where(r => r.Status == StatusRezervacije.Aktivna &&
                                uredjajIds.Contains(r.UredjajId) &&
                                r.VrijemeOd < vrijemeDo &&
                                r.VrijemeDo > vrijemeOd)
                    .Select(r => r.UredjajId)
                    .ToListAsync();

                int slobodanUredjajId = uredjajIds.FirstOrDefault(id => !zauzetiIds.Contains(id));

                if (slobodanUredjajId == 0)
                {
                    TempData["Greska"] = "No available device was found for the selected time.";
                    return RedirectToAction("UserCreate");
                }

                var rezervacija = new Rezervacija
                {
                    VrijemeOd = vrijemeOd,
                    VrijemeDo = vrijemeDo,
                    KorisnikId = userId,
                    Status = StatusRezervacije.Aktivna,
                    UredjajId = slobodanUredjajId
                };

                _context.Rezervacija.Add(rezervacija);
                await _context.SaveChangesAsync();

                var placanje = new Placanje
                {
                    Iznos = iznosPoSatu,
                    MetodaPlacanja = paymentMethod,
                    DatumPlacanja = DateTime.Now,
                    KorisnikId = userId,
                    RezervacijaId = rezervacija.Id
                };

                _context.Placanje.Add(placanje);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }

    }
}
