using Microsoft.EntityFrameworkCore;
using TravelBuddy.Destinations;

using TravelBuddy.Favorites;
using TravelBuddy.Statistics;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;

namespace TravelBuddy.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ConnectionStringName("Default")]
public class TravelBuddyDbContext :
    AbpDbContext<TravelBuddyDbContext>,
    IIdentityDbContext
{
    /* Entidades de tus m�dulos de dominio */
    public DbSet<Destination> Destinations { get; set; }
    
    public DbSet<Calificaciones.Calificacion> Calificaciones { get; set; }
    public DbSet<Favorite> Favoritos { get; set; }
    public DbSet<Notificaciones.Notification> Notificaciones { get; set; }
    public DbSet<SearchLogs> SearchLogs { get; set; }
    public DbSet<ApiCallLog> ApiCallLogs { get; set; }

    public DbSet<Experiencias.Experiencia> Experiencias { get; set; }

    #region Entities from the modules
    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }
    #endregion

    public TravelBuddyDbContext(DbContextOptions<TravelBuddyDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Configuraci�n de los m�dulos predeterminados de ABP */
        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureFeatureManagement();
        builder.ConfigureBlobStoring();

        /* Configuraci�n de tus entidades de dominio */

        // 1. Destinations
        builder.Entity<Destination>(b =>
        {
            b.ToTable(TravelBuddyConsts.DbTablePrefix + "Destinations", TravelBuddyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.Region).HasMaxLength(500);
            b.Property(x => x.Country).IsRequired().HasMaxLength(100);
            b.Property(x => x.Price).HasColumnType("decimal(18,2)");
            b.Property(x => x.ImageUrl).HasMaxLength(1000);
            b.Property(x => x.IsAvailable).IsRequired();

            b.HasIndex(x => x.GeoDbCityId);
        });

        // 3. Calificaciones
        builder.Entity<Calificaciones.Calificacion>(b =>
        {
            b.ToTable(TravelBuddyConsts.DbTablePrefix + "Calificaciones", TravelBuddyConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Comentario).IsRequired().HasMaxLength(2000);
            b.Property(x => x.Estrellas).IsRequired();
        });

        // 4. Favoritos
        builder.Entity<Favorite>(b =>
        {
            b.ToTable(TravelBuddyConsts.DbTablePrefix + "Favoritos", TravelBuddyConsts.DbSchema);
            b.ConfigureByConvention();

            b.HasKey(x => new { x.UsuarioId, x.DestinoId });
            b.HasIndex(x => new { x.UsuarioId, x.DestinoId }).IsUnique();
        });

        // 5. Notificaciones
        builder.Entity<Notificaciones.Notification>(b =>
        {
            b.ToTable(TravelBuddyConsts.DbTablePrefix + "Notificaciones", TravelBuddyConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(255);
            b.Property(x => x.Message).IsRequired().HasMaxLength(1000);
            b.HasIndex(x => x.UserId);
        });

        //6. Experiencias
        builder.Entity<Experiencias.Experiencia>(b =>
        {
            b.ToTable(
                TravelBuddyConsts.DbTablePrefix + "Experiencias",
                TravelBuddyConsts.DbSchema);

            b.ConfigureByConvention();

            b.Property(x => x.Titulo)
                .IsRequired()
                .HasMaxLength(200);

            b.Property(x => x.Contenido)
                .IsRequired()
                .HasMaxLength(2000);

            b.Property(x => x.PalabrasClave)
                .IsRequired()
                .HasMaxLength(200);

            b.Property(x => x.Valoracion)
                .IsRequired();
        });
    }
}