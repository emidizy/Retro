using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Retro.Application.Notifications.Models;
using Retro.Application.Notifications.Options;
using Retro.Infrastructure.Notifications;

namespace Retro.UnitTests.Notifications.Services;

[TestFixture]
public sealed class BrevoEmailSenderTests
{
    [Test]
    public async Task SendAsync_PostsExpectedPayloadAndApiKeyToBrevo()
    {
        var handler = new RecordingHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("{\"messageId\":\"message-1\"}", Encoding.UTF8, "application/json")
            });
        var sender = CreateSender(handler, "test-api-key");
        var message = new EmailMessage(
            "member@test.local",
            "Test Member",
            "notifications@retro.test",
            "Retro subject",
            "Retro body",
            "Retro Team");

        await sender.SendAsync(message);

        Assert.That(handler.Request, Is.Not.Null);
        Assert.That(handler.Request!.Method, Is.EqualTo(HttpMethod.Post));
        Assert.That(handler.Request.RequestUri, Is.EqualTo(new Uri("https://api.brevo.com/v3/smtp/email")));
        Assert.That(handler.Request.Headers.GetValues("api-key"), Is.EqualTo(new[] { "test-api-key" }));
        Assert.That(handler.Body, Is.Not.Null);
        using var payload = JsonDocument.Parse(handler.Body!);
        var root = payload.RootElement;
        Assert.That(root.GetProperty("sender").GetProperty("name").GetString(), Is.EqualTo("Retro Team"));
        Assert.That(root.GetProperty("sender").GetProperty("email").GetString(), Is.EqualTo("notifications@retro.test"));
        Assert.That(root.GetProperty("to")[0].GetProperty("email").GetString(), Is.EqualTo("member@test.local"));
        Assert.That(root.GetProperty("to")[0].GetProperty("name").GetString(), Is.EqualTo("Test Member"));
        Assert.That(root.GetProperty("subject").GetString(), Is.EqualTo("Retro subject"));
        Assert.That(root.GetProperty("textContent").GetString(), Is.EqualTo("Retro body"));
    }

    [Test]
    public async Task SendAsync_UsesConfiguredEndpoint()
    {
        var handler = new RecordingHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.Created));
        var sender = CreateSender(handler, "test-api-key", "https://brevo.test/v3/smtp/email");

        await sender.SendAsync(
            new EmailMessage("member@test.local", "Member", "notifications@retro.test", "Subject", "Body"));

        Assert.That(handler.Request?.RequestUri, Is.EqualTo(new Uri("https://brevo.test/v3/smtp/email")));
    }

    [Test]
    public void SendAsync_ThrowsWhenBrevoRejectsRequest()
    {
        var handler = new RecordingHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("{\"message\":\"Invalid sender\"}", Encoding.UTF8, "application/json")
            });
        var sender = CreateSender(handler, "test-api-key");
        var message = new EmailMessage(
            "member@test.local",
            "Test Member",
            "notifications@retro.test",
            "Subject",
            "Body");

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(message));

        Assert.That(exception!.Message, Does.Contain("400"));
        Assert.That(exception.Message, Does.Contain("Invalid sender"));
    }

    [Test]
    public void SendAsync_ThrowsWhenApiKeyIsMissing()
    {
        var handler = new RecordingHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.Created));
        var sender = CreateSender(handler, " ");

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(
            new EmailMessage("member@test.local", "Member", "notifications@retro.test", "Subject", "Body")));

        Assert.That(exception!.Message, Does.Contain("Brevo:ApiKey"));
        Assert.That(handler.Request, Is.Null);
    }

    private static BrevoEmailSender CreateSender(
        RecordingHttpMessageHandler handler,
        string apiKey,
        string endpoint = BrevoOptions.DefaultEndpoint)
        => new(
            new HttpClient(handler)
            {
                BaseAddress = new Uri("https://api.brevo.com/v3/")
            },
            Options.Create(new BrevoOptions
            {
                ApiKey = apiKey,
                Endpoint = endpoint
            }),
            NullLogger<BrevoEmailSender>.Instance);

    private sealed class RecordingHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return response;
        }
    }
}
