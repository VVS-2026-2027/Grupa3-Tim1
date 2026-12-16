using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using Aplikacija.Controllers;
using Aplikacija.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace Aplikacija.Tests.ConfirmPaymentTestovi
{
    /// <summary>
    /// Pomoćna klasa: svaki test dobija SVOJU praznu InMemory bazu (jedinstveno ime = Guid),
    /// kontroler sa prijavljenim korisnikom i TempData rječnikom.
    /// Sva imena svojstava modela su preuzeta iz inicijalizatora objekata u kontrolerima.
    /// </summary>
    public sealed class ConfirmPaymentOkruzenje : IDisposable
    {
        public const string UserId = "user-1";
        public const string UserEmail = "user1@test.ba";

        private readonly DbContextOptions<ApplicationDbContext> _options;

        public ApplicationDbContext Ctx { get; }
        public RezervacijaController Controller { get; }

        /// <param name="claimId">vrijednost NameIdentifier claim-a (po defaultu postojeći korisnik)</param>
        /// <param name="claimName">User.Identity.Name (po defaultu email postojećeg korisnika)</param>
        /// <param name="seedKorisnik">da li u bazu upisati korisnika UserId/UserEmail</param>
        public ConfirmPaymentOkruzenje(string claimId = UserId, string claimName = UserEmail, bool seedKorisnik = true)
        {
            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("vvs_" + Guid.NewGuid())
                .Options;

            Ctx = new ApplicationDbContext(_options);
            Controller = NapraviKontroler(Ctx, claimId, claimName);

            if (seedKorisnik)
                DodajKorisnika(UserId, UserEmail);
        }

        /// <summary>Novi kontekst nad ISTOM bazom - za provjeru da je nešto zaista SPREMLJENO u bazu.</summary>
        public ApplicationDbContext NoviKontekst() => new ApplicationDbContext(_options);

        private static RezervacijaController NapraviKontroler(ApplicationDbContext ctx, string claimId, string claimName)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, claimId),
                new Claim(ClaimTypes.Name, claimName)
            };
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            };

            return new RezervacijaController(ctx)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext },
                TempData = new TempDataDictionary(httpContext, new NullTempDataProvider())
            };
        }

        //  seed helperi 

        public Korisnik DodajKorisnika(string id, string email)
        {
            var k = new Korisnik
            {
                Id = id,
                Ime = "Test",
                Prezime = "Korisnik",
                Email = email,
                UserName = email,
                ClanarinaAktivna = true
            };
            Ctx.Korisnik.Add(k);
            Ctx.SaveChanges();
            return k;
        }

        public LoyaltyProgram DodajLoyalty(string korisnikId, int bodovi)
        {
            var l = new LoyaltyProgram { KorisnikId = korisnikId, UkupniBodovi = bodovi, PopustPoBodu = 0.02 };
            Ctx.LoyaltyProgram.Add(l);
            Ctx.SaveChanges();
            return l;
        }

        public PC DodajPC()
        {
            var pc = new PC { Status = StatusUredjaja.Slobodan, Naziv = "PC", CijenaPoSatu = 5, Model = "M" };
            Ctx.PC.Add(pc);
            Ctx.SaveChanges();
            return pc;
        }

        public PlayStation DodajPlayStation()
        {
            var ps = new PlayStation { Status = StatusUredjaja.Slobodan, Naziv = "PS", CijenaPoSatu = 6 };
            Ctx.PlayStation.Add(ps);
            Ctx.SaveChanges();
            return ps;
        }

        public XBox DodajXBox()
        {
            var x = new XBox { Status = StatusUredjaja.Slobodan, Naziv = "XB", CijenaPoSatu = 6 };
            Ctx.XBox.Add(x);
            Ctx.SaveChanges();
            return x;
        }

        public Rezervacija DodajRezervaciju(int uredjajId, DateTime od, DateTime @do,
            StatusRezervacije status = StatusRezervacije.Aktivna, string korisnikId = "drugi-korisnik")
        {
            var r = new Rezervacija
            {
                UredjajId = uredjajId,
                VrijemeOd = od,
                VrijemeDo = @do,
                Status = status,
                KorisnikId = korisnikId
            };
            Ctx.Rezervacija.Add(r);
            Ctx.SaveChanges();
            return r;
        }

        //  datumi 

        /// <summary>Sutra 00:00 - svi sati tog dana su sigurno u budućnosti.</summary>
        public static DateTime Sutra => DateTime.Today.AddDays(1);

        /// <summary>Jučer 00:00 - svi sati tog dana su sigurno u prošlosti.</summary>
        public static DateTime Jucer => DateTime.Today.AddDays(-1);

        public void Dispose() => Ctx.Dispose();

        private sealed class NullTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }
    }
}
