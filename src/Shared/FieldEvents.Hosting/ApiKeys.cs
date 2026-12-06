using System.Security.Cryptography;
using System.Text;

namespace FieldEvents.Hosting;

/// <summary>Hashing and comparison of API keys, shared by the Agent (source keys) and the Server (Agent key).</summary>
public static class ApiKeys
{
    public static byte[] Hash(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));

    /// <summary>Compares hashes in constant time, so response timing does not reveal how much of a key matched.</summary>
    public static bool Matches(string providedKey, byte[] expectedHash) =>
        CryptographicOperations.FixedTimeEquals(Hash(providedKey), expectedHash);
}
