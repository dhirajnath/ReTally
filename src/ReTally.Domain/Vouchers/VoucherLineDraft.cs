namespace ReTally.Domain.Vouchers;

/// <summary>One requested posting, before the voucher it belongs to exists.</summary>
public sealed record VoucherLineDraft(Guid LedgerId, decimal Debit, decimal Credit);
