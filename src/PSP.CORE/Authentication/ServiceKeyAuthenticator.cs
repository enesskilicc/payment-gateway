using System.Security.Cryptography;
using System.Text;

namespace PSP.CORE.Authentication;

public sealed class ServiceKeyAuthenticator
{
    private readonly IConfiguration _configuration;

    public ServiceKeyAuthenticator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string? Authenticate(string? serviceKey)
    {
        if (string.IsNullOrWhiteSpace(serviceKey))
            return null;
        
        
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(serviceKey));
        string keyHash = Convert.ToHexString(hashBytes);
        bool isEqual = false;
        foreach (var item in _configuration.GetSection("ServiceKeys").GetChildren())
        {
            if (item.Value is not null)
            {
                isEqual = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(item.Value), Encoding.UTF8.GetBytes(keyHash));
                
                if(isEqual)
                    return item.Key;
            }
            else
            {
                continue;
            }
            
            
        }
        
        
        return null;
    }
}