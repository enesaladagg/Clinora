using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

/// <summary>Columns shared by the three person tables.</summary>
internal abstract class PersonConfiguration<TPerson> : BaseEntityConfiguration<TPerson>
    where TPerson : Person
{
    protected abstract string TableName { get; }

    protected sealed override void ConfigureEntity(EntityTypeBuilder<TPerson> builder)
    {
        builder.ToTable(TableName, table => table.HasEnumCheck<TPerson, Gender>(TableName, "gender"));

        builder.Property(p => p.FirstName).HasMaxLength(60).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(60).IsRequired();
        builder.Property(p => p.SearchName).HasMaxLength(130).IsRequired();
        builder.Property(p => p.NationalId).HasMaxLength(NationalIdNumber.Length).IsFixedLength().IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(20);
        builder.Property(p => p.Email).HasMaxLength(120);

        builder.HasIndex(p => p.NationalId).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(p => p.SearchName).HasMethod("gin").HasOperators("gin_trgm_ops");

        ConfigurePerson(builder);
    }

    protected abstract void ConfigurePerson(EntityTypeBuilder<TPerson> builder);
}
