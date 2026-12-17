using Aplikacija.Controllers;
using Aplikacija.Models;
using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text.Json;

namespace Aplikacija.Benchmark
{
    [MemoryDiagnoser]
    [SimpleJob(warmupCount: 3, iterationCount: 30, invocationCount: 1)]
    public class UcitajIzVanjskogSistemaBenchmarks
    {
        private SqliteConnection _connection = null!;
        private ApplicationDbContext _context = null!;
        private TakmicenjeController _controller = null!;
        private HttpClient _client = null!;

        private static readonly DateTime Dan = DateTime.Today;

        [IterationSetup]
        public void Setup()
        {
            // Kreiranje privremene SQLite baze
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new ApplicationDbContext(options);
            _context.Database.EnsureCreated();

            // Dodavanje 50 proslih takmicenja
            for (int i = 0; i < 50; i++)
            {
                _context.Takmicenje.Add(new Takmicenje
                {
                    Naziv = $"Prosli turnir {i}",
                    Igra = "League of Legends",
                    Datum = Dan.AddDays(-1)
                });
            }

            // Dodavanje 100 postojecih takmicenja
            for (int i = 0; i < 100; i++)
            {
                _context.Takmicenje.Add(new Takmicenje
                {
                    Naziv = $"Turnir {i}",
                    Igra = "League of Legends",
                    Datum = Dan.AddDays(5)
                });
            }

            _context.SaveChanges();
            _context.ChangeTracker.Clear();

            // Simulacija odgovora API-ja sa 300 takmicenja
            var podaci = Enumerable.Range(0, 300)
                .Select(i => new
                {
                    name = $"Turnir {i}",
                    begin_at = i % 2 == 0
                        ? Dan.AddDays(5).ToString("yyyy-MM-dd")
                        : null,
                    videogame = new
                    {
                        name = "League of Legends"
                    }
                })
                .ToList();

            string json = JsonSerializer.Serialize(podaci);

            // Simuliranje HTTP odgovora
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

            _client = new HttpClient(handler.Object);

            var factory = new Mock<IHttpClientFactory>();

            factory.Setup(f => f.CreateClient(It.IsAny<string>()))
                .Returns(_client);

            var konfiguracija = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["PandaScore:ApiUrl"] =
                            "https://test.example.com/matches",

                        ["PandaScore:Token"] = "test-token"
                    })
                .Build();

            // Kreiranje kontrolera
            _controller = new TakmicenjeController(
                _context,
                factory.Object,
                konfiguracija);

            _controller.TempData = new TempDataDictionary(
                new DefaultHttpContext(),
                Mock.Of<ITempDataProvider>());
        }

        [IterationCleanup]
        public void Cleanup()
        {
            _client.Dispose();
            _context.Dispose();
            _connection.Dispose();
        }

        [Benchmark(Baseline = true, Description = "0 - original")]
        public Task<IActionResult> Faza0()
        {
            return _controller.UcitajIzVanjskogSistema();
        }

        [Benchmark(Description = "1 - Lazy evaluacija")]
        public Task<IActionResult> Faza1()
        {
            return _controller.UcitajIzVanjskogSistema1();
        }

        [Benchmark(Description = "2 - Kesiranje")]
        public Task<IActionResult> Faza2()
        {
            return _controller.UcitajIzVanjskogSistema2();
        }

        [Benchmark(Description = "3 - Suplementarni indeks")]
        public Task<IActionResult> Faza3()
        {
            return _controller.UcitajIzVanjskogSistema3();
        }
    }
}