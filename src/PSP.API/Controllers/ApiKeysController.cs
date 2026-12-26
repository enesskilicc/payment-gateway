using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PSP.API.Authentication;
using PSP.APPLICATION.ApiKeys;

namespace PSP.API.Controllers
{
    [Route("api/merchants/me/api-keys")]
    [ApiController]
    public class ApiKeysController : ControllerBase
    {
        private readonly ApiKeyService _apiKeyService;

        public ApiKeysController(ApiKeyService apiKeyService)
        {
            _apiKeyService = apiKeyService;
        }
        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelWrite)]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var apiKey = await _apiKeyService.CreateAsync(merchantId, cancellationToken);

            if (apiKey is null)
                return NotFound();

            return StatusCode(201, apiKey);
        }
        [HttpDelete("{keyId:guid}")]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelWrite)]
        public async Task<IActionResult> Revoke(Guid keyId, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var result = await _apiKeyService.RevokeAsync(keyId, merchantId, cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpGet]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelRead)]
        public async Task<IActionResult> List(CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var result = await _apiKeyService.ListAsync(merchantId,cancellationToken);
            
            return Ok(result);
        }
    }
}
