using Microsoft.AspNetCore.Builder;

namespace AssetFlow.API.Middleware;

public static class ExceptionMiddlewareExtensions
{
    /// <summary>
    /// Registers <see cref="ExceptionMiddleware"/> as the first middleware
    /// in the pipeline. Use <c>app.UseExceptionMiddleware();</c> immediately
    /// after <c>var app = builder.Build();</c> so all downstream middleware
    /// is wrapped.
    /// </summary>
    public static IApplicationBuilder UseExceptionMiddleware(this IApplicationBuilder app)
        => app.UseMiddleware<ExceptionMiddleware>();
}
