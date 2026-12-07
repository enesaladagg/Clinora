using System.Linq.Expressions;
using System.Text;
using System.Text.Json;
using Clinora.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Clinora.DataAccess.Context;

internal static class ModelBuilderExtensions
{
    public const string SoftDeleteFilter = "SoftDelete";

    /// <summary>Adds the named soft delete filter to every root entity type.</summary>
    public static void ApplySoftDeleteFilters(this ModelBuilder modelBuilder)
    {
        var roots = modelBuilder.Model.GetEntityTypes()
            .Where(t => t.BaseType is null && typeof(BaseEntity).IsAssignableFrom(t.ClrType))
            .ToList();

        foreach (var entityType in roots)
        {
            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Not(Expression.Property(parameter, nameof(BaseEntity.IsDeleted)));
            modelBuilder.Entity(entityType.ClrType)
                .HasQueryFilter(SoftDeleteFilter, Expression.Lambda(body, parameter));
        }
    }

    /// <summary>snake_case column names and camelCase property names inside jsonb documents.</summary>
    public static void ApplySnakeCaseNames(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetDeclaredProperties())
            {
                // The concurrency token maps to the xmin system column.
                if (property.Name != nameof(BaseEntity.Version))
                {
                    property.SetColumnName(ToSnakeCase(property.Name));
                }
            }

            foreach (var complexProperty in entityType.GetDeclaredComplexProperties())
            {
                ApplyJsonNames(complexProperty.ComplexType);
            }
        }
    }

    private static void ApplyJsonNames(IMutableComplexType complexType)
    {
        foreach (var property in complexType.GetDeclaredProperties().Where(p => !p.IsShadowProperty()))
        {
            property.SetJsonPropertyName(JsonNamingPolicy.CamelCase.ConvertName(property.Name));
        }

        foreach (var nested in complexType.GetDeclaredComplexProperties())
        {
            nested.SetJsonPropertyName(JsonNamingPolicy.CamelCase.ConvertName(nested.Name));
            ApplyJsonNames(nested.ComplexType);
        }
    }

    private static string ToSnakeCase(string name)
    {
        var builder = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var current = name[i];
            if (char.IsUpper(current) && i > 0 && (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1])))
            {
                builder.Append('_');
            }

            // Invariant casing: tr-TR would turn "I" into a dotless "ı".
            builder.Append(char.ToLowerInvariant(current));
        }

        return builder.ToString();
    }
}
