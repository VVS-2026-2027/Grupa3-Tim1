using Aplikacija.Controllers;
using Aplikacija.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Aplikacija.Tests.Controllers
{
    [TestClass]
    public class UcitajIzVanjskogSistemaWhiteBoxTestovi
    {
        private ApplicationDbContext KreirajContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private TakmicenjeController KreirajController(
            ApplicationDbContext context, string json)
        {
            var handler = new Mock<HttpMessageHandler>();

            handler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(() => new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(json)
                });

            var client = new HttpClient(handler.Object);

            var factory = new Mock<IHttpClientFactory>();

            factory.Setup(f => f.CreateClient(It.IsAny<string>()))
                .Returns(client);

            var konfiguracija = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["PandaScore:ApiUrl"] = "https://test.example.com/matches",
                    ["PandaScore:Token"] = "test-token"
                })
                .Build();

            var controller = new TakmicenjeController(
                context, factory.Object, konfiguracija);

            controller.TempData = new TempDataDictionary(
                new DefaultHttpContext(),
                Mock.Of<ITempDataProvider>());

            return controller;
        }

        // WHITE BOX: bazna putanja P1, pokrivenost iskaza,
        // grana i uslova (podaci == null je TRUE).
        [TestMethod]
        public async Task T01_ApiVracaNull_NemaDodavanjaTakmicenja()
        {
            using var context = KreirajContext();
            var controller = KreirajController(context, "null");

            var rezultat = await controller.UcitajIzVanjskogSistema();

            Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));

            var redirect = (RedirectToActionResult)rezultat;

            Assert.AreEqual("Index", redirect.ActionName);

            Assert.AreEqual(0, await context.Takmicenje.CountAsync());

            Assert.AreEqual(
                "Vanjski sistem trenutno nije vratio nijedno takmičenje.",
                controller.TempData["Poruka"]);
        }

        // WHITE BOX: bazna putanja P2, pokrivenost iskaza i grana.
        // Uslov proslaTakmicenja.Any() je TRUE.
        // Provjerava brisanje proslih takmicenja.
        [TestMethod]
        public async Task T02_PostojiprosloTakmicenje_BriseSeIzBaze()
        {
            using var context = KreirajContext();

            context.Takmicenje.Add(new Takmicenje
            {
                Naziv = "Proslo takmicenje",
                Igra = "League of Legends",
                Datum = DateTime.Today.AddDays(-1)
            });

            await context.SaveChangesAsync();

            var controller = KreirajController(context, "null");

            var rezultat = await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(0, await context.Takmicenje.CountAsync());

            Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));

            Assert.AreEqual("Index",
                ((RedirectToActionResult)rezultat).ActionName);
        }

        // WHITE BOX: bazna putanja P3, pokrivenost grana i uslova.
        // podaci == null je FALSE, podaci.Count == 0 je TRUE.
        [TestMethod]
        public async Task T03_ApiVracaPraznuListu_NemaDodavanja()
        {
            using var context = KreirajContext();
            var controller = KreirajController(context, "[]");

            var rezultat = await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(0, await context.Takmicenje.CountAsync());

            Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));

            Assert.AreEqual("Index",
                ((RedirectToActionResult)rezultat).ActionName);

            Assert.AreEqual(
                "Vanjski sistem trenutno nije vratio nijedno takmičenje.",
                controller.TempData["Poruka"]);
        }

        // WHITE BOX: bazna putanja P5, pokrivenost grana i toka podataka.
        // item.begin_at != null je FALSE, !postoji je FALSE.
        // Koristi se inicijalna vrijednost varijable datum.
        [TestMethod]
        public async Task T04_PostojeciBezDatuma_NeDodajeDuplikat()
        {
            using var context = KreirajContext();

            context.Takmicenje.Add(new Takmicenje
            {
                Naziv = "Turnir A",
                Igra = "League of Legends",
                Datum = DateTime.Today
            });

            await context.SaveChangesAsync();

            string json = @"[
        {
            ""name"": ""Turnir A"",
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(1, await context.Takmicenje.CountAsync());

            Assert.AreEqual(
                "Takmičenja su učitana iz PandaScore vanjskog sistema.",
                controller.TempData["Poruka"]);
        }

        // WHITE BOX: bazna putanja P6, pokrivenost grana.
        // item.begin_at != null je TRUE, !postoji je FALSE.
        // Oba uslova unutar AnyAsync su TRUE.
        [TestMethod]
        public async Task T05_PostojeciSaDatumom_NeDodajeDuplikat()
        {
            using var context = KreirajContext();

            DateTime datum = DateTime.Today.AddDays(5);

            context.Takmicenje.Add(new Takmicenje
            {
                Naziv = "Turnir B",
                Igra = "League of Legends",
                Datum = datum
            });

            await context.SaveChangesAsync();

            string json = $@"[
        {{
            ""name"": ""Turnir B"",
            ""begin_at"": ""{datum:yyyy-MM-dd}""
        }}
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(1, await context.Takmicenje.CountAsync());

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual("Turnir B", takmicenje.Naziv);
            Assert.AreEqual(datum, takmicenje.Datum);
        }

        // WHITE BOX: bazna putanja P7, pokrivenost iskaza,
        // grana i toka podataka.
        // item.begin_at != null je TRUE, !postoji je TRUE.
        // Izvrsava se kreiranje i dodavanje novog takmicenja.
        [TestMethod]
        public async Task T06_NovoTakmicenje_UspjesnoDodano()
        {
            using var context = KreirajContext();

            DateTime datum = DateTime.Today.AddDays(5);

            string json = $@"[
        {{
            ""name"": ""Novi turnir"",
            ""begin_at"": ""{datum:yyyy-MM-dd}"",
            ""videogame"": {{
                ""name"": ""League of Legends""
            }}
        }}
    ]";

            var controller = KreirajController(context, json);

            var rezultat = await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(1, await context.Takmicenje.CountAsync());

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual("Novi turnir", takmicenje.Naziv);
            Assert.AreEqual("League of Legends", takmicenje.Igra);
            Assert.AreEqual(datum, takmicenje.Datum);

            Assert.IsInstanceOfType(rezultat, typeof(RedirectToActionResult));

            Assert.AreEqual("Index",
                ((RedirectToActionResult)rezultat).ActionName);

            Assert.AreEqual(
                "Takmičenja su učitana iz PandaScore vanjskog sistema.",
                controller.TempData["Poruka"]);
        }

        // WHITE BOX: testiranje petlje (Loop coverage).
        // Foreach petlja se izvrsava tacno dva puta.
        // Oba takmicenja su nova i dodaju se u bazu.
        [TestMethod]
        public async Task T07_DvaNovaTakmicenja_ObaDodana()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": ""Turnir A"",
            ""begin_at"": null
        },
        {
            ""name"": ""Turnir B"",
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(2, await context.Takmicenje.CountAsync());

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Turnir A"));

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Turnir B"));
        }

        // WHITE BOX: testiranje petlje i pokrivenost grana.
        // Foreach petlja se izvrsava tri puta.
        // Unutar petlje !postoji ima i TRUE i FALSE vrijednost.
        [TestMethod]
        public async Task T08_ViseTakmicenja_PreskacePostojece()
        {
            using var context = KreirajContext();

            context.Takmicenje.Add(new Takmicenje
            {
                Naziv = "Postojeci turnir",
                Igra = "League of Legends",
                Datum = DateTime.Today
            });

            await context.SaveChangesAsync();

            string json = @"[
        {
            ""name"": ""Novi turnir A"",
            ""begin_at"": null
        },
        {
            ""name"": ""Postojeci turnir"",
            ""begin_at"": null
        },
        {
            ""name"": ""Novi turnir B"",
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(3, await context.Takmicenje.CountAsync());

            Assert.AreEqual(1, await context.Takmicenje
                .CountAsync(t => t.Naziv == "Postojeci turnir"));

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Novi turnir A"));

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Novi turnir B"));
        }

        // WHITE BOX: Condition coverage i MC/DC.
        // Provjerava nezavisni uticaj uslova naziva i datuma
        // na rezultat slozenog && izraza unutar AnyAsync.
        [DataTestMethod]
        [DataRow(true, true, 1)]
        [DataRow(true, false, 2)]
        [DataRow(false, true, 2)]
        [DataRow(false, false, 2)]
        public async Task T09_UslovPostojanjaTakmicenja(
            bool istiNaziv, bool istiDatum, int ocekivaniBroj)
        {
            using var context = KreirajContext();

            DateTime datum = DateTime.Today.AddDays(5);

            context.Takmicenje.Add(new Takmicenje
            {
                Naziv = istiNaziv ? "Turnir A" : "Turnir B",
                Igra = "League of Legends",
                Datum = istiDatum ? datum : datum.AddDays(1)
            });

            await context.SaveChangesAsync();

            string json = $@"[
        {{
            ""name"": ""Turnir A"",
            ""begin_at"": ""{datum:yyyy-MM-dd}""
        }}
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(ocekivaniBroj,
                await context.Takmicenje.CountAsync());
        }

        // WHITE BOX: pokrivenost uslova operatora ?? i ?.
        // item.name je null, ali postoji naziv lige.
        // Naziv takmicenja preuzima se iz item.league.name.
        [TestMethod]
        public async Task T10_NazivNull_KoristiNazivLige()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": null,
            ""league"": {
                ""name"": ""European League""
            },
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual("European League", takmicenje.Naziv);
        }

        // WHITE BOX: pokrivenost operatora ?? i ?.
        // Svi opcionalni podaci su null.
        // Koriste se podrazumijevane vrijednosti.
        [TestMethod]
        public async Task T11_NedostajuPodaci_KoristiZadaneVrijednosti()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": null,
            ""league"": null,
            ""videogame"": null,
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual("Esports Match", takmicenje.Naziv);
            Assert.AreEqual("Game", takmicenje.Igra);
        }

        // WHITE BOX: pokrivenost operatora ?. i ??.
        // Objekti league i videogame postoje,
        // ali njihove name vrijednosti su null.
        [TestMethod]
        public async Task T12_ObjektiPostojeNaziviNull_ZadaneVrijednosti()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": null,
            ""league"": {
                ""name"": null
            },
            ""videogame"": {
                ""name"": null
            },
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual("Esports Match", takmicenje.Naziv);
            Assert.AreEqual("Game", takmicenje.Igra);
        }

        // WHITE BOX: Data flow coverage (def-use).
        // Varijabla datum definisana je sa DateTime.Now,
        // ne mijenja se i koristi se pri kreiranju takmicenja.
        [TestMethod]
        public async Task T13_DatumNull_KoristiTrenutniDatum()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": ""Turnir bez datuma"",
            ""begin_at"": null
        }
    ]";

            var controller = KreirajController(context, json);

            DateTime prije = DateTime.Now;

            await controller.UcitajIzVanjskogSistema();

            DateTime poslije = DateTime.Now;

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.IsTrue(takmicenje.Datum >= prije);
            Assert.IsTrue(takmicenje.Datum <= poslije);
        }

        // WHITE BOX: Data flow coverage.
        // TryParse ne uspijeva, ali mijenja vrijednost
        // varijable datum na DateTime.MinValue.
        // Dokumentuje trenutno ponasanje originalne metode.
        [TestMethod]
        public async Task T14_NeispravanDatum_PostavljaMinValue()
        {
            using var context = KreirajContext();

            string json = @"[
        {
            ""name"": ""Turnir sa neispravnim datumom"",
            ""begin_at"": ""neispravan-datum""
        }
    ]";

            var controller = KreirajController(context, json);

            await controller.UcitajIzVanjskogSistema();

            var takmicenje = await context.Takmicenje.SingleAsync();

            Assert.AreEqual(DateTime.MinValue, takmicenje.Datum);
        }

        // WHITE BOX: pokrivenost uslova i granicnih vrijednosti.
        // Datum prije danasnjeg, jednak danasnjem i nakon danasnjeg.
        // Brise se iskljucivo proslo takmicenje.
        [TestMethod]
        public async Task T15_GranicaDatuma_BriseSamoProslaTakmicenja()
        {
            using var context = KreirajContext();

            context.Takmicenje.AddRange(
                new Takmicenje
                {
                    Naziv = "Jucer",
                    Igra = "League of Legends",
                    Datum = DateTime.Today.AddDays(-1)
                },
                new Takmicenje
                {
                    Naziv = "Danas",
                    Igra = "League of Legends",
                    Datum = DateTime.Today
                },
                new Takmicenje
                {
                    Naziv = "Sutra",
                    Igra = "League of Legends",
                    Datum = DateTime.Today.AddDays(1)
                }
            );

            await context.SaveChangesAsync();

            var controller = KreirajController(context, "[]");

            await controller.UcitajIzVanjskogSistema();

            Assert.AreEqual(2, await context.Takmicenje.CountAsync());

            Assert.IsFalse(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Jucer"));

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Danas"));

            Assert.IsTrue(await context.Takmicenje
                .AnyAsync(t => t.Naziv == "Sutra"));
        }
    }
}