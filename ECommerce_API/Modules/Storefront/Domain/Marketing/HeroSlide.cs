using System;

namespace ECommerce_Domain.Entities
{
    public class HeroSlide
    {
        public int Id { get; set; }
        public string BrandText { get; set; } = null!;
        public string TitleText { get; set; } = null!;
        public string? TagText { get; set; }
        public string? PriceText { get; set; }
        public string ActionUrl { get; set; } = null!; // URL trỏ đi đâu khi click
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        
        public HeroSlideAssets Assets { get; set; } = new();

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class HeroSlideAssets
    {
        public AssetDetail FullscreenDesktop { get; set; } = new();
        public AssetDetail FullscreenMobile { get; set; } = new();
        public AssetDetail BannerDesktop { get; set; } = new();
        public AssetDetail BannerMobile { get; set; } = new();
    }

    public class AssetDetail
    {
        public string Type { get; set; } = "image"; // "image" or "video"
        public string Url { get; set; } = "";
    }
}
