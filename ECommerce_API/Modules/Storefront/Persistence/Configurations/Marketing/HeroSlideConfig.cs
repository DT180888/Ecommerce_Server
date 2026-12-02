using ECommerce_Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce_Infrastructure.Configurations
{
    public sealed class HeroSlideConfig : IEntityTypeConfiguration<HeroSlide>
    {
        public void Configure(EntityTypeBuilder<HeroSlide> b)
        {
            b.ToTable("HeroSlides", "ecom");
            b.HasKey(x => x.Id);

            b.Property(x => x.BrandText).HasMaxLength(200);
            b.Property(x => x.TitleText).HasMaxLength(500);
            b.Property(x => x.TagText).HasMaxLength(100);
            b.Property(x => x.PriceText).HasMaxLength(100);
            b.Property(x => x.ActionUrl).HasMaxLength(1000);

            // Cấu hình JSON Column cho Assets
            b.OwnsOne(x => x.Assets, a =>
            {
                a.ToJson(); // Lưu thành 1 cột chuỗi JSON

                a.OwnsOne(aa => aa.FullscreenDesktop);
                a.OwnsOne(aa => aa.FullscreenMobile);
                a.OwnsOne(aa => aa.BannerDesktop);
                a.OwnsOne(aa => aa.BannerMobile);
            });
        }
    }
}
