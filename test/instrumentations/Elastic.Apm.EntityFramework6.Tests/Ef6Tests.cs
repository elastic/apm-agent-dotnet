// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Data.Entity;
using System.Data.Entity.SqlServer;
using System.Data.SqlClient;
using System.Linq;
using Elastic.Apm.Api;
using Elastic.Apm.Tests.Utilities;
using Elastic.Apm.Tests.Utilities.XUnit;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace Elastic.Apm.EntityFramework6.Tests;

public class Ef6Tests : IClassFixture<SqlServerFixture>
{
	// Ef6Interceptor uses the static Agent instance, which can only be configured once per process.
	private static readonly MockPayloadSender PayloadSender = new();
	private static readonly Lazy<bool> StaticAgent = new(() =>
	{
		Agent.Setup(new TestAgentComponents(payloadSender: PayloadSender));
		return true;
	});

	private readonly string _connectionString;
	private readonly ITestOutputHelper _output;

	public Ef6Tests(SqlServerFixture fixture, ITestOutputHelper output)
	{
		_ = StaticAgent.Value;
		_connectionString = fixture.ConnectionString;
		_output = output;
	}

	[DockerFact]
	public void Ef6Interceptor_CapturesSpans_ForCommandsInTransaction()
	{
		const string personName = "FirstPerson";
		ITransaction transaction = null;

		// A new database, so that CreateIfNotExists() creates the database and its schema inside the transaction.
		var database = $"ef6_{Guid.NewGuid():N}";
		var connectionString = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = database }.ConnectionString;

		using (var db = new MyContext(connectionString))
		{
			Agent.Tracer.CaptureTransaction(nameof(Ef6Interceptor_CapturesSpans_ForCommandsInTransaction), "test", t =>
			{
				transaction = t;
				db.Database.CreateIfNotExists();
				db.People.Add(new Person { Name = personName });
				db.SaveChanges();
				db.People.Count(p => p.Name == personName).Should().BePositive();
			});
		}

		var spans = SpansOf(transaction);
		foreach (var span in spans)
			_output.WriteLine($"{span.Name}: {span.Context.Db?.Statement}");

		spans.Should().NotBeEmpty();
		spans.Should().OnlyContain(s => s.Type == ApiConstants.TypeDb && s.Subtype == ApiConstants.SubtypeMssql);
		spans.Should().OnlyContain(s => s.Context.Db != null);

		var peopleSpans = spans.Where(s => ContainsAll(s.Context.Db.Statement, "people")).ToArray();
		peopleSpans.Should().OnlyContain(s => s.Context.Db.Instance == database);
		peopleSpans.Should().Contain(s => ContainsAll(s.Context.Db.Statement, "create table"));
		peopleSpans.Should().Contain(s => ContainsAll(s.Context.Db.Statement, "insert"));
		peopleSpans.Should().Contain(s => ContainsAll(s.Context.Db.Statement, "select"));
	}

	[DockerFact]
	public void Ef6Interceptor_DoesNotCaptureSpans_WithoutTransaction()
	{
		var statement = $"SELECT 1 /* {Guid.NewGuid():N} */";

		using (var db = new MyContext(_connectionString))
			db.Database.SqlQuery<int>(statement).Single().Should().Be(1);

		PayloadSender.Spans.Should().NotContain(s => s.Context.Db != null && s.Context.Db.Statement == statement);
	}

	private static ISpan[] SpansOf(ITransaction transaction) =>
		PayloadSender.Spans.Where(s => s.TransactionId == transaction.Id).ToArray();

	private static bool ContainsAll(string value, params string[] parts) =>
		value != null && parts.All(p => value.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0);
}

public class CodeConfig : DbConfiguration
{
	public CodeConfig()
	{
		// Code-based provider registration: .NET (Core) has no machine.config to register the provider.
		SetProviderFactory("System.Data.SqlClient", SqlClientFactory.Instance);
		SetProviderServices(SqlProviderServices.ProviderInvariantName, SqlProviderServices.Instance);
		// Create the schema only through explicit Database.CreateIfNotExists() calls, so that tests do not depend on run order.
		SetDatabaseInitializer<MyContext>(null);
		AddInterceptor(new Ef6Interceptor());
	}
}

[DbConfigurationType(typeof(CodeConfig))]
public class MyContext(string nameOrConnectionString) : DbContext(nameOrConnectionString)
{

	public DbSet<Person> People { get; set; }
}

public class Person
{
	public int Id { get; set; }
	public string Name { get; set; }
}
