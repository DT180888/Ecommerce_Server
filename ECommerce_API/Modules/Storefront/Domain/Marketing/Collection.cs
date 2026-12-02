using System;
using System.Collections.Generic;

namespace ECommerce_Domain.Entities
{
    public class Collection
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string? Description { get; set; }
        public string? CoverImageUrl { get; set; }
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public ICollection<ProductCollection> ProductCollections { get; set; } = new List<ProductCollection>();
        public ICollection<PromotionCollection> PromotionCollections { get; set; } = new List<PromotionCollection>();
    }
}
