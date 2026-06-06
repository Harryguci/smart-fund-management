using Microsoft.EntityFrameworkCore;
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
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using EkycService.Registration;
using EkycService.FaceLogin;

namespace EkycService.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ReplaceDbContext(typeof(ITenantManagementDbContext))]
[ConnectionStringName("Default")]
public class EkycServiceDbContext :
    AbpDbContext<EkycServiceDbContext>,
    ITenantManagementDbContext,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */
    public DbSet<RegistrationSession> RegistrationSessions { get; set; }
    public DbSet<RegistrationVerificationAttempt> RegistrationVerificationAttempts { get; set; }
    public DbSet<InvestorFaceCredential> InvestorFaceCredentials { get; set; }
    public DbSet<FaceLoginAttempt> FaceLoginAttempts { get; set; }


    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext and ISaasDbContext
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext and ISaasDbContext.
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    // Tenant Management
    public DbSet<Tenant> Tenants { get; set; }
    public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

    #endregion

    public EkycServiceDbContext(DbContextOptions<EkycServiceDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureTenantManagement();
        builder.ConfigureBlobStoring();
        
        /* Configure your own tables/entities inside here */

        //builder.Entity<YourEntity>(b =>
        //{
        //    b.ToTable(EkycServiceConsts.DbTablePrefix + "YourEntities", EkycServiceConsts.DbSchema);
        //    b.ConfigureByConvention(); //auto configure for the base class props
        //    //...
        //});
        builder.Entity<RegistrationSession>(b =>
        {
            b.ToTable("RegistrationSessions");
            b.ConfigureByConvention();
            b.Property(x => x.FullName).HasMaxLength(256);
            b.Property(x => x.IdentityNumber).HasMaxLength(64);
            b.Property(x => x.Street).HasMaxLength(256);
            b.Property(x => x.City).HasMaxLength(128);
            b.Property(x => x.Province).HasMaxLength(128);
            b.Property(x => x.PostalCode).HasMaxLength(32);
            b.Property(x => x.Country).HasMaxLength(128);
            b.Property(x => x.DocumentFileName).HasMaxLength(256);
            b.Property(x => x.DocumentContentType).HasMaxLength(128);
            b.Property(x => x.RequiredDirections).HasMaxLength(128);
            b.Property(x => x.CompletedDirections).HasMaxLength(128);
            b.Property(x => x.CompletionToken).HasMaxLength(64);
        });

        builder.Entity<RegistrationVerificationAttempt>(b =>
        {
            b.ToTable("RegistrationVerificationAttempts");
            b.ConfigureByConvention();
            b.Property(x => x.Direction).HasMaxLength(32);
            b.HasOne(x => x.Session)
                .WithMany()
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.SessionId);
        });

        builder.Entity<InvestorFaceCredential>(b =>
        {
            b.ToTable("InvestorFaceCredentials");
            b.ConfigureByConvention();
            b.HasIndex(x => x.UserId).IsUnique().HasFilter("\"IsActive\" = true");
        });

        builder.Entity<FaceLoginAttempt>(b =>
        {
            b.ToTable("FaceLoginAttempts");
            b.ConfigureByConvention();
            b.Property(x => x.UserNameNormalized).HasMaxLength(256);
            b.Property(x => x.ClientIp).HasMaxLength(64);
            b.HasIndex(x => new { x.UserNameNormalized, x.CreationTime });
        });
    }
}
