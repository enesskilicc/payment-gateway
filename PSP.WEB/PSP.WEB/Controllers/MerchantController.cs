using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PSP.WEB.Services;

namespace PSP.WEB.Controllers;

[Authorize]
public class MerchantController : Controller
{
    private readonly PspApiClient _apiClient;

    public MerchantController(PspApiClient apiClient)
    {
         _apiClient = apiClient;
    }
    public async Task<IActionResult> MerchantInfo(CancellationToken cancellationToken)
    {
        var details = await _apiClient.GetMyDetailsAsync(cancellationToken);
        
        return View(details);
    }
}