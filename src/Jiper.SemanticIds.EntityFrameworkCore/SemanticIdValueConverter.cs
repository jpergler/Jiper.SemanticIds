using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Jiper.SemanticIds.EntityFrameworkCore;

/// <summary>Stores <typeparamref name="TSelf"/> as its full string value, such as <c>orders/123</c>.</summary>
/// <typeparam name="TSelf">The ID type.</typeparam>
public sealed class SemanticIdValueConverter<TSelf>() : ValueConverter<TSelf, string>(
    id => id.Value,
    value => SemanticId<TSelf>.ParseExact(value))
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>;
