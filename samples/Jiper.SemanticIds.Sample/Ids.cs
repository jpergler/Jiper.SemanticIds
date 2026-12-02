using Jiper.SemanticIds;

namespace Jiper.SemanticIds.Sample;

// This is all an ID type needs. The generator adds the rest: parsing, JSON, binding, comparison.

[SemanticId("customers")]
public sealed partial record CustomerId;

[SemanticId("orders")]
public sealed partial record OrderId;
