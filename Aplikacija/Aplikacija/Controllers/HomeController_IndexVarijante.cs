using System.Security.Claims;
using Aplikacija.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aplikacija.Controllers
{
    public partial class HomeController
    {
        // 1. Filtriranje u bazi prije učitavanja korisnika i provjere uloga.
        [NonAction]
        public async Task<IActionResult> Index1()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Administrator"))
            {
                var users = await _userManager.Users
                    .Where(user => !user.ClanarinaAktivna)
                    .ToListAsync();
                var pendingUsers = new List<Korisnik>();

                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    if (roles.Contains("User"))
                    {
                        pendingUsers.Add(user);
                    }
                }

                ViewBag.PendingUsers = pendingUsers;
            }

            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var currentUser = await _userManager.FindByIdAsync(userId!);

                ViewBag.ClanarinaAktivna = currentUser!.ClanarinaAktivna;
                var sada = DateTime.Now;

                if (currentUser.ClanarinaAktivna)
                {
                    var loyalty = await _context.LoyaltyProgram
                        .FirstOrDefaultAsync(l => l.KorisnikId == userId);

                    ViewBag.LoyaltyPoints = loyalty?.UkupniBodovi ?? 0;
                }

                ViewBag.ImaAktivnuSesiju = await _context.Sesija.AnyAsync(s =>
                    s.KorisnikId == userId &&
                    s.Status == StatusSesije.Aktivna &&
                    s.VrijemePocetka <= sada &&
                    s.VrijemeZavrsetka >= sada);
            }

            if (User.Identity != null && User.Identity.IsAuthenticated &&
                (User.IsInRole("Employee") || User.IsInRole("Administrator")))
            {
                var sada = DateTime.Now;

                ViewBag.AktivneNarudzbe = await _context.Narudzba
                    .Include(n => n.Korisnik)
                    .Include(n => n.Sesija)
                        .ThenInclude(s => s.Uredjaj)
                    .Where(n => n.Sesija.Status == StatusSesije.Aktivna
                             && n.Sesija.VrijemePocetka <= sada
                             && n.Sesija.VrijemeZavrsetka >= sada)
                    .OrderByDescending(n => n.VrijemeSlanja)
                    .Take(10)
                    .ToListAsync();
            }

            var proslaTakmicenja = await _context.Takmicenje
                .Where(t => t.Datum < DateTime.Today)
                .ToListAsync();

            if (proslaTakmicenja.Any())
            {
                _context.Takmicenje.RemoveRange(proslaTakmicenja);
                await _context.SaveChangesAsync();
            }

            var takmicenja = await _context.Takmicenje
                .Where(t => t.Datum >= DateTime.Today)
                .OrderBy(t => t.Datum).Take(10)
                .ToListAsync();

            ViewBag.Takmicenja = takmicenja;
            return View();
        }

        // 2. Jedan spoj tabela umjesto posebnog upita za uloge svakog korisnika.
        [NonAction]
        public async Task<IActionResult> Index2()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Administrator"))
            {
                var kandidati = await (
                    from korisnik in _userManager.Users
                    join dodjela in _context.UserRoles on korisnik.Id equals dodjela.UserId
                    join uloga in _context.Roles on dodjela.RoleId equals uloga.Id
                    where !korisnik.ClanarinaAktivna
                    select new { Korisnik = korisnik, Uloga = uloga.Name })
                    .ToListAsync();

                // Kao i roles.Contains("User"), poređenje u C# razlikuje velika i mala slova.
                ViewBag.PendingUsers = kandidati
                    .Where(k => k.Uloga == "User")
                    .Select(k => k.Korisnik)
                    .DistinctBy(k => k.Id)
                    .ToList();
            }

            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var currentUser = await _userManager.FindByIdAsync(userId!);

                ViewBag.ClanarinaAktivna = currentUser!.ClanarinaAktivna;
                var sada = DateTime.Now;

                if (currentUser.ClanarinaAktivna)
                {
                    var loyalty = await _context.LoyaltyProgram
                        .FirstOrDefaultAsync(l => l.KorisnikId == userId);

                    ViewBag.LoyaltyPoints = loyalty?.UkupniBodovi ?? 0;
                }

                ViewBag.ImaAktivnuSesiju = await _context.Sesija.AnyAsync(s =>
                    s.KorisnikId == userId &&
                    s.Status == StatusSesije.Aktivna &&
                    s.VrijemePocetka <= sada &&
                    s.VrijemeZavrsetka >= sada);
            }

            if (User.Identity != null && User.Identity.IsAuthenticated &&
                (User.IsInRole("Employee") || User.IsInRole("Administrator")))
            {
                var sada = DateTime.Now;

                ViewBag.AktivneNarudzbe = await _context.Narudzba
                    .Include(n => n.Korisnik)
                    .Include(n => n.Sesija)
                        .ThenInclude(s => s.Uredjaj)
                    .Where(n => n.Sesija.Status == StatusSesije.Aktivna
                             && n.Sesija.VrijemePocetka <= sada
                             && n.Sesija.VrijemeZavrsetka >= sada)
                    .OrderByDescending(n => n.VrijemeSlanja)
                    .Take(10)
                    .ToListAsync();
            }

            var proslaTakmicenja = await _context.Takmicenje
                .Where(t => t.Datum < DateTime.Today)
                .ToListAsync();

            if (proslaTakmicenja.Any())
            {
                _context.Takmicenje.RemoveRange(proslaTakmicenja);
                await _context.SaveChangesAsync();
            }

            var takmicenja = await _context.Takmicenje
                .Where(t => t.Datum >= DateTime.Today)
                .OrderBy(t => t.Datum).Take(10)
                .ToListAsync();

            ViewBag.Takmicenja = takmicenja;
            return View();
        }

        // 3. Isključeno praćenje za podatke koji se samo prikazuju.
        [NonAction]
        public async Task<IActionResult> Index3()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Administrator"))
            {
                var kandidati = await (
                    from korisnik in _userManager.Users.AsNoTracking()
                    join dodjela in _context.UserRoles on korisnik.Id equals dodjela.UserId
                    join uloga in _context.Roles on dodjela.RoleId equals uloga.Id
                    where !korisnik.ClanarinaAktivna
                    select new { Korisnik = korisnik, Uloga = uloga.Name })
                    .ToListAsync();

                // Kao i roles.Contains("User"), poređenje u C# razlikuje velika i mala slova.
                ViewBag.PendingUsers = kandidati
                    .Where(k => k.Uloga == "User")
                    .Select(k => k.Korisnik)
                    .DistinctBy(k => k.Id)
                    .ToList();
            }

            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var currentUser = await _userManager.FindByIdAsync(userId!);

                ViewBag.ClanarinaAktivna = currentUser!.ClanarinaAktivna;
                var sada = DateTime.Now;

                if (currentUser.ClanarinaAktivna)
                {
                    var loyalty = await _context.LoyaltyProgram
                        .AsNoTracking()
                        .FirstOrDefaultAsync(l => l.KorisnikId == userId);

                    ViewBag.LoyaltyPoints = loyalty?.UkupniBodovi ?? 0;
                }

                ViewBag.ImaAktivnuSesiju = await _context.Sesija.AnyAsync(s =>
                    s.KorisnikId == userId &&
                    s.Status == StatusSesije.Aktivna &&
                    s.VrijemePocetka <= sada &&
                    s.VrijemeZavrsetka >= sada);
            }

            if (User.Identity != null && User.Identity.IsAuthenticated &&
                (User.IsInRole("Employee") || User.IsInRole("Administrator")))
            {
                var sada = DateTime.Now;

                ViewBag.AktivneNarudzbe = await _context.Narudzba
                    .AsNoTracking()
                    .Include(n => n.Korisnik)
                    .Include(n => n.Sesija)
                        .ThenInclude(s => s.Uredjaj)
                    .Where(n => n.Sesija.Status == StatusSesije.Aktivna
                             && n.Sesija.VrijemePocetka <= sada
                             && n.Sesija.VrijemeZavrsetka >= sada)
                    .OrderByDescending(n => n.VrijemeSlanja)
                    .Take(10)
                    .ToListAsync();
            }

            var proslaTakmicenja = await _context.Takmicenje
                .Where(t => t.Datum < DateTime.Today)
                .ToListAsync();

            if (proslaTakmicenja.Any())
            {
                _context.Takmicenje.RemoveRange(proslaTakmicenja);
                await _context.SaveChangesAsync();
            }

            var takmicenja = await _context.Takmicenje
                .AsNoTracking()
                .Where(t => t.Datum >= DateTime.Today)
                .OrderBy(t => t.Datum).Take(10)
                .ToListAsync();

            ViewBag.Takmicenja = takmicenja;
            return View();
        }

        private const int BrojZapisaNaPocetnoj = 10;
        private const string UlogaKorisnika = "User";

        // 4. Refaktoring: zajednički dio početne stranice odvojen je od podataka po ulogama.
        [NonAction]
        public async Task<IActionResult> Index4()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                await UcitajPodatkePoUlogamaAsync();
            }

            await OsvjeziTakmicenjaAsync();
            return View();
        }

        private async Task UcitajPodatkePoUlogamaAsync()
        {
            bool administrator = User.IsInRole("Administrator");
            if (administrator)
            {
                ViewBag.PendingUsers = await KorisniciNaCekanjuAsync();
            }

            if (User.IsInRole(UlogaKorisnika))
            {
                await UcitajPodatkeClanaAsync();
            }

            if (administrator || User.IsInRole("Employee"))
            {
                ViewBag.AktivneNarudzbe = await AktivneNarudzbeAsync(DateTime.Now);
            }
        }

        private async Task<List<Korisnik>> KorisniciNaCekanjuAsync()
        {
            var kandidati = await (
                from korisnik in _userManager.Users.AsNoTracking()
                join dodjela in _context.UserRoles on korisnik.Id equals dodjela.UserId
                join uloga in _context.Roles on dodjela.RoleId equals uloga.Id
                where !korisnik.ClanarinaAktivna
                select new { Korisnik = korisnik, Uloga = uloga.Name })
                .ToListAsync();

            return kandidati
                .Where(k => k.Uloga == UlogaKorisnika)
                .Select(k => k.Korisnik)
                .DistinctBy(k => k.Id)
                .ToList();
        }

        private async Task UcitajPodatkeClanaAsync()
        {
            var korisnikId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var korisnik = await _userManager.FindByIdAsync(korisnikId);

            ViewBag.ClanarinaAktivna = korisnik!.ClanarinaAktivna;
            var sada = DateTime.Now;
            if (korisnik.ClanarinaAktivna)
            {
                var program = await _context.LoyaltyProgram.AsNoTracking()
                    .FirstOrDefaultAsync(l => l.KorisnikId == korisnikId);
                ViewBag.LoyaltyPoints = program?.UkupniBodovi ?? 0;
            }

            ViewBag.ImaAktivnuSesiju = await ImaAktivnuSesijuAsync(korisnikId, sada);
        }

        private Task<bool> ImaAktivnuSesijuAsync(string korisnikId, DateTime sada) =>
            _context.Sesija.AnyAsync(s =>
                s.KorisnikId == korisnikId &&
                s.Status == StatusSesije.Aktivna &&
                s.VrijemePocetka <= sada &&
                s.VrijemeZavrsetka >= sada);

        private Task<List<Narudzba>> AktivneNarudzbeAsync(DateTime sada) =>
            _context.Narudzba.AsNoTracking()
                .Include(n => n.Korisnik)
                .Include(n => n.Sesija)
                    .ThenInclude(s => s.Uredjaj)
                .Where(n => n.Sesija.Status == StatusSesije.Aktivna
                         && n.Sesija.VrijemePocetka <= sada
                         && n.Sesija.VrijemeZavrsetka >= sada)
                .OrderByDescending(n => n.VrijemeSlanja)
                .Take(BrojZapisaNaPocetnoj)
                .ToListAsync();

        private async Task OsvjeziTakmicenjaAsync()
        {
            var proslaTakmicenja = await _context.Takmicenje
                .Where(t => t.Datum < DateTime.Today)
                .ToListAsync();

            if (proslaTakmicenja.Any())
            {
                _context.Takmicenje.RemoveRange(proslaTakmicenja);
                await _context.SaveChangesAsync();
            }

            ViewBag.Takmicenja = await _context.Takmicenje.AsNoTracking()
                .Where(t => t.Datum >= DateTime.Today)
                .OrderBy(t => t.Datum)
                .Take(BrojZapisaNaPocetnoj)
                .ToListAsync();
        }
    }
}
