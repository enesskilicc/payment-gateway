using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PSP.DOMAIN.Models;

namespace PSP.INFRASTRUCTURE.Persistence.Configurations;

internal static class Collations
{
    internal const string Turkish = "Turkish_100_CI_AS_SC";
    internal const string CaseSensitive = "Latin1_General_100_BIN2";
}

internal static class MappingExtensions
{
    internal static PropertyBuilder<T> IsCode<T>(this PropertyBuilder<T> property, int maxLength) =>
        property.HasMaxLength(maxLength).IsUnicode(false).UseCollation(Collations.CaseSensitive);

    internal static PropertyBuilder<TEnum> IsStatus<TEnum>(this PropertyBuilder<TEnum> property)
        where TEnum : struct, Enum =>
        property.HasConversion<string>().HasMaxLength(30).IsUnicode(false).IsRequired();

    internal static void OwnsMoney<TEntity>(this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, Money?>> navigation, string amountColumn, string currencyColumn)
        where TEntity : class =>
        builder.OwnsOne(navigation, money =>
        {
            money.Property(x => x.Amount).HasColumnName(amountColumn);
            money.Property(x => x.Currency).HasColumnName(currencyColumn).IsCode(3).IsRequired();
        });
}
