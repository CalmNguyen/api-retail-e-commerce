using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using retail_e_commerce.DTOs.Sepay;
using System.Text.RegularExpressions;
using System.Web;

namespace retail_e_commerce.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class SepayController : ControllerBase
    {
        private readonly SePayOptions _options;

        public SepayController(IOptions<SePayOptions> options)
        {
            _options = options.Value;
        }
        [HttpGet]
        public string CreateQr(long orderId, decimal totalAmount)
        {
            var description = $"ORDER_{orderId}";

            var qrUrl =
                $"{_options.BaseUrl}/img" +
                $"?acc={_options.VA}" +
                $"&bank={_options.BankName}" +
                $"&amount={(long)totalAmount}" +
                $"&des={HttpUtility.UrlEncode(description)}";

            return qrUrl;
        }
        //GUI description la ORDER_28290
        //ORDER_28290 => ORDER28290 | ORDER-28290 | ORDER_28290 => 28290
        private int? ExtractOrderId(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            var match = Regex.Match(
                text,
                @"ORDER[\-_ ]?(\d+)",
                RegexOptions.IgnoreCase
            );

            if (!match.Success)
                return null;

            return int.Parse(match.Groups[1].Value);
        }
        [HttpPost]
        public IActionResult IPN(SePayIpnRequest request)
        {
            //orderId
            //action phai in
            if (request.transferType != "in")
                return Ok("request.transferType != \"in\"");
            var orderId = ExtractOrderId(request.content);
            if (orderId == null)
                return Ok("Cannot find orderid in content");

            //lay orderid .......
            return Ok("success");
        }
    }
}
