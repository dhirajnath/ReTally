namespace ReTally.Domain.Vouchers;

/// <summary>The kinds of accounting document a company can post.</summary>
public enum VoucherType
{
    Payment = 1,
    Receipt = 2,
    Journal = 3,
    Contra = 4,
}
