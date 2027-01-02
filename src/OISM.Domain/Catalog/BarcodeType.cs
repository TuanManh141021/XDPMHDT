namespace OISM.Domain.Catalog;

/// <summary>
/// Supported barcode formats (FR-PROD-04). Stored as varchar(20) with CHECK constraint.
/// </summary>
public enum BarcodeType
{
	EAN13,
	CODE128
}