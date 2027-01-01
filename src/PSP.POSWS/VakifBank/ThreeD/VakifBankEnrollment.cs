using System.Globalization;

namespace PSP.POSWS.VakifBank.ThreeD;

public class VakifBankEnrollment
{
    private Dictionary<string, string> Enroll(string pan, string expiryDate, decimal amount,
        int currencyCode, string brandName, string sessionInfo, string successUrl, string failureUrl,
        string browserIpAddress, string requestId)
    {
        var enrollmentParams = new Dictionary<string, string>()
        {
            { "Pan", pan },
            { "ExpiryDate", expiryDate },
            { "PurchaseAmount", amount.ToString("0.00", CultureInfo.InvariantCulture) },
            { "Currency", currencyCode.ToString() },
            { "VerifyEnrollmentRequestId", requestId },
            { "MerchantId", VakifBankSettings.MerchantId },
            { "MerchantPassword", VakifBankSettings.Password },
            { "BrandName", brandName },
            { "SessionInfo", sessionInfo },
            { "SuccessUrl", successUrl },
            { "FailureUrl", failureUrl },
            { "Language", "tr-TR" },
            { "BrowserIpAddress", browserIpAddress },
        };

        return enrollmentParams;
    }

    public async Task<VakifBankEnrollmentResponse> Send()
    {
        var entrollmentParams = Enroll("5521010140829928", "2912", 10, 949, "200", "xx",
            "http://pos.test:5296/vakifbank/success", "http://pos.test:5296/vakifbank/failure", "127.0.0.1",
            Guid.NewGuid().ToString("N"));
        
        var formData = new FormUrlEncodedContent(entrollmentParams);

        var client = new HttpClient();
        
        var response = await client.PostAsync(VakifBankSettings.EnrollmentAddress, formData);
        return VakifBankEnrollmentResponse.Parse(await response.Content.ReadAsStringAsync());
    }
}