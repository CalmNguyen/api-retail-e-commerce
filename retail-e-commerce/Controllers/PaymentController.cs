using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PayPal.Api;
using retail_e_commerce.DTOs.Paypal;

namespace retail_e_commerce.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly PayPalSettings _config;
        public PaymentController(IOptions<PayPalSettings> config)
        {
            _config = config.Value;
        }
        private APIContext GetAPIContext()
        {
            var config = new Dictionary<string, string>
            {
                { "mode", _config.Mode }
            };

            var accessToken = new OAuthTokenCredential(_config.ClientId, _config.Secret, config).GetAccessToken();

            var apiContext = new APIContext(accessToken)
            {
                Config = config
            };
            return apiContext;
        }
        [HttpPost("create")]
        public async Task<IActionResult> CreatePayment(int orderId)
        {
            var apiContext = GetAPIContext();

            // 2. Tạo Request PayPal
            var invoiceNumber = $"ORDER-{orderId}-{Guid.NewGuid()}";

            var payment = new Payment
            {
                intent = "sale",
                payer = new Payer { payment_method = "paypal" },
                transactions = new List<Transaction>
                {
                    new Transaction
                    {
                        description = $"Payment for order #{orderId}",
                        invoice_number = invoiceNumber,
                        amount = new Amount
                        {
                            currency = "USD",
                            total = (2.99).ToString("0.00"),
                        }
                    }
                },
                redirect_urls = new RedirectUrls
                {
                    cancel_url = "http://localhost:5288/api/payment/cancel",
                    return_url = "http://localhost:5288/api/payment/execute"
                }
            };

            try
            {
                var createdPayment = payment.Create(apiContext);
                var approvalLink = createdPayment.links.FirstOrDefault(l => l.rel.Equals("approval_url", StringComparison.OrdinalIgnoreCase));

                if (approvalLink != null)
                {
                    return Ok(new { ApprovalUrl = approvalLink.href });
                }
                return BadRequest("Cannot find Approval URL.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = ex.Message });
            }
        }
        [HttpGet("cancel")]
        public async Task<IActionResult> CancelPayment([FromQuery] string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return BadRequest("Thiếu token hủy giao dịch.");
            }

            var apiContext = GetAPIContext();
            string paymentIdFromToken = null;

            try
            {
                var payment = Payment.Get(apiContext, token);
                paymentIdFromToken = payment.id;

                return Redirect($"https://ttsforfree.com/checkout/failure?cancelled&orderId={1209}");
            }
            catch (Exception ex)
            {
                // Xử lý lỗi DB hoặc logic nội bộ
                return Redirect($"https://ttsforfree.com/checkout/failure?message=internal_error");
            }
        }
        [HttpGet("execute")]
        public async Task<IActionResult> ExecutePayment([FromQuery] string paymentId, [FromQuery] string token, [FromQuery] string PayerID)
        {
            int orderId = 128;
            var currentDate = DateTime.UtcNow;
            const string baseUrl = "https://ttsforfree.com";
            var apiContext = GetAPIContext();

            try
            {
                var paymentExecution = new PaymentExecution { payer_id = PayerID };
                var payment = new Payment { id = paymentId };

                // 2. Thực hiện thanh toán cuối cùng với PayPal
                var executedPayment = payment.Execute(apiContext, paymentExecution);

                // 3. Cập nhật trạng thái đơn hàng
                if (executedPayment.state.Equals("approved", StringComparison.OrdinalIgnoreCase))
                {
                    return Redirect($"{baseUrl}/checkout/success?orderId={orderId}&transactionId=PayPalTransactionId");
                }
                else
                {
                    return Redirect($"{baseUrl}/checkout/failure?message=paypal_rejected&orderId={orderId}&state={executedPayment.state}");
                }
            }
            catch (Exception ex)
            {
                return Redirect($"{baseUrl}/checkout/failure?message=internal_server_error&orderId={orderId}");
            }
        }
    }
}
