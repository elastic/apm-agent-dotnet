// Licensed to Elasticsearch B.V under
// one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Collections.Generic;
using Elastic.Apm.Helpers;
using Elastic.Apm.Logging;

namespace Elastic.Apm.Config
{

	/// <summary> Implements the dynamic lookup of a configuration option </summary>
	public interface IConfigurationLookup
	{
		ConfigurationKeyValue Lookup(ConfigurationOption option);
	}

	/// <summary> A description for the configuration </summary>
	public interface IConfigurationDescription
	{
		string Description { get; }
	}

	/// <summary>
	/// Reads configuration values used to configure the agent
	/// </summary>
	public interface IConfigurationReader : IConfigurationDescription, IConfigurationLookup
	{
		/// <summary>
		/// The API key used to send data to the APM server.
		/// Ensures that only your agents can send data to your APM server.
		/// </summary>
		string ApiKey { get; }

		/// <summary>
		/// When defined, all namespaces not starting with one of the values of this collection are ignored when determining
		/// Exception culprit.
		/// This suppresses any configuration of <see cref="ExcludedNamespaces" />
		/// </summary>
		IReadOnlyCollection<string> ApplicationNamespaces { get; }

		/// <summary>
		/// Controls which baggage values are automatically attached to the given event (transactions, spans, errors). Baggage values are derived from the `baggage` header defined in
		/// https://www.w3.org/TR/baggage/.
		/// You can programmatically write and read baggage values via the Activity API.
		/// </summary>
		IReadOnlyList<WildcardMatcher> BaggageToAttach { get; }

		/// <summary>
		/// For transactions that are HTTP requests, the agent can optionally capture the request body, e.g., POST variables.
		/// If the request has a body and this setting is disabled, the body will be shown as [REDACTED].
		/// Valid values are <c>off</c>, <c>errors</c>, <c>transactions</c> and <c>all</c>.
		/// </summary>
		string CaptureBody { get; }

		/// <summary>
		/// Configures for which content types the body should be captured.
		/// </summary>
		List<string> CaptureBodyContentTypes { get; }

		/// <summary>
		/// Capture request and response headers, including cookies.
		/// </summary>
		bool CaptureHeaders { get; }

		/// <summary>
		/// Whether the agent is configured to make periodic requests to the APM server to fetch and use the latest
		/// APM agent central configuration.
		/// </summary>
		bool CentralConfig { get; }

		/// <summary>
		/// Specify which cloud provider should be assumed for metadata collection. By default, the agent will attempt to detect
		/// the cloud
		/// provider or, if that fails, will use trial and error to collect the metadata. Valid options are "aws", "gcp", and
		/// "azure".
		/// If this config value is set to "False", no cloud metadata will be collected.
		/// </summary>
		string CloudProvider { get; }

		/// <summary>
		/// If <c>true</c>, the default, the agent compresses the event data it sends to APM server with gzip, which
		/// considerably reduces network traffic for a small CPU cost. Set it to <c>false</c> if something between the agent
		/// and APM server cannot handle compressed request bodies.
		/// </summary>
		bool CompressRequestBody { get; }

		/// <summary>
		/// Disables the collection of certain metrics. If the name of a metric matches any of the wildcard expressions, it will
		/// not be collected
		/// </summary>
		IReadOnlyList<WildcardMatcher> DisableMetrics { get; }

		/// <summary>
		/// Enables the agent.
		/// When set to <c>true</c> (the default), the agent is enabled.
		/// When set to <c>false</c>, the agent is disabled, including instrumentation and remote config polling.
		/// The value of <see cref="Enabled" /> cannot be changed during the lifetime of the application.
		/// <para />
		/// To dynamically change agent operation, use <see cref="Recording" />
		/// </summary>
		bool Enabled { get; }

		/// <summary>
		/// Enables OpenTelemetry bridging. If this is set to <code>true</code>, the agent will automatically capture every
		/// <see cref="System.Diagnostics.Activity" /> as part of a trace captured in Elastic APM.
		/// </summary>
		bool OpenTelemetryBridgeEnabled { get; }

