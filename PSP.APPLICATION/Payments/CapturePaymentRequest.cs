using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.APPLICATION.Payments
{
    public sealed record CapturePaymentRequest(long? Amount);
}
