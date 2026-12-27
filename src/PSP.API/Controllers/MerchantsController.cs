using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PSP.API.Authentication;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Merchants;

namespace PSP.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MerchantsController : ControllerBase
    {
        private readonly CoreClient _coreClient;

        public MerchantsController(CoreClient coreClient)
        {
            _coreClient = coreClient;
        }
        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.Ops)]
        public async Task<IActionResult> Create(CreateMerchantRequest request, CancellationToken cancellationToken)
        {
            var response = await _coreClient.CreateMerchantAsync(request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = AuthorizationPolicies.Ops)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _coreClient.GetMerchantAsync(id, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpGet("me/details")]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelRead)]
        public async Task<IActionResult> GetDetails(CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.GetMerchantDetailsAsync(merchantId, cancellationToken);
            
            if(response is null)
                return NotFound();
            
            return Ok(response);
        }

        [HttpPut("me/details")]
        [Authorize(Policy = AuthorizationPolicies.MerchantPanelWrite)]
        public async Task<IActionResult> UpdateDetails(UpdateMerchantDetailsRequest request,CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.UpdateMerchantDetailsAsync(merchantId, request, cancellationToken);
            
            if(response is null)
                return NotFound();
            
            
            return Ok(response);
        }
    }
}