		/// <summary>
		/// A list of wildcard patterns matching the names of the <see cref="System.Diagnostics.ActivitySource" />s the
		/// OpenTelemetry bridge subscribes to. Defaults to <code>*</code>, which admits every activity source. The
		/// effective default is every non-experimental source, because
		/// <see cref="OpenTelemetryBridgeExperimentalSourcesEnabled" /> is disabled.
		/// <para>
		/// Evaluated together with <see cref="OpenTelemetryBridgeDeniedActivitySources" />: a source is observed when it
		/// matches this list and does not match the denied list.
		/// </para>
		/// </summary>
		IReadOnlyList<WildcardMatcher> OpenTelemetryBridgeAllowedActivitySources { get; }

		/// <summary>
		/// A list of wildcard patterns matching the names of the <see cref="System.Diagnostics.ActivitySource" />s the
		/// OpenTelemetry bridge must not subscribe to. Empty by default. A match here always wins over
		/// <see cref="OpenTelemetryBridgeAllowedActivitySources" />.
		/// </summary>
		IReadOnlyList<WildcardMatcher> OpenTelemetryBridgeDeniedActivitySources { get; }

		/// <summary>
		/// Whether the OpenTelemetry bridge subscribes to experimental activity sources, whose names begin
		/// with <code>Experimental.</code>. Defaults to <code>false</code>.
		/// <para>
		/// .NET 9 introduced experimental sources for DNS resolution, socket connect, TLS handshake and HTTP connection
		/// setup. They only emit while a listener is subscribed, so the bridge is what activates them. When this is
		/// <code>false</code>, the bridge applies an additional effective <code>Experimental.*</code> deny rule;
		/// <see cref="OpenTelemetryBridgeDeniedActivitySources" /> itself is left exactly as configured.
		/// </para>
		/// </summary>
		bool OpenTelemetryBridgeExperimentalSourcesEnabled { get; }

		/// <summary>
		/// The name of the environment this service is deployed in.
		/// </summary>
		/// <example>production</example>
		string Environment { get; }

		/// <summary>
		/// A list of namespaces to exclude when reading an exception's StackTrace to determine the culprit.
		/// Namespaces are checked with string.StartsWith() so "System." matches all System namespaces
		/// </summary>
		IReadOnlyCollection<string> ExcludedNamespaces { get; }

		/// <summary>
		/// Sets the minimum duration of exit spans. Exit spans with a duration lesser than this threshold are attempted to be
		/// discarded.
		/// If the exit span is equal or greater the threshold, it should be kept.
		/// In some cases exit spans cannot be discarded. For example, spans that propagate the trace context to downstream
		/// services,
		/// such as outgoing HTTP requests, can't be discarded.
		/// However, external calls that don't propagate context, such as calls to a database, can be discarded using this
		/// threshold.
		/// Additionally, spans that lead to an error can't be discarded.
		/// </summary>
		double ExitSpanMinDuration { get; }

		/// <summary>
		/// The maximal amount of time (in seconds) events are held in queue until there is enough to send a batch.
		/// It's possible for a batch to contain less then <seealso cref="MaxBatchEventCount" /> events
		/// if there are events that need to be sent out because they were held for too long.
		/// A lower value will increase the load on your APM server,
		/// while a higher value can increase the memory pressure on your app.
		/// A higher value also impacts the time until transactions are indexed and searchable in Elasticsearch.
		/// <list type="bullet">
		/// 	<item>
		/// 		<description>
		/// 			Positive number - The maximal amount of time to hold events in queue.
		/// 		</description>
		/// 	</item>
		/// 	<item>
		/// 		<description>
		/// 			0 - Events are not held in queue but are sent immediately.
		/// 		</description>
		/// 	</item>
		/// 	<item>
		/// 		<description>
		/// 			Negative - Invalid and the default value is used instead.
		/// 		</description>
		/// 	</item>
		/// </list>
		/// Default value: <seealso cref="ConfigConsts.DefaultValues.FlushIntervalInMilliseconds" />
		/// </summary>
		TimeSpan FlushInterval { get; }

		IReadOnlyDictionary<string, string> GlobalLabels { get; }

		/// <summary>
		/// Allows for the reported hostname to be manually specified. If unset, the hostname will be detected.
		/// </summary>
		string HostName { get; }

