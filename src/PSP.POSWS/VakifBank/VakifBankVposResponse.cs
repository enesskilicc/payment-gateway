using System.Xml.Linq;

namespace PSP.POSWS.VakifBank;

public class VakifBankVposResponse
{
    public bool IsApproved { get; private set; }
    public string? ResultCode { get; private set; }
    public string? ResultDetail { get; private set; }
    public string? AuthCode { get; private set; }
    public string? TransactionId { get; private set; }
    public string? Rrn { get; private set; }
    public string? HostDate { get; private set; }

    public static VakifBankVposResponse Parse(string xml)
    {
        var root = XElement.Parse(xml);
        

        var vakifBankSaleResponse = new VakifBankVposResponse
        {
            IsApproved =  root?.Element("ResultCode")?.Value == "0000",
            ResultCode = root?.Element("ResultCode")?.Value,
            ResultDetail = root?.Element("ResultDetail")?.Value,
            AuthCode = root?.Element("AuthCode")?.Value,
            TransactionId = root?.Element("TransactionId")?.Value,
            Rrn = root?.Element("Rrn")?.Value,
            HostDate = root?.Element("HostDate")?.Value,
        };
        
        return vakifBankSaleResponse;

    }
}