using Aplikacija.Controllers;
using Aplikacija.Models;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Aplikacija.Benchmark;

[MemoryDiagnoser]
public class UserCreateBenchmark
{
    private SqliteConnection _connection;
    private ApplicationDbContext _context;
    private RezervacijaController _controller;
    private static readonly DateTime Dan = new DateTime(2026, 12, 20);
    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=False"); _connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>
       ().UseSqlite(_connection).Options;
        _context = new ApplicationDbContext(options);
        _context.Database.EnsureCreated();
        _context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF;");
        for (int i = 1; i <= 20; i++)
            _context.PC.Add(new PC
            {
                Id = i,
                Naziv = $"PC {i}",
                CijenaPoSatu = 5
        });
        for (int i = 0; i < 300; i++)
            _context.Rezervacija.Add(new Rezervacija
            {
                UredjajId = 1 + i % 20,
                Status = StatusRezervacije.Aktivna,
                VrijemeOd = Dan.AddHours(9 + i % 12),
                VrijemeDo = Dan.AddHours(10 + i % 12)
            });
        _context.LoyaltyProgram.Add(new LoyaltyProgram { KorisnikId = "user-1", UkupniBodovi = 100 });
        foreach (var entry in _context.ChangeTracker.Entries())
            foreach (var p in entry.Properties)
                if (!p.Metadata.IsNullable
                    && p.Metadata.ClrType == typeof(string)
                    && p.CurrentValue == null)
                {
                    p.CurrentValue = "test";
                }
        _context.SaveChanges();
        _controller = new RezervacijaController(_context);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        new[] { new Claim(ClaimTypes.NameIdentifier, "user-1") },
       "test"));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext =
       new DefaultHttpContext { User = user }
        };
    }
 [GlobalCleanup]
    public void Cleanup() { _context.Dispose(); _connection.Dispose(); }
    [Benchmark(Baseline = true)]
    public Task<IActionResult> Original() =>
   _controller.UserCreate(Dan, "PC");
    [Benchmark]
    public Task<IActionResult> Tuning1() =>
   _controller.UserCreate1(Dan, "PC");
    [Benchmark]
    public Task<IActionResult> Tuning2() =>
   _controller.UserCreate2(Dan, "PC");
    [Benchmark]
    public Task<IActionResult> Tuning3() =>
   _controller.UserCreate3(Dan, "PC");
    [Benchmark]
    public Task<IActionResult> Tuning4() =>
   _controller.UserCreate4(Dan, "PC");
}

/*
class Program
{
    static void Main() => BenchmarkRunner.Run<UserCreateBenchmark>();
}
*/
/*class Program
{
<<<<<<< HEAD
    static void Main() => BenchmarkRunner.Run<ConfirmPaymentBenchmarks>();
}*/

/*class Program
{
    static void Main() =>
        BenchmarkRunner.Run<UcitajIzVanjskogSistemaBenchmarks>();
}*/
=======
   /*class Program{ static async Task Main(string[] args)
    {
        if (args is ["index-provjera"])
            await HomeIndexProvjera.PokreniAsync();
        else if (args is ["index"])
            BenchmarkRunner.Run<HomeIndexBenchmarks>();
        else
            BenchmarkRunner.Run<ConfirmPaymentBenchmarks>();
    }
}*/