		/// <summary>
		/// Disables the tracing of messages from certain queues, topics exchanges.
		/// If the name of a queue, topic or exchange matches any of the wildcard expressions, it will
		/// not be traced
		/// </summary>
		IReadOnlyList<WildcardMatcher> IgnoreMessageQueues { get; }

		/// <summary>
		/// The logging level for the agent.
		/// </summary>
		LogLevel LogLevel { get; }

		/// <summary>
		/// The maximal number of events to send in a batch.
		/// It's possible for a batch contain less then the maximum events
		/// if there are events that need to be sent out because they were held for too long.
		/// <list type="bullet">
		/// 	<item>
		/// 		<description>
		/// 			Positive number - The maximal number of of events to send in a batch.
		/// 		</description>
		/// 	</item>
		/// 	<item>
		/// 		<description>
		/// 			0  and negative - Invalid and the default value is used instead.
		/// 		</description>
		/// 	</item>
		/// </list>
		/// Default value: <seealso cref="ConfigConsts.DefaultValues.MaxBatchEventCount" />
		/// Also see: <seealso cref="FlushInterval" /> and <seealso cref="MaxQueueEventCount" />
		/// </summary>
		int MaxBatchEventCount { get; }

		/// <summary>
		/// The maximal number of events to hold in queue as candidates to be sent.
		/// If the queue is at its maximum capacity then the agent discards the new events
		/// until the queue has free space.
		/// <list type="bullet">
		/// 	<item>
		/// 		<description>
		/// 			Positive number - The maximal number of of events to send in a batch.
		/// 				If <c>MaxQueueEventCount</c> is less than <seealso cref="MaxBatchEventCount" /> then
		/// <seealso cref="MaxBatchEventCount" /> is used as <c>MaxQueueEventCount</c>.
		/// 		</description>
		/// 	</item>
		/// 	<item>
		/// 		<description>
		/// 			0  and negative - Invalid and the default value is used instead.
		/// 		</description>
		/// 	</item>
		/// </list>
		/// Default value: <seealso cref="ConfigConsts.DefaultValues.MaxQueueEventCount" />
		/// </summary>
		int MaxQueueEventCount { get; }

		double MetricsIntervalInMilliseconds { get; }

		/// <summary>
		/// Whether the agent is recording.
		/// When set to <c>true</c>. the agent instruments and capture requests, tracks errors, and
		/// collects and sends metrics.
		/// When set to <c>false</c>, the agent does not collect data or communicate with the APM server, except to
		/// fetch central configuration.
		/// Recording can be changed during the lifetime of the application.
		/// </summary>
		/// <remarks>
		/// As this is a reversible switch, agent threads are not terminated when inactivated, but they will be mostly
		/// idle in this state, so the overhead should be negligible.
		/// </remarks>
		bool Recording { get; }

		/// <summary>
		/// Sometimes it is necessary to sanitize the data sent to Elastic APM, e.g. remove sensitive data.
		/// Configure a list of wildcard patterns of field names which should be sanitized.
		/// These apply for example to HTTP headers and application/x-www-form-urlencoded data.
		/// </summary>
		IReadOnlyList<WildcardMatcher> SanitizeFieldNames { get; }

		/// <summary>
		/// A secret token to ensure that only your agents can send data to your APM server.
		/// Both agents and APM server have to be configured with the same secret token.
		/// </summary>
		string SecretToken { get; }

		/// <summary>
		/// The path to the PEM-encoded certificate used by APM server. This can be used when using a certificate
		/// signed by a Certificate Authority (CA) that is not in the trust store, such as a self-signed certificate,
		/// to perform validation through certificate pinning.
		/// </summary>
		string ServerCert { get; }

		/// <summary>
		/// The maximum amount of time a connection to APM server is reused before it is replaced with a new one.
		/// Replacing connections periodically makes the agent re-resolve the DNS name of APM server and rebalance
		/// across the instances behind a load balancer, which would otherwise not happen for as long as a connection stays open.
		/// </summary>
		TimeSpan ServerConnectionLifetime { get; }

		/// <summary>
		/// The URL for APM server.
		/// </summary>
		Uri ServerUrl { get; }

