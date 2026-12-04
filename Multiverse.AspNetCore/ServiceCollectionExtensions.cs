using System;
using Microsoft.Extensions.DependencyInjection;
using Multiverse.Globalization.Serialization;

namespace Multiverse.Globalization.AspNetCore;

/// <summary>Registers Multiverse with ASP.NET Core.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures JSON for both minimal APIs and MVC controllers so <c>Country</c>,
    /// <c>Currency</c>, <c>Language</c>, <c>Iban</c>, and <c>VatNumber</c> are read and written
    /// as ISO codes — <c>{"country":"PK","currency":"PKR"}</c> — instead of as full objects.
    /// <para>
    /// Route and query binding needs no registration: the types implement <c>TryParse</c> and
    /// <c>IParsable&lt;T&gt;</c>, so <c>app.MapGet("/holidays/{country}", (Country country) =&gt; ...)</c>
    /// works out of the box.
    /// </para>
    /// </summary>
    public static IServiceCollection AddMultiverse(this IServiceCollection services)
    {
        if (services is null)
            throw new ArgumentNullException(nameof(services));

        services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(o => o.SerializerOptions.AddMultiverseConverters());
        services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(o => o.JsonSerializerOptions.AddMultiverseConverters());
        return services;
    }
}
