using System;
using System.Linq;
using System.Threading.Tasks;
using Aplikacija.Controllers;
using Aplikacija.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aplikacija.Tests.ConfirmPaymentTestovi
{
    /// <summary>
    /// White-box testovi metode RezervacijaController.ConfirmPayment (V(G) = 21).
    /// Isti testovi se izvršavaju nad baseline metodom i nad svim tuning/refaktoring varijantama
    /// (izvedene klase na dnu fajla) - tako služe i kao REGRESIONI testovi: dokaz da optimizacije
    /// ne mijenjaju ponašanje.
    ///
    /// Oznake čvorova (N1..N30) odgovaraju CFG dijagramu u izvještaju (dodatak_izvjestaja/.../cfg.png).
    /// </summary>
    [TestClass]
    public abstract class ConfirmPaymentWhiteBoxTests
    {
        protected abstract Task<IActionResult> Pokreni(RezervacijaController c, DateTime datum,
            string sati, string tip, string metoda, double total, int bodovi);

        // Pomoćna provjera: očekuje tačno izuzetak tipa T (MSTest verzijski neovisno)
        private static async Task TvrdiIzuzetakAsync<T>(Func<Task> akcija) where T : Exception
        {
            try
            {
                await akcija();
            }
            catch (T)
            {
                return;
            }
            Assert.Fail($"Očekivan izuzetak {typeof(T).Name}, ali nije bačen.");
        }

        //  pomoćne provjere 
        private static void AssertGreska(IActionResult r, ConfirmPaymentOkruzenje env)
        {
            var red = r as RedirectToActionResult;
            Assert.IsNotNull(red, "Očekivan je RedirectToActionResult.");
            Assert.AreEqual("UserCreate", red.ActionName);
            Assert.IsTrue(env.Controller.TempData.ContainsKey("Greska"));
        }

        private static void AssertUspjeh(IActionResult r)
        {
            var red = r as RedirectToActionResult;
            Assert.IsNotNull(red, "Očekivan je RedirectToActionResult.");
            Assert.AreEqual("Index", red.ActionName);
            Assert.AreEqual("Home", red.ControllerName);
        }


        // 1) STATEMENT / BRANCH COVERAGE - korisnik


        // White-box tehnika: Branch coverage (N1 = true) – slučaj: korisnik ne postoji ni po Id ni po email-u -> greška
        [TestMethod]
        public async Task TC01_KorisnikNePostoji_VracaGresku()
        {
            using var env = new ConfirmPaymentOkruzenje(claimId: "nepoznat", claimName: "nepoznat@x.ba", seedKorisnik: false);
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertGreska(r, env);
            Assert.AreEqual(0, env.NoviKontekst().Rezervacija.Count());
        }

        // White-box tehnika: Condition coverage (drugi operand || u lambdi: k.Email == User.Identity.Name)
        // – slučaj: Id iz claim-a ne postoji, ali korisnik se nalazi po email-u
        [TestMethod]
        public async Task TC02_KorisnikPronadjenSamoPoEmailu_Uspjeh()
        {
            using var env = new ConfirmPaymentOkruzenje(claimId: "nema-takvog-id", claimName: ConfirmPaymentOkruzenje.UserEmail);
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(ConfirmPaymentOkruzenje.UserId, env.NoviKontekst().Rezervacija.Single().KorisnikId);
        }


        // 2) LOYALTY – MC/DC za uslov (loyalty != null && loyaltyPointsToUse >= 50) + granične vrijednosti


        // White-box tehnika: Statement + Branch coverage (sretni put, N1 false..N30) – slučaj: PC, 1 sat, bez loyalty zapisa
        [TestMethod]
        public async Task TC03_SretniPut_PC_BezLoyalty()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            var rez = db.Rezervacija.Single();
            Assert.AreEqual(pc.Id, rez.UredjajId);
            Assert.AreEqual(StatusRezervacije.Aktivna, rez.Status);
            Assert.AreEqual(ConfirmPaymentOkruzenje.Sutra.AddHours(10), rez.VrijemeOd);
            Assert.AreEqual(ConfirmPaymentOkruzenje.Sutra.AddHours(11), rez.VrijemeDo);
            var pl = db.Placanje.Single();
            Assert.AreEqual(10.0, pl.Iznos, 1e-6);
            Assert.AreEqual("Kartica", pl.MetodaPlacanja);
            Assert.AreEqual(rez.Id, pl.RezervacijaId);
        }

        // White-box tehnika: MC/DC (uslov A = loyalty != null je FALSE, B nebitno) – slučaj: loyalty null, traži se 100 bodova
        [TestMethod]
        public async Task TC04_MCDC_LoyaltyNull_BodoviSeIgnorisu()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 100);

            AssertUspjeh(r);
            Assert.AreEqual(10.0, env.NoviKontekst().Placanje.Single().Iznos, 1e-6);
        }

        // White-box tehnika: MC/DC (A = true, B = loyaltyPointsToUse >= 50 FALSE) + granična vrijednost 49
        // – slučaj: korisnik ima 200 bodova, traži 49 -> popust se ne primjenjuje
        [TestMethod]
        public async Task TC05_MCDC_49Bodova_BezPopusta()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();
            env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 200);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 49);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(200, db.LoyaltyProgram.Single().UkupniBodovi);
            Assert.AreEqual(10.0, db.Placanje.Single().Iznos, 1e-6);
        }

        // White-box tehnika: MC/DC (A = true, B = TRUE) + granična vrijednost 50 (grana N5 false, N7 false)
        // – slučaj: 200 bodova, traži 50, cijena 10 -> popust 1.0 KM, ostaje 150 bodova
        [TestMethod]
        public async Task TC06_MCDC_50Bodova_PopustPrimijenjen()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();
            env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 200);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 50);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(150, db.LoyaltyProgram.Single().UkupniBodovi);
            Assert.AreEqual(9.0, db.Placanje.Single().Iznos, 1e-6);
        }

        // White-box tehnika: Branch coverage (N5 true: loyaltyPointsToUse > UkupniBodovi)
        // – slučaj: ima 80 bodova, traži 100 -> koristi se 80, popust 1.6, ostaje 0 bodova
        [TestMethod]
        public async Task TC07_TrazenoViseBodovaNegoImaKorisnik_Ogranicenje()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();
            env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 80);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 100);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(0, db.LoyaltyProgram.Single().UkupniBodovi);
            Assert.AreEqual(8.4, db.Placanje.Single().Iznos, 1e-6);
        }

        // White-box tehnika: Branch coverage (N7 true: popust > totalPrice) + Data-flow (def loyaltyPointsToUse -> use)
        // – slučaj: 1000 bodova, traži 500 (popust 10 KM) a cijena samo 4 KM -> popust se ograniči na 4 KM = 200 bodova
        [TestMethod]
        public async Task TC08_PopustVeciOdCijene_OgranicenNaCijenu()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();
            env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 1000);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 4, 500);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(800, db.LoyaltyProgram.Single().UkupniBodovi);
            Assert.AreEqual(0.0, db.Placanje.Single().Iznos, 1e-6);
        }


        // 3) VRIJEME – prošli sat (N11 true -> continue)


        // White-box tehnika: Loop coverage (petlja po satima: 1 iteracija koja se preskače) + Branch coverage (N11 true)
        // – slučaj: jedini izabrani sat je u prošlosti -> ništa se ne rezerviše, ali se vraća uspjeh
        [TestMethod]
        public async Task TC09_SamoProsliSat_NistaSeNeRezervise()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Jucer, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(0, db.Rezervacija.Count());
            Assert.AreEqual(0, db.Placanje.Count());
        }

        // White-box tehnika: Loop coverage (petlja po satima: 2 iteracije, obje se preskaču) + Path coverage (bazna putanja 1-3-10-11-10-11-10-30)
        // – slučaj: oba izabrana sata ("10,11") su u prošlosti
        [TestMethod]
        public async Task TC32_DvaProsliSata_NistaSeNeRezervise()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Jucer, "10,11", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(0, env.NoviKontekst().Rezervacija.Count());
        }


        // 4) TIP UREĐAJA – N12/N17/N22


        // White-box tehnika: Branch coverage (N17 true) – slučaj: tip "PlayStation"
        [TestMethod]
        public async Task TC10_PlayStation_Uspjeh()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var ps = env.DodajPlayStation();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PlayStation", "Gotovina", 12, 0);

            AssertUspjeh(r);
            Assert.AreEqual(ps.Id, env.NoviKontekst().Rezervacija.Single().UredjajId);
        }

        // White-box tehnika: Branch coverage (N22 true) – slučaj: tip "XBox"
        [TestMethod]
        public async Task TC11_XBox_Uspjeh()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var x = env.DodajXBox();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "XBox", "Gotovina", 12, 0);

            AssertUspjeh(r);
            Assert.AreEqual(x.Id, env.NoviKontekst().Rezervacija.Single().UredjajId);
        }

        // White-box tehnika: Branch coverage (N12, N17, N22 sve false) – slučaj: nepoznat tip uređaja -> nema slobodnog -> greška
        [TestMethod]
        public async Task TC12_NepoznatTipUredjaja_Greska()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "Laptop", "Kartica", 10, 0);

            AssertGreska(r, env);
            Assert.AreEqual(0, env.NoviKontekst().Rezervacija.Count());
        }


        // 5) PETLJA PO UREĐAJIMA – 0 / 1 / 2 / više iteracija (N13..N16)


        // White-box tehnika: Loop coverage (petlja po uređajima: 0 iteracija) – slučaj: u bazi nema nijednog PC-a
        [TestMethod]
        public async Task TC13_Petlja_NulaUredjaja_Greska()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPlayStation(); // postoji uređaj, ali ne traženog tipa

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertGreska(r, env);
        }

        // White-box tehnika: Loop coverage (2 iteracije; N15 true pa false) + Branch coverage (zauzet = true)
        // – slučaj: prvi PC je zauzet u tom terminu, drugi je slobodan -> bira se drugi
        [TestMethod]
        public async Task TC14_Petlja_PrviZauzet_BiraDrugi()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc1 = env.DodajPC();
            var pc2 = env.DodajPC();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(pc1.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(pc2.Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }

        // White-box tehnika: Loop coverage (petlja se iscrpi bez prekida) + Branch coverage (N27 true)
        // – slučaj: svi PC-evi zauzeti -> greška
        [TestMethod]
        public async Task TC15_Petlja_SviZauzeti_Greska()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            foreach (var pc in new[] { env.DodajPC(), env.DodajPC(), env.DodajPC() })
                env.DodajRezervaciju(pc.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertGreska(r, env);
        }

        // White-box tehnika: Loop coverage (petlja po uređajima: "mnogo" iteracija, prekid na zadnjem)
        // – slučaj: 5 PC-eva, prva 4 zauzeta, bira se peti
        [TestMethod]
        public async Task TC16_Petlja_ViseIteracija_PrekidNaZadnjem()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pcs = Enumerable.Range(0, 5).Select(_ => env.DodajPC()).ToList();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            foreach (var pc in pcs.Take(4))
                env.DodajRezervaciju(pc.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(pcs[4].Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }


        // 6) USLOV ZAUZETOSTI – Condition coverage / MC/DC za
        // r.Status == Aktivna && r.UredjajId == id && r.VrijemeOd < vrijemeDo && r.VrijemeDo > vrijemeOd

        // White-box tehnika: Condition coverage (Status == Aktivna je FALSE) – slučaj: preklapajuća rezervacija koja je Otkazana ne blokira
        [TestMethod]
        public async Task TC17_Zauzetost_NeaktivnaRezervacijaNeBlokira()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(pc.Id, od, od.AddHours(1), StatusRezervacije.Otkazana);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(pc.Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }

        // White-box tehnika: Condition coverage (UredjajId == id je FALSE) – slučaj: zauzet je samo DRUGI uređaj, prvi je slobodan
        [TestMethod]
        public async Task TC18_Zauzetost_ZauzetDrugiUredjaj_PrviSeBira()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc1 = env.DodajPC();
            var pc2 = env.DodajPC();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(pc2.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(pc1.Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }

        // White-box tehnika: Boundary value + Condition coverage (r.VrijemeDo > vrijemeOd je FALSE, jednakost)
        // – slučaj: postojeća rezervacija završava TAČNO kad nova počinje -> uređaj je slobodan
        [TestMethod]
        public async Task TC19_Zauzetost_GranicaPostojecaZavrsavaKadNovaPocinje()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();
            var pocetak = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(pc.Id, pocetak.AddHours(-1), pocetak);

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(2, env.NoviKontekst().Rezervacija.Count());
        }

        // White-box tehnika: Boundary value + Condition coverage (r.VrijemeOd < vrijemeDo je FALSE, jednakost)
        // – slučaj: postojeća rezervacija počinje TAČNO kad nova završava -> uređaj je slobodan
        [TestMethod]
        public async Task TC20_Zauzetost_GranicaPostojecaPocinjeKadNovaZavrsava()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();
            var kraj = ConfirmPaymentOkruzenje.Sutra.AddHours(11);
            env.DodajRezervaciju(pc.Id, kraj, kraj.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(2, env.NoviKontekst().Rezervacija.Count());
        }

        // White-box tehnika: Condition coverage (sva 4 uslova TRUE – djelimično preklapanje)
        // – slučaj: postojeća rezervacija 10:30-11:30 preklapa termin 10-11 -> uređaj zauzet -> greška
        [TestMethod]
        public async Task TC21_Zauzetost_DjelimicnoPreklapanje_Zauzet()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10).AddMinutes(30);
            env.DodajRezervaciju(pc.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PC", "Kartica", 10, 0);

            AssertGreska(r, env);
        }


        // 7) PETLJA PO SATIMA – 2 i 3 iteracije + Data-flow (finalPrice -> Iznos)


        // White-box tehnika: Loop coverage (petlja po satima: 2 iteracije) + Data-flow (def finalPrice -> use Iznos)
        // – slučaj: sati "10,11", ukupno 10 KM -> dva plaćanja po 5 KM
        [TestMethod]
        public async Task TC22_Petlja_DvaSata_IznosPodijeljen()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10,11", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(2, db.Rezervacija.Count());
            foreach (var p in db.Placanje.ToList())
                Assert.AreEqual(5.0, p.Iznos, 1e-6);
            Assert.AreEqual(2, db.Placanje.Count());
        }

        // White-box tehnika: Loop coverage (petlja po satima: više iteracija, 3) – slučaj: sati "10,11,12"
        [TestMethod]
        public async Task TC23_Petlja_TriSata()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10,11,12", "PC", "Kartica", 9, 0);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(3, db.Rezervacija.Count());
            foreach (var p in db.Placanje.ToList())
                Assert.AreEqual(3.0, p.Iznos, 1e-6);
        }

        // White-box tehnika: Path coverage (put: prošli sat -> continue, zatim budući sat -> rezervacija)
        // – slučaj: sati "0,24" za današnji datum; dokumentuje da Iznos = ukupno / BROJ SVIH izabranih sati (i preskočenih) = 5
        [TestMethod]
        public async Task TC24_Putanja_ProsliPaBuduci_IznosDijeliSaSvimSatima()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, DateTime.Today, "0,24", "PC", "Kartica", 10, 0);

            AssertUspjeh(r);
            var db = env.NoviKontekst();
            Assert.AreEqual(1, db.Rezervacija.Count());
            Assert.AreEqual(5.0, db.Placanje.Single().Iznos, 1e-6);
        }


        // 7b) PlayStation / XBox petlje – grane koje PC testovi ne pokrivaju (čvorovi 18–21 i 23–26)


        // White-box tehnika: Loop coverage (petlja PlayStation: 2 iteracije) + Branch coverage (N20 false -> 18)
        // – slučaj: prvi PlayStation zauzet, drugi slobodan
        [TestMethod]
        public async Task TC28_PlayStation_PrviZauzet_BiraDrugi()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var ps1 = env.DodajPlayStation();
            var ps2 = env.DodajPlayStation();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(ps1.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PlayStation", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(ps2.Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }

        // White-box tehnika: Loop coverage (petlja XBox: 2 iteracije) + Branch coverage (N25 false -> 23)
        // – slučaj: prvi XBox zauzet, drugi slobodan
        [TestMethod]
        public async Task TC29_XBox_PrviZauzet_BiraDrugi()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var x1 = env.DodajXBox();
            var x2 = env.DodajXBox();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(x1.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "XBox", "Kartica", 10, 0);

            AssertUspjeh(r);
            Assert.AreEqual(x2.Id, env.NoviKontekst().Rezervacija.Single(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId).UredjajId);
        }

        // White-box tehnika: Loop coverage (petlja PlayStation: 0 iteracija, N18 false)
        // – slučaj: tip "PlayStation", a u bazi postoji samo PC -> greška
        [TestMethod]
        public async Task TC30_PlayStation_NemaUredjaja_Greska()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "PlayStation", "Kartica", 10, 0);

            AssertGreska(r, env);
        }

        // White-box tehnika: Loop coverage (petlja XBox iscrpljena bez prekida, N23 false)
        // – slučaj: jedini XBox je zauzet -> greška
        [TestMethod]
        public async Task TC31_XBox_SviZauzeti_Greska()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var x = env.DodajXBox();
            var od = ConfirmPaymentOkruzenje.Sutra.AddHours(10);
            env.DodajRezervaciju(x.Id, od, od.AddHours(1));

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10", "XBox", "Kartica", 10, 0);

            AssertGreska(r, env);
        }


        // 8) DEFEKT KOJI SE DOKUMENTUJE (ne ispravlja – refaktoring ne smije mijenjati ponašanje)


        // White-box tehnika: Path coverage (put: 1. sat uspije -> SaveChanges, 2. sat nema uređaja -> izlaz sa greškom) + Data-flow
        // – slučaj: djelimičan neuspjeh; rezervacija i odbijeni loyalty bodovi su već SPREMLJENI, plaćanje NIJE
        [TestMethod]
        public async Task TC25_DjelimicanNeuspjeh_RezervacijaSpremljenaPlacanjeNije()
        {
            using var env = new ConfirmPaymentOkruzenje();
            var pc = env.DodajPC();
            env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 200);
            var od11 = ConfirmPaymentOkruzenje.Sutra.AddHours(11);
            env.DodajRezervaciju(pc.Id, od11, od11.AddHours(1)); // drugi korisnik zauzima 11h

            var r = await Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "10,11", "PC", "Kartica", 10, 50);

            AssertGreska(r, env);
            var db = env.NoviKontekst();
            Assert.AreEqual(1, db.Rezervacija.Count(x => x.KorisnikId == ConfirmPaymentOkruzenje.UserId));
            Assert.AreEqual(0, db.Placanje.Count());
            Assert.AreEqual(150, db.LoyaltyProgram.Single().UkupniBodovi);
        }


        // 9) NEISPRAVAN ULAZ


        // White-box tehnika: Data-flow / exception path (int.Parse) – slučaj: sati "abc" -> FormatException
        [TestMethod]
        public async Task TC26_NeispravanFormatSati_FormatException()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            await TvrdiIzuzetakAsync<FormatException>(() =>
                Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, "abc", "PC", "Kartica", 10, 0));
        }

        // White-box tehnika: Data-flow / exception path (selectedHours.Split) – slučaj: selectedHours == null
        [TestMethod]
        public async Task TC27_NullSati_NullReferenceException()
        {
            using var env = new ConfirmPaymentOkruzenje();
            env.DodajPC();

            await TvrdiIzuzetakAsync<NullReferenceException>(() =>
                Pokreni(env.Controller, ConfirmPaymentOkruzenje.Sutra, null, "PC", "Kartica", 10, 0));
        }
    }

    //  konkretne klase: jedna po fazi 

    /// Faza 0 - originalna metoda (baseline).
    [TestClass]
    public class ConfirmPayment0Tests : ConfirmPaymentWhiteBoxTests
    {
        protected override Task<IActionResult> Pokreni(RezervacijaController c, DateTime d, string s, string t, string m, double p, int b)
            => c.ConfirmPayment(d, s, t, m, p, b);
    }

    /// Faza 1 - keširanje + lazy evaluacija.
    [TestClass]
    public class ConfirmPayment1Tests : ConfirmPaymentWhiteBoxTests
    {
        protected override Task<IActionResult> Pokreni(RezervacijaController c, DateTime d, string s, string t, string m, double p, int b)
            => c.ConfirmPayment1(d, s, t, m, p, b);
    }

    /// Faza 2 - eliminacija redundantnih izraza + izdvajanje invarijanti iz petlje.
    [TestClass]
    public class ConfirmPayment2Tests : ConfirmPaymentWhiteBoxTests
    {
        protected override Task<IActionResult> Pokreni(RezervacijaController c, DateTime d, string s, string t, string m, double p, int b)
            => c.ConfirmPayment2(d, s, t, m, p, b);
    }

    /// Faza 3 - unswitching + lookup.
    [TestClass]
    public class ConfirmPayment3Tests : ConfirmPaymentWhiteBoxTests
    {
        protected override Task<IActionResult> Pokreni(RezervacijaController c, DateTime d, string s, string t, string m, double p, int b)
            => c.ConfirmPayment3(d, s, t, m, p, b);
    }

    /// Faza 4 - refaktorisana verzija.
    [TestClass]
    public class ConfirmPayment4Tests : ConfirmPaymentWhiteBoxTests
    {
        protected override Task<IActionResult> Pokreni(RezervacijaController c, DateTime d, string s, string t, string m, double p, int b)
            => c.ConfirmPayment4(d, s, t, m, p, b);
    }
}