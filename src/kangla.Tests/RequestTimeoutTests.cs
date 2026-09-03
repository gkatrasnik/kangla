using System.Reflection;
using System.Text.Json;
using kangla.WebApi.Controllers;
using kangla.WebApi.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace kangla.Tests;

public class RequestTimeoutTests
{
    [Fact]
    public async Task CustomPolicies_UseExpectedDurationsAndProblemDetailsResponse()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCustomRequestTimeouts();
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<RequestTimeoutOptions>>().Value;
        var defaultPolicy = Assert.IsType<RequestTimeoutPolicy>(options.DefaultPolicy);
        Assert.Equal(TimeSpan.FromSeconds(30), defaultPolicy.Timeout);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, defaultPolicy.TimeoutStatusCode);

        Assert.True(options.Policies.TryGetValue("openai", out var openAiPolicy));
        Assert.Equal(TimeSpan.FromSeconds(90), openAiPolicy.Timeout);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, openAiPolicy.TimeoutStatusCode);

        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        context.Response.StatusCode = defaultPolicy.TimeoutStatusCode!.Value;

        await defaultPolicy.WriteTimeoutResponse!(context);

        context.Response.Body.Position = 0;
        using var response = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, response.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("The request timed out", response.RootElement.GetProperty("title").GetString());
        Assert.Equal("application/problem+json", context.Response.ContentType);
    }

    [Fact]
    public void PlantRecognition_UsesOpenAiPolicy()
    {
        var action = typeof(PlantsController).GetMethod(nameof(PlantsController.RecognizePlant));
        var attribute = action!.GetCustomAttribute<RequestTimeoutAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal("openai", attribute.PolicyName);
    }

    [Fact]
    public async Task RequestTimeoutMiddleware_CancelsWorkAndReturnsGatewayTimeout()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRequestTimeouts();
        await using var provider = services.BuildServiceProvider();
        var application = new ApplicationBuilder(provider);
        var cancellationObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        application.UseRequestTimeouts();
        application.Run(async context =>
        {
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                cancellationObserved.SetResult();
                throw;
            }
        });

        var context = new DefaultHttpContext();
        context.RequestServices = provider;
        context.Response.Body = new MemoryStream();
        context.SetEndpoint(new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(new RequestTimeoutAttribute(milliseconds: 20)),
            "timeout-test"));

        await application.Build()(context);

        Assert.True(cancellationObserved.Task.IsCompleted);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, context.Response.StatusCode);
    }

    [Fact]
    public async Task ClientUpdatesHub_DisablesRequestTimeouts()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSignalR();
        await using var app = builder.Build();

        app.MapClientUpdates();

        var hubEndpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/hubs/client-updates", StringComparison.Ordinal) == true)
            .ToArray();

        Assert.NotEmpty(hubEndpoints);
        Assert.All(
            hubEndpoints,
            endpoint => Assert.Contains(endpoint.Metadata, metadata => metadata is DisableRequestTimeoutAttribute));
    }
}
