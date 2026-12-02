using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations;

public class PaymentConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        // Tên b?ng trong Database
        b.ToTable("Payments", "ecom");

        // Khóa chính
        b.HasKey(x => x.PaymentId);

        // Provider: "VNPAY", "MOMO", "PAYPAL"... (B?t bu?c)
        b.Property(x => x.Provider)
            .HasMaxLength(50)
            .IsRequired();

        // ProviderRef: Mã giao d?ch phía d?i tác (TransactionNo / vnp_TxnRef)
        // Quan tr?ng d? d?i soát (Reconciliation) sau này. 
        // Có th? null lúc m?i t?o (Pending), s? update khi Callback thành công.
        b.Property(x => x.ProviderRef)
            .HasMaxLength(255);

        // S? ti?n (don v? nh? nh?t, vd: VND -> d?ng, USD -> cent)
        b.Property(x => x.AmountMinor)
            .IsRequired();

        // RawPayload: Luu toàn b? d? li?u JSON tr? v? t? c?ng thanh toán
        // R?t quan tr?ng d? Debug khi có khi?u n?i. 
        // Dùng ntext ho?c nvarchar(max) d? ch?a chu?i dài.
        b.Property(x => x.RawPayload)
            .HasColumnType("ntext");

        // Quan h? 1-n v?i Order 
        // (M?t don hàng có th? có nhi?u l?n thanh toán th?t b?i tru?c khi thành công)
        b.HasOne(p => p.Order)
            .WithMany(o => o.Payments)
            .HasForeignKey(p => p.OrderId)
            .OnDelete(DeleteBehavior.Cascade); // Xóa Order thì xóa luôn l?ch s? thanh toán
    }
}
