using System.Xml.Linq;

namespace PSP.POSWS.VakifBank.Cancel;

public static class VakifBankCancelRequest
{
    public static string Create(string transactionId, string clientIp)
    {
        var xml = new XElement("VposRequest",
            new XElement("MerchantId", VakifBankSettings.MerchantId),
            new XElement("TransactionType", "Cancel"),
            new XElement("ReferenceTransactionId", transactionId),
            new XElement("Password",VakifBankSettings.Password),
            new XElement("TerminalNo", VakifBankSettings.TerminalNo),
            new XElement("ClientIp", clientIp),
            new XElement("TransactionDeviceSource", "0")
            
        );
        return xml.ToString();
    }
}