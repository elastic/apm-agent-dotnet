// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Testcontainers.MsSql;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Elastic.Apm.EntityFramework6.Tests;

public sealed class SqlServerFixture(IMessageSink sink) : IAsyncLifetime
{
	private readonly MsSqlContainer _container = RuntimeInformation.IsOSPlatform(OSPlatform.Linux)
			? new MsSqlBuilder().WithImage("mcr.microsoft.com/mssql/server:2022-latest").Build()
			: new MsSqlBuilder().Build();

	private readonly IMessageSink _sink = sink;

	public string ConnectionString => _container.GetConnectionString();

	public async Task InitializeAsync()
	{
		await _container.StartAsync();

		var (stdOut, stdErr) = await _container.GetLogsAsync();

		_sink.OnMessage(new DiagnosticMessage(stdOut));
		_sink.OnMessage(new DiagnosticMessage(stdErr));
	}

	public async Task DisposeAsync()
	{
		using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

		try
		{
			_sink.OnMessage(new DiagnosticMessage($"Stopping {nameof(SqlServerFixture)}"));
			await _container.StopAsync(cts.Token);
		}
		catch (Exception e)
		{
			_sink.OnMessage(new DiagnosticMessage(e.Message));
		}

		_sink.OnMessage(new DiagnosticMessage($"Disposing {nameof(SqlServerFixture)}"));
		await _container.DisposeAsync();
	}
}
