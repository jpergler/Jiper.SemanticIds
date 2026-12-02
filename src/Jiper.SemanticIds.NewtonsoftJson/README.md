# Jiper.SemanticIds.NewtonsoftJson

Newtonsoft.Json support for [Jiper.SemanticIds](https://github.com/jpergler/Jiper.SemanticIds). One converter handles every semantic ID type and writes it as a string, such as `"orders/123"`.

```csharp
var settings = new JsonSerializerSettings().AddSemanticIds();
var json = JsonConvert.SerializeObject(order, settings);
```

In ASP.NET Core with `AddNewtonsoftJson`:

```csharp
builder.Services.AddControllers().AddNewtonsoftJson(o => o.SerializerSettings.AddSemanticIds());
```
