using System;
using System.Linq;
using System.Threading.Tasks;
using Aplikacija.Tests.ConfirmPaymentTestovi;
using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Mvc;

namespace Aplikacija.Benchmark
{
    [MemoryDiagnoser]
    [SimpleJob(warmupCount: 3, iterationCount: 30, invocationCount: 1)]
    public class ConfirmPaymentBenchmarks
    {
        private ConfirmPaymentOkruzenje _env = null!;
        private static readonly DateTime Datum = DateTime.Today.AddDays(1);

        [IterationSetup]
        public void Setup()
        {
            _env = new ConfirmPaymentOkruzenje();
            for (int i = 0; i < 6; i++) _env.DodajPC();

            var pcs = _env.Ctx.PC.OrderBy(p => p.Id).ToList();
            for (int sat = 10; sat <= 13; sat++)
            {
                var od = Datum.AddHours(sat);
                for (int i = 0; i < 4; i++)
                    _env.DodajRezervaciju(pcs[i].Id, od, od.AddHours(1));
            }
            _env.DodajLoyalty(ConfirmPaymentOkruzenje.UserId, 200);
        }

        [IterationCleanup]
        public void Cleanup() => _env.Dispose();

        [Benchmark(Baseline = true, Description = "0 - original")]
        public Task<IActionResult> Faza0() => _env.Controller.ConfirmPayment(Datum, "10,11,12,13", "PC", "Kartica", 40, 100);

        [Benchmark(Description = "1 - kesiranje + lazy")]
        public Task<IActionResult> Faza1() => _env.Controller.ConfirmPayment1(Datum, "10,11,12,13", "PC", "Kartica", 40, 100);

        [Benchmark(Description = "2 - redundantni izrazi")]
        public Task<IActionResult> Faza2() => _env.Controller.ConfirmPayment2(Datum, "10,11,12,13", "PC", "Kartica", 40, 100);

        [Benchmark(Description = "3 - unswitching + lookup")]
        public Task<IActionResult> Faza3() => _env.Controller.ConfirmPayment3(Datum, "10,11,12,13", "PC", "Kartica", 40, 100);

        [Benchmark(Description = "4 - refaktoring")]
        public Task<IActionResult> Faza4() => _env.Controller.ConfirmPayment4(Datum, "10,11,12,13", "PC", "Kartica", 40, 100);
    }
}
