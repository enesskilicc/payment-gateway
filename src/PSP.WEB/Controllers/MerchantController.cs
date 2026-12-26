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

    #region Api Keys

    public async Task<IActionResult> ApiKeys(CancellationToken cancellationToken)
    {
        var apiKeyList = await _apiClient.GetApiKeysAsync(cancellationToken);
        return View(apiKeyList);
    }

    [HttpPost]
    [Authorize(Roles = PanelRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateApiKey(CancellationToken cancellationToken)
    {
        var result = await _apiClient.CreateApiKey(cancellationToken);
        TempData["NewApiKey"] = result.ApiKey;
        return RedirectToAction(nameof(ApiKeys));
    }

    [HttpPost]
    [Authorize(Roles = PanelRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeApiKey(Guid keyId, CancellationToken cancellationToken)
    {
        var revoked = await _apiClient.RevokeApiKeyAsync(keyId, cancellationToken);

        if (revoked)
            TempData["SuccessMessage"] = "Anahtar iptal edildi. Bu anahtarla yapılan istekler artık 401 alacak.";
        else
            TempData["ErrorMessage"] = "Anahtar iptal edilemedi. Daha önce iptal edilmiş ya da bulunamıyor olabilir.";

        return RedirectToAction(nameof(ApiKeys));

    }

    #endregion

    public IActionResult APiIntegration()
    {
        return View();
    }
}