		/// <summary>
		/// The URLs for APM server.
		/// </summary>
		[Obsolete("Use ServerUrl")]
		IReadOnlyList<Uri> ServerUrls { get; }

		/// <summary>
		/// If set to true, Agent will use windows default credentials that the service running the agent has to send requests if it is needed for proxy.
		/// </summary>
		bool UseWindowsCredentials { get; }

		/// <summary>
		/// The name of service instrumented by the APM agent. This is used to group all the errors and transactions
		/// of the service together, and is the primary filter in the Elastic APM user interface.
		/// </summary>
		string ServiceName { get; }

		/// <summary>
		/// A name used to differentiate between nodes in a service. If not set, data aggregations will be done
		/// based on a container ID (where valid) or on the reported hostname (automatically discovered).
		/// </summary>
		string ServiceNodeName { get; }

		/// <summary>
		/// The version of the service.
		/// If deployments are not versioned, it is recommended to set this to the commit identifier of the deployed revision,
		/// e.g. the output of <code>git rev-parse HEAD</code>.
		/// </summary>
		string ServiceVersion { get; }

		/// <summary>
		/// Setting this option to true will enable span compression feature.
		/// Span compression reduces the collection, processing, and storage overhead, and removes clutter from the UI.
		/// The tradeoff is that some information such as DB statements of all the compressed spans will not be collected.
		/// </summary>
		bool SpanCompressionEnabled { get; }

		/// <summary>
		/// Consecutive spans that are exact match and that are under this threshold will be compressed into a single composite
		/// span.
		/// This option does not apply to composite spans. This reduces the collection, processing, and storage overhead, and
		/// removes clutter
		/// from the UI.
		/// The tradeoff is that the DB statements of all the compressed spans will not be collected.
		/// </summary>
		double SpanCompressionExactMatchMaxDuration { get; }

		/// <summary>
		/// Consecutive spans to the same destination that are under this threshold will be compressed into a single composite
		/// span.
		/// This option does not apply to composite spans.
		/// This reduces the collection, processing, and storage overhead, and removes clutter from the UI. The tradeoff is that
		/// the DB statements of
		/// all the compressed spans will not be collected.
		/// </summary>
		double SpanCompressionSameKindMaxDuration { get; }

		/// <summary>
		/// The agent limits stack trace collection to spans with durations equal or longer than the given value
		/// negative value: Disables stack trace collection for spans completely
		/// 0: stacktrace will be collected for all spans
		/// positive value n: stacktrace will be captured for spans with a duration equal or longer than n ms.
		/// </summary>
		double SpanStackTraceMinDurationInMilliseconds { get; }

		/// <summary>
		/// The agent limits stack trace collection to spans with durations equal or longer than the given value
		/// 0: Disables stack trace collection for spans completely
		/// negative value: stacktrace will be collected for all spans
		/// positive value n: stacktrace will be captured for spans with a duration equal or longer than n ms.
		/// </summary>
		[Obsolete("Use SpanStackTraceMinDurationInMilliseconds")]
		double SpanFramesMinDurationInMilliseconds { get; }

		/// <summary>
		/// The number of stack frames the agent collects.
		/// 0: no stacktrace is collected - This also applies to spans no matter what is the value of
		/// SpanFramesMinDurationInMilliseconds.
		/// negative: all frames must be collected
		/// positive number n: top n frames must be collected
		/// </summary>
		int StackTraceLimit { get; }

		/// <summary>
		/// By setting this to <code>true</code> the agent will ignore the sampled part of the W3C TraceContext traceparent header
		/// when it's false and when the upstream transaction is not coming from an Elastic APM agent.
		/// In practice this means that in case a caller service calls another service where this value is <code>true</code>,
		/// the agent will ignore the sampling decision of the upstream service, and it will make a new sampling decision.
		/// This can be useful when a caller service always sets the sampled flag to false and the agent would have no chance to
		/// create any sampled transaction.
		/// </summary>
		[Obsolete("Use TraceContinuationStrategy")]
		bool TraceContextIgnoreSampledFalse { get; }

