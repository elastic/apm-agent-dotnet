// Licensed to Elasticsearch B.V under
// one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Elastic.Apm.Tests.MockApmServer;
using Elastic.Apm.Tests.Utilities;
using Elastic.Apm.Tests.Utilities.XUnit;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Elastic.Apm.Profiler.Managed.Tests.AdoNet
{
	[Collection("MySql")]
	public class MySqlCommandTests
	{
		private readonly MySqlFixture _fixture;
		private readonly ITestOutputHelper _output;

		public MySqlCommandTests(MySqlFixture fixture, ITestOutputHelper output)
		{
			_fixture = fixture;
			_output = output;
		}

		[DockerTheory]
		[ClassData(typeof(AdoNetTestData))]
		public async Task CaptureAutoInstrumentedSpans(string targetFramework)
		{
			var apmLogger = new InMemoryBlockingLogger(Elastic.Apm.Logging.LogLevel.Error);
			var apmServer = new MockApmServer(apmLogger, nameof(CaptureAutoInstrumentedSpans));
			var port = apmServer.FindAvailablePortToListen();
			apmServer.RunInBackground(port);

			using (var profiledApplication = new ProfiledApplication("MySqlDataSample"))
			{
				IDictionary<string, string> environmentVariables = new Dictionary<string, string>
				{
					["ELASTIC_APM_SERVER_URL"] = $"http://localhost:{port}",
					["MYSQL_CONNECTION_STRING"] = _fixture.ConnectionString,
					["ELASTIC_APM_DISABLE_METRICS"] = "*",
					["ELASTIC_APM_EXIT_SPAN_MIN_DURATION"] = "0",
					["ELASTIC_APM_SPAN_COMPRESSION_ENABLED"] = "false",
					// MySql.Data 8.1+ emits its own "connector-net" activities, which the OpenTelemetry bridge would turn into
					// extra transactions. This test covers the profiler integration only.
					["ELASTIC_APM_OPENTELEMETRY_BRIDGE_DENIED_ACTIVITY_SOURCES"] = "connector-net"
				};

				profiledApplication.Start(
					targetFramework,
					TimeSpan.FromMinutes(4),
					environmentVariables,
					null,
					line => _output.WriteLine(line.Line),
					exception => _output.WriteLine($"{exception}"));
			}

			// RunAllAsync<TDbCommand> transaction
			// RunBaseTypesAsync transaction
			apmServer.ReceivedData.Transactions.Should().HaveCount(2);

			// MySql.Data 8.4 declares its own MySqlCommand.ExecuteReaderAsync(CommandBehavior), which the profiler
			// does not instrument yet, so the typed RunAllAsync<TDbCommand> run captures one span fewer.
			// See https://github.com/elastic/apm-agent-dotnet/issues/2861
			const int uninstrumentedExecuteReaderAsyncSpans = 1;

			apmServer.ReceivedData.Spans.Should()
				.HaveCount(AdoNetTestData.DbRunnerExpectedTotalSpans - uninstrumentedExecuteReaderAsyncSpans);

			var genericTransaction = apmServer.ReceivedData.Transactions.FirstOrDefault(t => t.Name == "RunAllAsync<TDbCommand>");
			genericTransaction.Should().NotBeNull();

			var genericSpans = apmServer.ReceivedData.Spans.Where(s => s.TransactionId == genericTransaction.Id).ToList();
			genericSpans.Should().HaveCount(AdoNetTestData.DbRunnerExpectedRunAllAsyncSpans - uninstrumentedExecuteReaderAsyncSpans);

			var baseTransaction = apmServer.ReceivedData.Transactions.FirstOrDefault(t => t.Name == "RunBaseTypesAsync");
			baseTransaction.Should().NotBeNull();

			var baseSpans = apmServer.ReceivedData.Spans.Where(s => s.TransactionId == baseTransaction.Id).ToList();
			baseSpans.Should().HaveCount(AdoNetTestData.DbRunnerExpectedRunBaseTypesAsyncSpans);

			await apmServer.StopAsync();
		}
	}
}
