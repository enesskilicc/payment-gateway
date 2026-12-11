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
}