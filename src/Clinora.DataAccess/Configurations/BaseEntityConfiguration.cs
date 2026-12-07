using Clinora.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal abstract class BaseEntityConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
    where TEntity : BaseEntity
{
    /// <summary>Filter of partial indexes that ignore soft deleted rows.</summary>
    protected const string NotDeleted = "is_deleted = false";

    public void Configure(EntityTypeBuilder<TEntity> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Version).IsRowVersion();
        ConfigureEntity(builder);
    }

    protected abstract void ConfigureEntity(EntityTypeBuilder<TEntity> builder);
}

internal static class CheckConstraintExtensions
{
    /// <summary>Restricts a text column to the member names of an enum.</summary>
    public static void HasEnumCheck<TEntity, TEnum>(this TableBuilder<TEntity> table, string tableName, string column)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
        table.HasCheckConstraint($"ck_{tableName}_{column}", $"{column} IN ({values})");
    }
}
