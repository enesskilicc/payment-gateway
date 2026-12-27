using System.Xml.Linq;

namespace PSP.POSWS.GarantiBBVA;

public static class GarantiBBVASaleRequest
{
    public static string CreateSaleRequestXml(string orderId, string cardNum, string expirationDate, string cvv,
        long amount)
    {
        var xml = new XElement("GVPSRequest",
            new XElement("Mode", "TEST"),
            new XElement("Version", "512"),
            new XElement("Terminal",
                new XElement("ProvUserID", GarantiBBVASettings.UserSale),
                new XElement("HashData",


                    GarantiBBVAHash.Create(orderId, GarantiBBVASettings.TerminalId, cardNum, amount, 949,
                        GarantiBBVASettings.Password)), new XElement("UserID", GarantiBBVASettings.UserSale),
                new XElement("ID", GarantiBBVASettings.TerminalId),
                new XElement("MerchantID", GarantiBBVASettings.MerchantId)),


            new XElement("Customer",
                new XElement("IPAddress", "192.168.0.1"),
                new XElement("EmailAddress", "eticaret@garanti.com.tr")),
            new XElement("Card",
                new XElement("Number", cardNum),
                new XElement("ExpireDate", expirationDate),
                new XElement("CVV2", cvv)),


            new XElement("Order",
                new XElement("OrderID", orderId),
                new XElement("GroupID")
            ),


            new XElement("Transaction",
                new XElement("Type", "sales"),
                new XElement("Amount", amount),
                new XElement("CurrencyCode", 949),
                new XElement("CardholderPresentCode", 0),
                new XElement("MotoInd", "N")
            )
        );

        return xml.ToString();
    }
}