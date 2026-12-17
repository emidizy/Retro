using NUnit.Framework;
using Retro.Infrastructure.Observability.Services;

namespace Retro.UnitTests.Observability.Services;

public class RetroMetricsTests
{
    [Test]
    public void RenderPrometheus_IncludesCountersDurationsAndGauge()
    {
        // Arrange
        var metrics = new RetroMetrics();

        // Act
        metrics.FeedbackCreated(isAnonymous: true);
        metrics.FeedbackCreated(isAnonymous: false);
        metrics.FeedbackCreated(isAnonymous: false);
        metrics.HttpRequestCompleted("POST", "api/feedback", 201, 25);
        metrics.SignalRConnected();
        metrics.SignalRConnected();
        metrics.SignalRDisconnected();
        var output = metrics.RenderPrometheus();

        // Assert
        Assert.That(output, Does.Contain("# TYPE retro_feedback_created_total counter"));
        Assert.That(output, Does.Contain("retro_feedback_created_total{anonymous=\"true\"} 1"));
        Assert.That(output, Does.Contain("retro_feedback_created_total{anonymous=\"false\"} 2"));
        Assert.That(output, Does.Contain("retro_http_requests_total{endpoint=\"api/feedback\",method=\"POST\",status_code=\"201\"} 1"));
        Assert.That(output, Does.Contain("# TYPE retro_http_request_duration_seconds summary"));
        Assert.That(output, Does.Contain("retro_http_request_duration_seconds_sum{endpoint=\"api/feedback\",method=\"POST\"} 0.025"));
        Assert.That(output, Does.Contain("retro_http_request_duration_seconds_count{endpoint=\"api/feedback\",method=\"POST\"} 1"));
        Assert.That(output, Does.Contain("retro_signalr_connections_active 1"));
    }

    [Test]
    public void RenderPrometheus_EscapesLabelValues()
    {
        // Arrange
        var metrics = new RetroMetrics();

        // Act
        metrics.ExportGenerated("markdown\"test");
        var output = metrics.RenderPrometheus();

        // Assert
        Assert.That(output, Does.Contain("retro_exports_generated_total{format=\"markdown\\\"test\"} 1"));
    }
}
