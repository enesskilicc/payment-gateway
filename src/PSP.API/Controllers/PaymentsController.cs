using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PSP.API.Authentication;
using PSP.API.Idempotency;
using PSP.API.Models;
using PSP.CONTRACTS;
using PSP.CONTRACTS.Payments;

namespace PSP.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentsController : ControllerBase
    {
        private readonly CoreClient _coreClient;

        public PaymentsController(CoreClient coreClient)
        {
            _coreClient = coreClient;
        }

        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Create(CreatePaymentRequest request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.CreatePaymentAsync(merchantId, request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { Id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelRead)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.GetPaymentAsync(merchantId, id, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpPost("{id:guid}/confirm")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.ConfirmPaymentAsync(merchantId, id, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }


        [HttpPost("{id:guid}/capture")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Capture(Guid id, CapturePaymentBody request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.CapturePaymentAsync(merchantId, id, request.Amount, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpPost("{id:guid}/void")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Void(Guid id, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.VoidPaymentAsync(merchantId, id, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpPost("{id:guid}/refund")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Refund(Guid id, RefundPaymentBody request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _coreClient.RefundPaymentAsync(merchantId, id, request.Amount, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpGet]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelRead)]
        public async Task<IActionResult> List([FromQuery] ListPaymentsRequest request,
            CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();

            var response = await _coreClient.ListPaymentsAsync(merchantId, request, cancellationToken);
            
            return Ok(response);
        }
    }
}
