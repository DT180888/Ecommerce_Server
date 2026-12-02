using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;

public partial class Category
{
    public int CategoryId { get; set; }

    public int? ParentId { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    // --- M?I THÊM VÀO ---
    // C? dánh d?u hi?n th? lên trang ch?
    public bool IsFeatured { get; set; }

    // URL ?nh n?n (Thumbnail/Cover) dùng cho Slider
    public string? ImageUrl { get; set; }

    public bool IsDeleted { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public virtual Category? Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();

    public ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();
}
