using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.AspNetCore.Identity; // Quan tr?ng: Ð?m b?o có namespace này
using ECommerce_Domain.Entities;

namespace ECommerce_Infrastructure.Configurations
{
    public class CartConfig : IEntityTypeConfiguration<Cart>
    {
        public void Configure(EntityTypeBuilder<Cart> b)
        {
            b.ToTable("Carts", "ecom"); 
            b.HasKey(x => x.CartId);    

            b.Property(x => x.UserId)
             .IsRequired() 
             .HasMaxLength(450); 
                                

            b.Property(x => x.Status).IsRequired(); 
            b.Property(x => x.CreatedAt).IsRequired(); 

            b.HasOne<IdentityUser>() 
             .WithMany()          
             .HasForeignKey(x => x.UserId) 
             .OnDelete(DeleteBehavior.Cascade);

            b.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            b.HasIndex(x => x.UserId);
        }
    }
}
