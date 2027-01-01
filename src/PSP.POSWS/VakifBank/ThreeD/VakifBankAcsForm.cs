using System.Net;

namespace PSP.POSWS.VakifBank.ThreeD;

public static class VakifBankAcsForm
{
    public static string Create(VakifBankEnrollmentResponse enrollment)
    {
        return $$"""
                 <html>
                 <body onload="document.forms[0].submit()">
                 <form method="post" action="{{WebUtility.HtmlEncode(enrollment.ACSUrl)}}">
                 <input type="hidden" name="PaReq" value="{{WebUtility.HtmlEncode(enrollment.PaReq)}}" />
                 <input type="hidden" name="MD" value="{{WebUtility.HtmlEncode(enrollment.Md)}}" />
                 <input type="hidden" name="TermUrl" value="{{WebUtility.HtmlEncode(enrollment.TermUrl)}}" />
                 </form>
                 </body>
                 </html>
                 """;
    }
}