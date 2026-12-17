using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WayanadDiaries.Api.Models;

namespace WayanadDiaries.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<StayOwnerProfile> StayOwnerProfiles => Set<StayOwnerProfile>();
    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<PropertyPhoto> PropertyPhotos => Set<PropertyPhoto>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<StayOwnerProfile>(e =>
        {
            e.HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(o => o.BusinessName).HasMaxLength(200);
            e.Property(o => o.ContactPhone).HasMaxLength(30);
        });

        builder.Entity<Property>(e =>
        {
            e.HasOne(p => p.Owner).WithMany(o => o.Properties).HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Cascade);
            e.Property(p => p.Name).HasMaxLength(200);
            e.Property(p => p.WeekdayPrice).HasColumnType("decimal(10,2)");
            e.Property(p => p.WeekendPrice).HasColumnType("decimal(10,2)");
        });

        builder.Entity<Room>(e =>
        {
            e.HasOne(r => r.Property).WithMany(p => p.Rooms).HasForeignKey(r => r.PropertyId).OnDelete(DeleteBehavior.Cascade);
            e.Property(r => r.WeekdayPrice).HasColumnType("decimal(10,2)");
            e.Property(r => r.WeekendPrice).HasColumnType("decimal(10,2)");
        });

        builder.Entity<PropertyPhoto>(e =>
        {
            e.HasOne(ph => ph.Property).WithMany(p => p.Photos).HasForeignKey(ph => ph.PropertyId).OnDelete(DeleteBehavior.Cascade);
            // ClientSetNull (not SetNull) avoids SQL Server's "multiple cascade paths" error,
            // since Property->Room and Property->PropertyPhoto are both already cascading deletes.
            e.HasOne(ph => ph.Room).WithMany(r => r.Photos).HasForeignKey(ph => ph.RoomId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        builder.Entity<Booking>(e =>
        {
            e.HasOne(b => b.Property).WithMany(p => p.Bookings).HasForeignKey(b => b.PropertyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.Room).WithMany().HasForeignKey(b => b.RoomId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(b => b.Guest).WithMany().HasForeignKey(b => b.GuestUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(b => b.TotalAmount).HasColumnType("decimal(10,2)");
            e.Property(b => b.PlatformFeeAmount).HasColumnType("decimal(10,2)");
            e.Ignore(b => b.OwnerDirectAmount);
        });

        builder.Entity<Conversation>(e =>
        {
            e.HasOne(c => c.Property).WithMany().HasForeignKey(c => c.PropertyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Guest).WithMany().HasForeignKey(c => c.GuestUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.PropertyId, c.GuestUserId }).IsUnique();
        });

        builder.Entity<Message>(e =>
        {
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(m => m.Body).HasMaxLength(2000);
        });
    }
}
