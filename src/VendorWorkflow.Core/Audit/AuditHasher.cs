using System.Security.Cryptography;
using System.Text;

namespace VendorWorkflow.Core.Audit;

public static class AuditHasher
{
    public static string Sha256Hex(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
