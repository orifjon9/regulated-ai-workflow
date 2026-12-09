using System.Security.Cryptography;
using System.Text;

namespace RegulatedWorkflow.Core.Audit;

// Audit keeps hashes instead of raw text. Plain SHA-256 is enough for the exercise; production would use
// an HMAC with a managed key so short or guessable inputs cannot be confirmed by brute force.
public static class AuditHashes
{
    public static string QuestionHash(string question) => Sha256Hex(question);

    public static string IdempotencyKeyHash(string key) => Sha256Hex(key);

    private static string Sha256Hex(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
