using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;
public partial class Promotion
{
    public int PromotionId { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; } = null!;

    public byte Type { get; set; }

    public int Value { get; set; }

    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    public bool IsActive { get; set; }

    public byte Scope { get; set; } = 0; // 0 = Order, 1 = Category, 2 = Product

    public long? MinOrderAmount { get; set; }

    public long? MaxDiscountAmount { get; set; }

    public int? MaxRedemptions { get; set; }

    public int RedemptionsCount { get; set; }

    public virtual ICollection<Coupon> Coupons { get; set; } = new List<Coupon>();

    public virtual ICollection<PromotionCategory> PromotionCategories { get; set; } = new List<PromotionCategory>();

    public virtual ICollection<PromotionProduct> PromotionProducts { get; set; } = new List<PromotionProduct>();

    public virtual ICollection<OrderPromotion> OrderPromotions { get; set; } = new List<OrderPromotion>();

    public virtual ICollection<PromotionCollection> PromotionCollections { get; set; } = new List<PromotionCollection>();
}
