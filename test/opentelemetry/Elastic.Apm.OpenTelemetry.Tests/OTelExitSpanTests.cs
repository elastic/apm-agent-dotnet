// Licensed to Elasticsearch B.V under
// one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System.Diagnostics;
using Elastic.Apm.Api;
using Elastic.Apm.Model;
using Elastic.Apm.Tests.Utilities;
using FluentAssertions;
using Xunit;

namespace Elastic.Apm.OpenTelemetry.Tests;

/// <summary>
/// Verifies that the bridge creates client and producer activities as exit spans, so that they take part in span
/// compression and in dropping fast exit spans, while every other kind of activity stays a regular span.
/// </summary>
[Collection("OpenTelemetry")]
public class OTelExitSpanTests
{
	private static ApmAgent CreateAgent(MockPayloadSender payloadSender, string? exitSpanMinDuration = null) =>
		new(new TestAgentComponents(payloadSender: payloadSender, apmServerInfo: MockApmServerInfo.Version80,
			configuration: new MockConfiguration(openTelemetryBridgeEnabled: "true", spanCompressionEnabled: "true",
				spanCompressionExactMatchMaxDuration: "5s", spanCompressionSameKindMaxDuration: "5s",
				exitSpanMinDuration: exitSpanMinDuration)));

	private static void RunDbQuery(ActivitySource source, string name, Action<Activity>? inActivity = null)
	{
		using var activity = source.StartActivity(name, ActivityKind.Client);
		activity!.SetTag("db.system", "mysql");
		activity.SetTag("db.name", "mydb");
		inActivity?.Invoke(activity);
	}

	[Theory]
	[InlineData(ActivityKind.Client, true)]
	[InlineData(ActivityKind.Producer, true)]
	[InlineData(ActivityKind.Internal, false)]
	[InlineData(ActivityKind.Server, false)]
	[InlineData(ActivityKind.Consumer, false)]
	public void ActivityKindDecidesExitSpan(ActivityKind kind, bool expectedIsExitSpan)
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.Kind");
			using (source.StartActivity("operation", kind))
			{ }
			transaction.End();
		}

		payloadSender.FirstSpan.IsExitSpan.Should().Be(expectedIsExitSpan);
	}

	[Fact]
	public void DbClientActivityIsExitSpanWithDbServiceTarget()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			RunDbQuery(new ActivitySource("Test.ExitSpan.Db"), "SELECT");
			transaction.End();
		}

		var span = payloadSender.FirstSpan;
		span.IsExitSpan.Should().BeTrue();
		span.Type.Should().Be(ApiConstants.TypeDb);
		span.Subtype.Should().Be("mysql");
		span.Context.Service.Target.Type.Should().Be("mysql");
		span.Context.Service.Target.Name.Should().Be("mydb");
		span.Context.Destination.Service.Resource.Should().Be("mysql/mydb");
	}

	[Fact]
	public void HttpClientActivityIsExitSpanWithHttpServiceTarget()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.Http");
			using (var activity = source.StartActivity("GET", ActivityKind.Client))
				activity!.SetTag("http.url", "https://example.com/path");
			transaction.End();
		}

		var span = payloadSender.FirstSpan;
		span.IsExitSpan.Should().BeTrue();
		span.Type.Should().Be(ApiConstants.TypeExternal);
		span.Subtype.Should().Be(ApiConstants.SubtypeHttp);
		span.Context.Service.Target.Type.Should().Be("http");
		span.Context.Service.Target.Name.Should().Be("example.com:443");
	}

	[Fact]
	public void ConsecutiveDbClientActivitiesWithTheSameNameAreCompressed()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.ExactMatch");
			RunDbQuery(source, "SELECT");
			RunDbQuery(source, "SELECT");
			transaction.End();
		}

		payloadSender.Spans.Should().ContainSingle();
		var span = payloadSender.FirstSpan;
		span.Name.Should().Be("SELECT");
		span.Composite.Should().NotBeNull();
		span.Composite.Count.Should().Be(2);
		span.Composite.CompressionStrategy.Should().Be("exact_match");
	}

	[Fact]
	public void ConsecutiveDbClientActivitiesOfTheSameKindAreCompressed()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.SameKind");
			RunDbQuery(source, "SELECT");
			RunDbQuery(source, "UPDATE");
			transaction.End();
		}

		payloadSender.Spans.Should().ContainSingle();
		var span = payloadSender.FirstSpan;
		span.Name.Should().Be("Calls to mysql/mydb");
		span.Composite.Should().NotBeNull();
		span.Composite.Count.Should().Be(2);
		span.Composite.CompressionStrategy.Should().Be("same_kind");
	}

	[Fact]
	public void ConsecutiveInternalActivitiesAreNotCompressed()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.Internal");
			using (source.StartActivity("work", ActivityKind.Internal))
			{ }
			using (source.StartActivity("work", ActivityKind.Internal))
			{ }
			transaction.End();
		}

		payloadSender.Spans.Should().HaveCount(2);
		payloadSender.Spans.Cast<Span>().Should().OnlyContain(s => !s.IsExitSpan && s.Composite == null);
	}

	[Fact]
	public void DbClientActivityWithAChildIsNotCompressed()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.Children");
			RunDbQuery(source, "SELECT", _ =>
			{
				using (source.StartActivity("child", ActivityKind.Internal))
				{ }
			});
			RunDbQuery(source, "SELECT", _ =>
			{
				using (source.StartActivity("child", ActivityKind.Internal))
				{ }
			});
			transaction.End();
		}

		var querySpans = payloadSender.Spans.Cast<Span>().Where(s => s.Name == "SELECT").ToList();
		querySpans.Should().HaveCount(2);
		querySpans.Should().OnlyContain(s => s.Composite == null);
	}

	[Fact]
	public void DbClientActivityThatPropagatedItsContextIsNotCompressed()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			var source = new ActivitySource("Test.ExitSpan.Propagated");
			RunDbQuery(source, "SELECT", _ => agent.Tracer.CurrentSpan.OutgoingDistributedTracingData.Should().NotBeNull());
			RunDbQuery(source, "SELECT", _ => agent.Tracer.CurrentSpan.OutgoingDistributedTracingData.Should().NotBeNull());
			transaction.End();
		}

		payloadSender.Spans.Should().HaveCount(2);
		payloadSender.Spans.Cast<Span>().Should().OnlyContain(s => s.Composite == null);
	}

	[Fact]
	public void SuccessfulDbClientActivityShorterThanExitSpanMinDurationIsDropped()
	{
		var payloadSender = new MockPayloadSender();
		using (var agent = CreateAgent(payloadSender, exitSpanMinDuration: "1m"))
		{
			var transaction = agent.Tracer.StartTransaction("test", "test");
			RunDbQuery(new ActivitySource("Test.ExitSpan.MinDuration"), "SELECT", a => a.SetStatus(ActivityStatusCode.Ok));
			transaction.End();
		}

		payloadSender.WaitForTransactions();
		payloadSender.Spans.Should().BeEmpty();
		payloadSender.FirstTransaction.SpanCount.Dropped.Should().Be(1);
	}
}
