using System.ComponentModel;
using System.Globalization;

namespace Jiper.SemanticIds;

/// <summary>
/// Converts any semantic ID from and to a string. It is attached to <see cref="SemanticId{TSelf}"/>, so
/// <see cref="TypeDescriptor.GetConverter(Type)"/> finds it for every ID type, including ones derived by hand.
/// ASP.NET Core MVC model binding and Newtonsoft.Json dictionary keys use it.
/// </summary>
/// <param name="type">The ID type.</param>
public class SemanticIdTypeConverter(Type type) : TypeConverter
{
    private readonly SemanticIdDescriptor descriptor = SemanticIdDescriptor.For(type);

    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc />
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text ? descriptor.Parse(text) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc />
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        destinationType == typeof(string) && value is ISemanticId id ? id.Value : base.ConvertTo(context, culture, value, destinationType);

    /// <inheritdoc />
    public override bool IsValid(ITypeDescriptorContext? context, object? value) =>
        value is string text ? descriptor.TryParse(text, out _) : base.IsValid(context, value);
}

/// <summary>The type converter for <typeparamref name="TSelf"/>, without reflection. The source generator attaches it.</summary>
/// <typeparam name="TSelf">The ID type.</typeparam>
public sealed class SemanticIdTypeConverter<TSelf>() : SemanticIdTypeConverter(typeof(TSelf))
    where TSelf : SemanticId<TSelf>, ISemanticIdDefinition<TSelf>;
