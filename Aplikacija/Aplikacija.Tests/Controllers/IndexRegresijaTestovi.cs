using Aplikacija.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Aplikacija.Tests.Controllers;

// Iste ulaze i očekivanja iz IndexWhiteBoxTestovi provjeravamo za svaku fazu.
[TestClass]
public sealed class Index1RegresijaTestovi : IndexWhiteBoxTestovi
{
    protected override Task<IActionResult> Pozovi(HomeController kontroler) => kontroler.Index1();
}

[TestClass]
public sealed class Index2RegresijaTestovi : IndexWhiteBoxTestovi
{
    protected override Task<IActionResult> Pozovi(HomeController kontroler) => kontroler.Index2();
}

[TestClass]
public sealed class Index3RegresijaTestovi : IndexWhiteBoxTestovi
{
    protected override Task<IActionResult> Pozovi(HomeController kontroler) => kontroler.Index3();
}

[TestClass]
public sealed class Index4RegresijaTestovi : IndexWhiteBoxTestovi
{
    protected override Task<IActionResult> Pozovi(HomeController kontroler) => kontroler.Index4();
}
