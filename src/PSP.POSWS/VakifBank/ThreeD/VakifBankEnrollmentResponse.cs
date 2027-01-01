using System.Xml.Linq;

namespace PSP.POSWS.VakifBank.ThreeD;

public class VakifBankEnrollmentResponse
{
    public string? Status { get; private set; }
    public string? ACSUrl { get; private set; }
    public string? PaReq { get; private set; }
    public string? Md { get; private set; }
    public string? TermUrl { get; private set; }
    public string? VerifyEnrollmentRequestId { get; private set; }
    public string? MessageErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }


    public static VakifBankEnrollmentResponse Parse(string xml)
    {
        var root = XElement.Parse(xml);

        var message = root.Element("Message");

        var veRes = message?.Element("VERes");

        var vakifBankEnrollmentResponse = new VakifBankEnrollmentResponse
        {
            Status = veRes?.Element("Status")?.Value,
            PaReq = veRes?.Element("PaReq")?.Value,
            ACSUrl = veRes?.Element("ACSUrl")?.Value,
            Md = veRes?.Element("MD")?.Value,
            TermUrl = veRes?.Element("TermUrl")?.Value,
            VerifyEnrollmentRequestId = root.Element("VerifyEnrollmentRequestId")?.Value,
            MessageErrorCode = root.Element("MessageErrorCode")?.Value,
            ErrorMessage = root.Element("ErrorMessage")?.Value,
        };

        return vakifBankEnrollmentResponse;
    }
}