// File: Services/Common/CodeGenerator.cs
using System.Security.Cryptography;

namespace Brasa.Services.Common;

/// <summary>
/// Cryptographically random code generators for reservations, orders, gift cards, and vouchers.
/// </summary>
public static class CodeGenerator
{
    // Excludes ambiguous characters 0, O, 1, and I per domain rules.
    private const string UnambiguousAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>
    /// Generates a unique-format reservation code: <c>BR-</c> followed by 4 unambiguous characters.
    /// </summary>
    public static string GenerateReservationCode() =>
        $"BR-{CreateToken(4)}";

    /// <summary>
    /// Generates an order tracking number: <c>BR-</c> followed by 6 digits.
    /// </summary>
    public static string GenerateOrderNumber() =>
        $"BR-{RandomNumberGenerator.GetInt32(100_000, 1_000_000)}";

    /// <summary>
    /// Generates a gift card redemption code: <c>GC-XXXX-XXXX</c>.
    /// </summary>
    public static string GenerateGiftCardCode() =>
        $"GC-{CreateToken(4)}-{CreateToken(4)}";

    /// <summary>
    /// Generates a first-visit free dessert voucher code: <c>BRASA-XXXX</c>.
    /// </summary>
    public static string GenerateFreeDessertCode() =>
        $"BRASA-{CreateToken(4)}";

    private static string CreateToken(int length)
    {
        char[] buffer = new char[length];
        for (int i = 0; i < length; i++)
        {
            buffer[i] = UnambiguousAlphabet[RandomNumberGenerator.GetInt32(UnambiguousAlphabet.Length)];
        }

        return new string(buffer);
    }
}
