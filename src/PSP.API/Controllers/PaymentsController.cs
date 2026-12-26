using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PSP.API.Authentication;
using PSP.API.Idempotency;
using PSP.APPLICATION.Payments;

namespace PSP.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentService _paymentService;

        public PaymentsController(PaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Create(CreatePaymentRequest request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _paymentService.CreateAsync(merchantId, request, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { Id = response.Id }, response);
        }

        [HttpGet("{id:guid}")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelRead)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _paymentService.GetByIdAsync(id, merchantId, cancellationToken);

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
            var response = await _paymentService.ConfirmAsync(id, merchantId, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }


        [HttpPost("{id:guid}/capture")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Capture(Guid id, CapturePaymentRequest request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _paymentService.CaptureAsync(id, merchantId, request, cancellationToken);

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
            var response = await _paymentService.VoidAsync(id, merchantId, cancellationToken);

            if (response is null)
                return NotFound();

            return Ok(response);
        }

        [HttpPost("{id:guid}/refund")]
        [Authorize(Policy = AuthorizationPolicies.MerchantApiOrPanelWrite)]
        [Idempotent]
        public async Task<IActionResult> Refund(Guid id, CreateRefundRequest request, CancellationToken cancellationToken)
        {
            var merchantId = User.GetMerchantId();
            var response = await _paymentService.RefundAsync(id, merchantId, request, cancellationToken);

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

            var response = await _paymentService.ListAsync(merchantId, request, cancellationToken);
            
            return Ok(response);
        }
    }
}
