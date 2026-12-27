using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PSP.API.Authentication;
using PSP.CONTRACTS;

namespace PSP.API.Controllers
{
    [Route("api/merchants/me/api-keys")]
    [ApiController]
    public class ApiKeysController : ControllerBase
    {
        private readonly CoreClient _coreClient;

        public ApiKeysController(CoreClient coreClient)
        {
            _coreClient = coreClient;
        }
        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelWrite)]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var apiKey = await _coreClient.CreateApiKeyAsync(merchantId, cancellationToken);

            if (apiKey is null)
                return NotFound();

            return StatusCode(201, apiKey);
        }
        [HttpDelete("{keyId:guid}")]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelWrite)]
        public async Task<IActionResult> Revoke(Guid keyId, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var result = await _coreClient.RevokeApiKeyAsync(merchantId, keyId, cancellationToken);

            if (result is null)
                return NotFound();

            return NoContent();
        }

        [HttpGet]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelRead)]
        public async Task<IActionResult> List(CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var result = await _coreClient.ListApiKeysAsync(merchantId, cancellationToken);
            
            return Ok(result.Items);
        }
    }
}
