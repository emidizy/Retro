using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Retro.Application.Common;
using Retro.Application.Identity.Dtos;
using Retro.Application.Retrospectives.Dtos;
using Retro.Application.Teams.Dtos;
using Retro.Application.Workspaces.Dtos;
using Retro.Domain.Retrospectives.Enums;
using Retro.Domain.Workspaces.Entities;
using Retro.Domain.Workspaces.Enums;
using Retro.Infrastructure.Persistence;

namespace Retro.IntegrationTests;

public sealed class RetroApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"RetroIntegration_{Guid.NewGuid():N}";
    private readonly string _environment;
    private readonly IDictionary<string, string?>? _settings;

    public RetroApiFactory(string environment = "Development", IDictionary<string, string?>? settings = null)
    {
        _environment = environment;
        _settings = settings;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.UseContentRoot(FindWebApiContentRoot());
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            if (_settings is not null)
            {
                configuration.AddInMemoryCollection(_settings);
            }
        });
        builder.ConfigureServices(services =>
        {
            var toRemove = services
                .Where(descriptor =>
                    descriptor.ServiceType == typeof(DbContextOptions<RetroDbContext>) ||
                    descriptor.ServiceType == typeof(RetroDbContext) ||
                    descriptor.ServiceType == typeof(IRetroDbContext) ||
                    (descriptor.ServiceType.IsGenericType &&
                     descriptor.ServiceType.GetGenericArguments().Contains(typeof(RetroDbContext))))
                .ToList();

            foreach (var descriptor in toRemove)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<RetroDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.AddScoped<IRetroDbContext>(provider => provider.GetRequiredService<RetroDbContext>());
        });
    }

    private static string FindWebApiContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "Retro.Backend", "Retro.WebApi");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the Retro.WebApi content root.");
    }
}

public sealed class ApiEnvelope<T>
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public T? Data { get; set; }

    public string? Error { get; set; }
}

public sealed class TestApi : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly RetroApiFactory _factory;

    public TestApi(RetroApiFactory? factory = null)
    {
        _factory = factory ?? new RetroApiFactory();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RetroDbContext>();
        if (!db.PlanLimits.Any())
        {
            db.PlanLimits.AddRange(
                new PlanLimit(WorkspacePlan.Free, 1, 1, 8, 8, 30, false, false, false, false, false),
                new PlanLimit(WorkspacePlan.Pro, null, null, null, null, null, true, true, true, true, true));
            db.SaveChanges();
        }
    }

    public RetroApiFactory Factory => _factory;

    public HttpClient Client { get; }

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
    }

    public async Task<AuthResponse> SignInAsync(string email, string displayName)
    {
        var response = await SendAsync<AuthResponse>(
            HttpMethod.Post,
            "/api/auth/dev",
            new DevSignInRequest { Email = email, DisplayName = displayName },
            null);
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body?.Message);
        return response.Body!.Data!;
    }

    public async Task<WorkspaceDto> GetFirstWorkspaceAsync(string token)
    {
        var response = await SendAsync<List<WorkspaceDto>>(HttpMethod.Get, "/api/workspaces", null, token);
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body?.Message);
        return response.Body!.Data![0];
    }

    public async Task<TeamDto> CreateTeamAsync(string token, Guid workspaceId, string name)
    {
        var response = await SendAsync<TeamDto>(
            HttpMethod.Post,
            "/api/teams",
            new CreateTeamRequest { WorkspaceId = workspaceId, Name = name },
            token);
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body?.Message);
        return response.Body!.Data!;
    }

    public async Task<RetrospectiveDto> CreateRetrospectiveAsync(string token, Guid teamId, string title)
    {
        var response = await SendAsync<RetrospectiveDto>(
            HttpMethod.Post,
            $"/api/teams/{teamId}/retrospectives",
            new CreateRetrospectiveRequest { Title = title, TemplateType = RetrospectiveTemplate.Classic },
            token);
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.Created), response.Body?.Message);
        return response.Body!.Data!;
    }

    public async Task<JoinRetrospectiveResponse> JoinFacilitatorAsync(string token, Guid retrospectiveId)
    {
        var response = await SendAsync<JoinRetrospectiveResponse>(
            HttpMethod.Post,
            $"/api/retrospectives/{retrospectiveId}/join",
            new JoinRetrospectiveRequest { DisplayName = "Facilitator", IsAnonymous = false },
            token);
        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.OK), response.Body?.Message);
        return response.Body!.Data!;
    }

    public async Task<(HttpStatusCode Status, ApiEnvelope<T>? Body)> SendAsync<T>(
        HttpMethod method,
        string path,
        object? body,
        string? token)
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        using var response = await Client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        ApiEnvelope<T>? envelope = null;
        if (!string.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith('{'))
        {
            envelope = JsonSerializer.Deserialize<ApiEnvelope<T>>(text, JsonOptions);
        }

        return (response.StatusCode, envelope);
    }

    public async Task<(HttpStatusCode Status, string Content)> SendRawAsync(HttpMethod method, string path, string? token)
    {
        using var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await Client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
