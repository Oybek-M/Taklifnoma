using System.Security.Cryptography;
using System.Text;
using Taklifnoma.Application.Security;

namespace Taklifnoma.Infrastructure.Security;

public class HmacIpHasher(string key) : IIpHasher
{
    private readonly byte[] _keyBytes = Encoding.UTF8.GetBytes(key);

    public string Hash(string ip, Guid invitationId)
    {
        var normalizedIp = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
        var message = $"{normalizedIp}:{invitationId}";
        using var hmac = new HMACSHA256(_keyBytes);
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
        return Convert.ToHexStringLower(hashBytes);
    }
}