		/// <summary>
		/// The traceparent header of requests that are traced with our agents might have been added by a 3rd party component.
		/// This situation becomes more and more common as the w3c trace context gets adopted. In such cases we can end up with
		/// traces where part of the trace is outside of our system.
		/// In order to handle this properly, the agent SHOULD offer several trace continuation strategies.
		/// The agent SHOULD offer a configuration called trace_continuation_strategy with the following values and behavior:
		///  - continue: The agent takes the traceparent header as it is and applies it to the new transaction.
		///  - restart: The agent always creates a new trace with a new trace id. In this case the agent MUST create a span link in
		/// the new transaction pointing to the original traceparent.
		///  - restart_external: The agent first checks the tracestate header. If the header contains the es vendor flag, it's
		/// treated as internal, otherwise (including the case when the tracestate header is not present) it's treated as external.
		/// In case of external calls the agent MUST create a new trace with a new trace id and MUST create a link in the new
		/// transaction pointing to the original trace.
		/// </summary>
		string TraceContinuationStrategy { get; }

		/// <summary>
		/// A list of patterns to match HTTP requests to ignore. An incoming HTTP request whose request line matches any of the
		/// patterns will not be reported as a transaction.
		/// </summary>
		IReadOnlyList<WildcardMatcher> TransactionIgnoreUrls { get; }

		/// <summary>
		/// A list of patterns to be used to group incoming HTTP server transactions by matching names contain dynamic parts
		/// to a more suitable route name.
		/// </summary>
		/// <remarks>
		/// This setting can be particularly useful in scenarios where the APM agent is unable to determine a suitable
		/// transaction name for a request. For example, in ASP.NET Core, we can leverage the routing information to
		/// provide sensible transaction names and avoid high-cardinality. In other frameworks, such as WCF, there is no
		/// such suitable available. In that case, the APM agent will use the request path in the transaction name, which
		/// can lead to a high-cardinality problem. By using this setting, you can group similar transactions together.
		/// <para>
		///	For example, the pattern '<c>GET /user/*/cart</c>' would consolidate transactions, such as `GET /users/42/cart` and
		///	'GET /users/73/cart' into a single transaction name 'GET /users/*/cart', hence reducing the transaction
		///	name cardinality."
		/// </para>
		/// </remarks>
		IReadOnlyCollection<WildcardMatcher> TransactionNameGroups { get; }

		/// <summary>
		/// The number of spans that are recorded per transaction.
		/// <list type="bullet">
		/// 	<item>
		/// 		<description>
		/// 			0: no spans will be collected.
		/// 		</description>
		/// 	</item>
		/// 	<item>
		/// 		<description>
		/// 			-1: all spans will be collected.
		/// 		</description>
		/// 	</item>
		/// </list>
		/// </summary>
		int TransactionMaxSpans { get; }

		/// <summary>
		/// The sample rate for transactions.
		/// By default, the agent will sample every transaction (e.g. a request to your service). To reduce overhead and storage
		/// requirements,
		/// the sample rate can be set to a value between 0.0 and 1.0. The agent still records the overall time and result for
		/// unsampled
		/// transactions, but no context information, labels, or spans are recorded.
		/// </summary>
		double TransactionSampleRate { get; }

		/// <summary>
		/// If <c>true</c>, for all outgoing HTTP requests the agent stores the traceparent in a "elastic-apm-traceparent" header
		/// name.
		/// Otherwise, it'll use the official w3c "traceparent" header name.
		/// </summary>
		bool UseElasticTraceparentHeader { get; }

		/// <summary>
		/// If <c>true</c>, the default, the agent will use the path of the incoming HTTP request as the transaction name in situations
		/// when a more accurate route name cannot be determined from route data or request headers.
		/// </summary>
		bool UsePathAsTransactionName { get; }

		/// <summary>
		/// The agent verifies the server's certificate if an HTTPS connection to the APM server is used.
		/// Verification can be disabled by setting to <c>false</c>.
		/// </summary>
		bool VerifyServerCert { get; }

		/// <summary>
		/// The URL of the proxy server used by the agent to communicate with the APM server.
		/// </summary>
		Uri ProxyUrl { get; }

		/// <summary>
		/// The user name used by the agent to authenticate with the proxy server.
		/// </summary>
		string ProxyUserName { get; }

		/// <summary>
		/// The password used by the agent to authenticate with the proxy server.
		/// </summary>
		string ProxyPassword { get; }
	}
}
