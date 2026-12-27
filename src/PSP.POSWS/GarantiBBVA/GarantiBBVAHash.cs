using System.Security.Cryptography;
using System.Text;

namespace PSP.POSWS.GarantiBBVA;

public static class GarantiBBVAHash
{
    public static string Create(string orderId, string terminalId, string cardNumber, long amount, int currencyCode,
        string password)
    {
        string passwordText = password + "0" + terminalId;
        string passwordHash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(passwordText)));
        
        string hashText = orderId + terminalId + cardNumber + amount + currencyCode + passwordHash;
        string hash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(hashText)));
        return hash;

    }
}