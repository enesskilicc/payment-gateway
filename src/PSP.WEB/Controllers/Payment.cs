using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PSP.WEB.Services;

namespace PSP.WEB.Controllers;

[Authorize]
public class Payment : Controller
{
    private readonly PspApiClient _pspApiClient;

    public Payment(PspApiClient pspApiClient)
    {
        _pspApiClient = pspApiClient;
    }
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var list = await _pspApiClient.GetPaymentsAsync(1,null,null,cancellationToken);
        return View(list);
    }

    [HttpGet]
    [Authorize(Roles = PanelRoles.Admin)]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Roles = PanelRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        var (statusCode, content) = await _pspApiClient.CreatePaymentAsync(body, idempotencyKey, cancellationToken);

        return new ContentResult { StatusCode = statusCode, Content = content, ContentType = "application/json" };
    }
}
