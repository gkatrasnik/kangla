using System.Security.Claims;
using System.Text.Encodings.Web;
using kangla.WebApi.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace kangla.Tests;

public class RequestLoggingTests
{
    [Theory]
    [InlineData(true, "user-123")]
    [InlineData(false, "Anonymous")]
    public async Task RequestLogs_UseAuthenticatedIdentity(bool authenticated, string expectedUserId)
    {
        var sink = new CollectingSink();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.Services.AddSerilog((services, configuration) => configuration
            .Enrich.FromLogContext()
            .WriteTo.Sink(sink), preserveStaticLogger: true);
        // Keep the request logger local to this test instead of using Serilog's static logger.
        builder.Services.AddOptions<Serilog.AspNetCore.RequestLoggingOptions>()
            .Configure<Serilog.ILogger>((options, logger) => options.Logger = logger);
        builder.Services.AddCustomExceptionHandlers();
        builder.Services.AddCustomRequestTimeouts();
        builder.Services.AddSecurityRateLimiting();
        builder.Services.AddCors(options => options.AddPolicy("AllowAllOrigins", policy => policy.AllowAnyOrigin()));
        builder.Services.AddAuthentication("test").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("test", _ => { });
        builder.Services.AddAuthorization();
        await using var app = builder.Build();
        var pipeline = new ApplicationBuilder(app.Services);
        pipeline.UseCustomMiddlewares(app.Environment);
        pipeline.Run(context =>
        {
            context.RequestServices.GetRequiredService<ILogger<RequestLoggingTests>>()
                .LogWarning("Validation warning test");
            return Task.CompletedTask;
        });

        var context = new DefaultHttpContext { RequestServices = app.Services };
        context.Request.Method = "POST";
        context.Request.Path = "/api/Plants";
        if (authenticated)
        {
            context.Request.Headers.Authorization = "test";
        }

        await pipeline.Build()(context);

        var validationLog = Assert.Single(sink.Events, entry => entry.MessageTemplate.Text == "Validation warning test");
        var requestLog = Assert.Single(sink.Events, entry => entry.Properties.ContainsKey("Elapsed"));
        foreach (var entry in new[] { validationLog, requestLog })
        {
            Assert.Equal(expectedUserId, Assert.IsType<ScalarValue>(entry.Properties["UserId"]).Value);
        }
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("Authorization"))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-123")], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
