using ECommerce_Domain.Enums;
using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities;

public class AttributeDefinition
{
    public int AttributeId { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;          // ? d? unique & friendly URL

    public AttributeDataType DataType { get; set; }                // ? dùng byte thay string, map enum AttributeDataType

    public string? Unit { get; set; }                  // ? don v? hi?n th? (inch, GB...)

    public bool IsFilterable { get; set; }             // ? cho phép hi?n th? trong b? l?c (faceted search)

    public bool IsVariant { get; set; }                // ? dùng d? t?o variant SKU (Color, Size,...)

    public bool IsDeleted { get; set; } = false;       // soft delete

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // ? th?i gian t?o

    // Navigations
    public virtual ICollection<ProductAttributeValue> ProductAttributeValues { get; set; } = new List<ProductAttributeValue>();

    public virtual ICollection<SkuOptionValue> SkuOptionValues { get; set; } = new List<SkuOptionValue>();
}
