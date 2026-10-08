using Kangla.WebApi.Middlewares;
using kangla.WebApi.ClientUpdates;
using Microsoft.AspNetCore.Http.Timeouts;
using Serilog;

namespace kangla.WebApi.Extensions
{
    public static class WebApplicatinExtensions
    {
        public static void MapClientUpdates(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapHub<ClientUpdatesHub>("/hubs/client-updates").DisableRequestTimeout();
        }

        public static void UseCustomMiddlewares(this IApplicationBuilder app, IHostEnvironment env)
        {
            app.UseExceptionHandler();
            //app.UseStatusCodePages();
            app.Use(async (context, next) =>
            {
                if (context.Request.Path.StartsWithSegments("/hubs/client-updates")
                    && context.Request.Query.TryGetValue("access_token", out var accessToken)
                    && !string.IsNullOrWhiteSpace(accessToken))
                {
                    context.Request.Headers.Authorization = $"Bearer {accessToken}";
                }

                await next();
            });
            // Populate the principal before capturing UserId for the request log scope.
            app.UseAuthentication();
            app.UseMiddleware<SerilogEnrichmentMiddleware>();
            app.UseSerilogRequestLogging();
            if (env.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            app.UseRouting();
            app.UseRequestTimeouts();
            app.UseCors("AllowAllOrigins");
            app.UseRateLimiter();
            app.UseAuthorization();
        }
    }
}
