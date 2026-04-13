using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;
using InvestorProfileService.Investors;

namespace InvestorProfileService.EntityFrameworkCore;

public static class InvestorProfileServiceDbContextModelCreatingExtensions
{
    public static void ConfigureInvestorProfile(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        /* Configure your own tables/entities inside here */

        builder.Entity<Investor>(b =>
        {
            b.ToTable(InvestorProfileServiceConsts.DbTablePrefix + "Investors",
                      InvestorProfileServiceConsts.DbSchema);

            b.ConfigureByConvention(); // Auto-configure base class properties

            // Properties
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.FullName).IsRequired().HasMaxLength(InvestorConsts.MaxFullNameLength);
            b.Property(x => x.DateOfBirth).IsRequired();
            b.Property(x => x.IdentityNumber).IsRequired().HasMaxLength(InvestorConsts.MaxIdentityNumberLength);
            b.Property(x => x.Email).IsRequired().HasMaxLength(InvestorConsts.MaxEmailLength);
            b.Property(x => x.Phone).IsRequired().HasMaxLength(InvestorConsts.MaxPhoneLength);
            b.Property(x => x.Status).IsRequired();

            // Owned type for Address value object
            b.OwnsOne(x => x.Address, address =>
            {
                address.Property(a => a.Street).HasMaxLength(InvestorConsts.MaxAddressLength);
                address.Property(a => a.City).HasMaxLength(InvestorConsts.MaxCityLength);
                address.Property(a => a.Province).HasMaxLength(InvestorConsts.MaxProvinceLength);
                address.Property(a => a.PostalCode).HasMaxLength(InvestorConsts.MaxPostalCodeLength);
                address.Property(a => a.Country).HasMaxLength(InvestorConsts.MaxCountryLength);
            });

            // Indexes
            b.HasIndex(x => x.UserId).IsUnique();
            b.HasIndex(x => x.Email);
            b.HasIndex(x => x.IdentityNumber).IsUnique();
            b.HasIndex(x => x.Status);

            // Navigation - one-to-many relationship with BankAccount
            // Navigation - one-to-many relationship with BankAccount
            b.HasMany(x => x.BankAccounts)
                .WithOne()
                .HasForeignKey(nameof(BankAccount.InvestorId))
                .OnDelete(DeleteBehavior.Cascade);

            b.Navigation(x => x.BankAccounts).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<BankAccount>(b =>
        {
            b.ToTable(InvestorProfileServiceConsts.DbTablePrefix + "BankAccounts",
                      InvestorProfileServiceConsts.DbSchema);

            b.ConfigureByConvention(); // Auto-configure base class properties

            // Properties
            b.Property(x => x.InvestorId).IsRequired();
            b.Property(x => x.BankName).IsRequired().HasMaxLength(BankAccountConsts.MaxBankNameLength);
            b.Property(x => x.AccountNumber).IsRequired().HasMaxLength(BankAccountConsts.MaxAccountNumberLength);
            b.Property(x => x.AccountHolderName).IsRequired().HasMaxLength(BankAccountConsts.MaxAccountHolderNameLength);
            b.Property(x => x.Branch).HasMaxLength(BankAccountConsts.MaxBranchLength);
            b.Property(x => x.SwiftCode).HasMaxLength(BankAccountConsts.MaxSwiftCodeLength);
            b.Property(x => x.IsDefault).IsRequired();
            b.Property(x => x.Status).IsRequired();

            // Indexes
            b.HasIndex(x => x.InvestorId);
            b.HasIndex(x => new { x.InvestorId, x.IsDefault });
            b.HasIndex(x => x.Status);
        });

        builder.Entity<InvestorIdentityDocument>(b =>
        {
            b.ToTable(InvestorProfileServiceConsts.DbTablePrefix + "InvestorIdentityDocuments",
                InvestorProfileServiceConsts.DbSchema);

            b.ConfigureByConvention();

            b.Property(x => x.InvestorId).IsRequired();
            b.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(256);
            b.Property(x => x.ContentType).IsRequired().HasMaxLength(128);
            b.Property(x => x.StorageRelativePath).IsRequired().HasMaxLength(512);

            b.HasIndex(x => x.InvestorId);
        });
    }
}
