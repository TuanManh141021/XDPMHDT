using System.Security.Cryptography;
using System.Text;
using OISM.Application.Common.Interfaces;

namespace OISM.Infrastructure.Catalog;

public sealed class BarcodeGenerator : IBarcodeGenerator
{
    private const string InternalEan13Prefix = "20"; // GS1 in-store / internal circulation prefix

    public string GenerateEan13()
    {
        Span<char> digits = stackalloc char[13];
        digits[0] = InternalEan13Prefix[0];
        digits[1] = InternalEan13Prefix[1];

        for (var i = 2; i < 12; i++)
        {
            digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        digits[12] = (char)('0' + CalculateEan13CheckDigit(digits[..12]));
        return new string(digits);
    }

    public string GenerateCode128(string skuCode)
    {
        if (string.IsNullOrWhiteSpace(skuCode))
            throw new ArgumentException("SkuCode is required to generate Code128 barcode.", nameof(skuCode));

        var sb = new StringBuilder(skuCode.Length);
        foreach (var ch in skuCode.Trim().ToUpperInvariant())
        {
            // Printable ASCII range valid for Code128 subset B
            if (ch >= 32 && ch <= 126)
                sb.Append(ch);
        }

        var result = sb.ToString();
        if (string.IsNullOrWhiteSpace(result))
            throw new ArgumentException("SkuCode contains no valid ASCII characters for Code128.", nameof(skuCode));

        return result.Length > 64 ? result[..64] : result;
    }

    public bool IsValidEan13(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode) || barcode.Length != 13)
            return false;

        foreach (var ch in barcode)
        {
            if (ch < '0' || ch > '9')
                return false;
        }

        var expectedCheckDigit = CalculateEan13CheckDigit(barcode.AsSpan(0, 12));
        return (barcode[12] - '0') == expectedCheckDigit;
    }

    private static int CalculateEan13CheckDigit(ReadOnlySpan<char> first12Digits)
    {
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = first12Digits[i] - '0';
            sum += (i % 2 == 0) ? digit : digit * 3;
        }

        return (10 - (sum % 10)) % 10;
    }
}