using System.Globalization;
using System.Xml.Linq;

namespace PSP.POSWS.VakifBank.Refund;

public static class VakifBankRefundRequest
{
    public static string Create(string transactionId, decimal amount, int currencyCode, string clientIp)
    {
        var xml = new XElement("VposRequest",
            new XElement("MerchantId", VakifBankSettings.MerchantId),
            new XElement("Password", VakifBankSettings.Password),
            new XElement("TerminalNo", VakifBankSettings.TerminalNo),
            new XElement("TransactionType", "Refund"),
            new XElement("ReferenceTransactionId", transactionId),
            new XElement("CurrencyAmount", amount.ToString("0.00", CultureInfo.InvariantCulture)),
            new XElement("CurrencyCode", currencyCode),
            new XElement("ClientIp", clientIp),
            new XElement("TransactionDeviceSource", "0")
        );

        return xml.ToString();
    }
}