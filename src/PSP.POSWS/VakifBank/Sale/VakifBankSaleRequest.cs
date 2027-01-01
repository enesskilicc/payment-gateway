using System.Globalization;
using System.Xml.Linq;

namespace PSP.POSWS.VakifBank.Sale;

public static class VakifBankSaleRequest
{
    public static string Create(decimal amount, string pan, string expiry, string cvv,
        string eci, string cavv, string enrollmentRequestId, string clientIp)
    {
        var xml = new XElement("VposRequest",
            new XElement("MerchantId", VakifBankSettings.MerchantId),
            new XElement("Password", VakifBankSettings.Password),
            new XElement("TerminalNo", VakifBankSettings.TerminalNo),
            new XElement("TransactionType", "Sale"),
            new XElement("CurrencyAmount", amount.ToString("0.00", CultureInfo.InvariantCulture)),
            new XElement("CurrencyCode", 949),
            new XElement("Pan", pan),
            new XElement("Expiry", expiry),
            new XElement("Cvv", cvv),
            new XElement("ECI", eci),
            new XElement("CAVV", cavv),
            new XElement("MpiTransactionId", enrollmentRequestId),
            new XElement("ClientIp", clientIp),
            new XElement("TransactionDeviceSource", 0)
        );

        return xml.ToString();
    }
}
