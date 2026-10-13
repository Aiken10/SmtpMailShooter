using Microsoft.AspNetCore.Mvc;

namespace SmtpMailShooter.Controllers;

public sealed class ErrorController : Controller
{
    [Route("/Error")]
    public IActionResult Index() => View("Error");
}
