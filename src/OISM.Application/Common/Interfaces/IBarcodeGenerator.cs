namespace OISM.Application.Common.Interfaces;

public interface IBarcodeGenerator
{
    string GenerateEan13();
    string GenerateCode128(string skuCode);
    bool IsValidEan13(string barcode);
}