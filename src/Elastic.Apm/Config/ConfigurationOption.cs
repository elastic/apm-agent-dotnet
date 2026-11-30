// Licensed to Elasticsearch B.V under
// one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Collections.Generic;
using Elastic.Apm.BackendComm.CentralConfig;
using static Elastic.Apm.Config.ConfigurationOption;

namespace Elastic.Apm.Config
{
	public enum ConfigurationOption
	{
		/// <inheritdoc cref="IConfigurationReader.ApiKey"/>
		ApiKey,
		/// <inheritdoc cref="IConfigurationReader.ApplicationNamespaces"/>
		ApplicationNamespaces,
		/// <inheritdoc cref="IConfigurationReader.BaggageToAttach"/>
		BaggageToAttach,
		/// <inheritdoc cref="IConfigurationReader.CaptureBody"/>
		CaptureBody,
		/// <inheritdoc cref="IConfigurationReader.CaptureBodyContentTypes"/>
		CaptureBodyContentTypes,
		/// <inheritdoc cref="IConfigurationReader.CaptureHeaders"/>
		CaptureHeaders,
		/// <inheritdoc cref="IConfigurationReader.CentralConfig"/>
		CentralConfig,
		/// <inheritdoc cref="IConfigurationReader.CloudProvider"/>
		CloudProvider,
		/// <inheritdoc cref="IConfigurationReader.CompressRequestBody"/>
		CompressRequestBody,
		/// <inheritdoc cref="IConfigurationReader.DisableMetrics"/>
		DisableMetrics,
		/// <inheritdoc cref="IConfigurationReader.Enabled"/>
		Enabled,
		/// <inheritdoc cref="IConfigurationReader.OpenTelemetryBridgeEnabled"/>
		OpenTelemetryBridgeEnabled,
		/// <inheritdoc cref="IConfigurationReader.OpenTelemetryBridgeAllowedActivitySources"/>
		OpenTelemetryBridgeAllowedActivitySources,
		/// <inheritdoc cref="IConfigurationReader.OpenTelemetryBridgeDeniedActivitySources"/>
		OpenTelemetryBridgeDeniedActivitySources,
		/// <inheritdoc cref="IConfigurationReader.OpenTelemetryBridgeExperimentalSourcesEnabled"/>
		OpenTelemetryBridgeExperimentalSourcesEnabled,
		/// <inheritdoc cref="IConfigurationReader.Environment"/>
		Environment,
		/// <inheritdoc cref="IConfigurationReader.ExcludedNamespaces"/>
		ExcludedNamespaces,
		/// <inheritdoc cref="IConfigurationReader.ExitSpanMinDuration"/>
		ExitSpanMinDuration,
		/// <inheritdoc cref="IConfigurationReader.FlushInterval"/>
		FlushInterval,
		/// <inheritdoc cref="IConfigurationReader.GlobalLabels"/>
		GlobalLabels,
		/// <inheritdoc cref="IConfigurationReader.HostName"/>
		HostName,
		/// <inheritdoc cref="IConfigurationReader.IgnoreMessageQueues"/>
		IgnoreMessageQueues,
		/// <inheritdoc cref="IConfigurationReader.LogLevel"/>
		LogLevel,
		/// <inheritdoc cref="IConfigurationReader.MaxBatchEventCount"/>
		MaxBatchEventCount,
		/// <inheritdoc cref="IConfigurationReader.MaxQueueEventCount"/>
		MaxQueueEventCount,
		/// <inheritdoc cref="IConfigurationReader.MetricsIntervalInMilliseconds"/>
		MetricsInterval,
		/// <inheritdoc cref="IConfigurationReader.Recording"/>
		Recording,
		/// <inheritdoc cref="IConfigurationReader.SanitizeFieldNames"/>
		SanitizeFieldNames,
		/// <inheritdoc cref="IConfigurationReader.SecretToken"/>
		SecretToken,
		/// <inheritdoc cref="IConfigurationReader.ServerCert"/>
		ServerCert,
		/// <inheritdoc cref="IConfigurationReader.ServerConnectionLifetime"/>
		ServerConnectionLifetime,
		/// <inheritdoc cref="IConfigurationReader.ServerUrl"/>
		ServerUrl,
		/// <inheritdoc cref="IConfigurationReader.UseWindowsCredentials"/>
		UseWindowsCredentials,
		/// <inheritdoc cref="IConfigurationReader.ServiceName"/>
		ServiceName,
		/// <inheritdoc cref="IConfigurationReader.ServiceNodeName"/>
		ServiceNodeName,
		/// <inheritdoc cref="IConfigurationReader.ServiceVersion"/>
		ServiceVersion,
		/// <inheritdoc cref="IConfigurationReader.SpanCompressionEnabled"/>
		SpanCompressionEnabled,
		/// <inheritdoc cref="IConfigurationReader.SpanCompressionExactMatchMaxDuration"/>
		SpanCompressionExactMatchMaxDuration,
		/// <inheritdoc cref="IConfigurationReader.SpanCompressionSameKindMaxDuration"/>
		SpanCompressionSameKindMaxDuration,
		/// <inheritdoc cref="IConfigurationReader.SpanStackTraceMinDurationInMilliseconds"/>
		SpanStackTraceMinDuration,
		/// <inheritdoc cref="IConfigurationReader.StackTraceLimit"/>
		StackTraceLimit,
		/// <inheritdoc cref="IConfigurationReader.TraceContinuationStrategy"/>
		TraceContinuationStrategy,
		/// <inheritdoc cref="IConfigurationReader.TransactionIgnoreUrls"/>
		TransactionIgnoreUrls,
		/// <inheritdoc cref="IConfigurationReader.TransactionMaxSpans"/>
		TransactionMaxSpans,
		/// <inheritdoc cref="IConfigurationReader.TransactionNameGroups"/>
		TransactionNameGroups,
		/// <inheritdoc cref="IConfigurationReader.TransactionSampleRate"/>
		TransactionSampleRate,
		/// <inheritdoc cref="IConfigurationReader.UseElasticTraceparentHeader"/>
		UseElasticTraceparentHeader,
		/// <inheritdoc cref="IConfigurationReader.UsePathAsTransactionName"/>
		UsePathAsTransactionName,
		/// <inheritdoc cref="IConfigurationReader.VerifyServerCert"/>
		VerifyServerCert,
		/// <inheritdoc cref="IConfigurationReader.ServerUrls"/>
		ServerUrls,
		/// <summary>
		/// The proxy URL for the APM server.
		/// </summary>
		ProxyUrl,
		/// <summary>
		/// The proxy user name for the APM server.
		/// </summary>
		ProxyUserName,
		/// <summary>
		/// The proxy password for the APM server.
		/// </summary>
		ProxyPassword,
		/// <inheritdoc cref="IConfigurationReader.SpanFramesMinDurationInMilliseconds"/>
		SpanFramesMinDuration,
		/// <inheritdoc cref="IConfigurationReader.TraceContextIgnoreSampledFalse"/>
		TraceContextIgnoreSampledFalse,
		//TODO this feature would work better if it allows a custom IConfigurationKeyValueProvider
		/// <summary>
		/// Allows users to provide a different IConfigurationReader on .NET full framework in case lookups should not go to AppSettings
		/// </summary>
		FullFrameworkConfigurationReaderType,
	}

	public enum ConfigurationType { Environment, Application, CentralConfig, Default }

	internal static class ConfigurationOptionExtensions
	{
		internal const string EnvPrefix = "ELASTIC_APM_";
		internal const string KeyPrefix = "ElasticApm:";

		private static readonly IReadOnlyCollection<ConfigurationOption> All =
			(ConfigurationOption[])Enum.GetValues(typeof(ConfigurationOption));

		public static IReadOnlyCollection<ConfigurationOption> AllOptions() => All;

		public static string ToNormalizedName(this ConfigurationOption option) =>
			option.ToEnvironmentVariable().Substring(EnvPrefix.Length).ToLower();

		public static string ToConfigurationName(this ConfigurationOption option, ConfigurationType type) =>
			type switch
			{
				ConfigurationType.Environment => option.ToEnvironmentVariable(),
				ConfigurationType.Application => option.ToConfigKey(),
				ConfigurationType.Default => option.ToNormalizedName(),
				ConfigurationType.CentralConfig =>
					option.ToDynamicConfigurationOption()?.ToJsonKey() ?? $"{option.ToNormalizedName()}_NOT_DYNAMIC",
				_ => throw new System.ArgumentOutOfRangeException(nameof(type), type, null)
			};

		public static string ToEnvironmentVariable(this ConfigurationOption option) =>
			option switch
			{
				ApiKey => EnvPrefix + "API_KEY",
				ApplicationNamespaces => EnvPrefix + "APPLICATION_NAMESPACES",
				BaggageToAttach => EnvPrefix + "BAGGAGE_TO_ATTACH",
				CaptureBody => EnvPrefix + "CAPTURE_BODY",
				CaptureBodyContentTypes => EnvPrefix + "CAPTURE_BODY_CONTENT_TYPES",
				CaptureHeaders => EnvPrefix + "CAPTURE_HEADERS",
				CentralConfig => EnvPrefix + "CENTRAL_CONFIG",
				CloudProvider => EnvPrefix + "CLOUD_PROVIDER",
				CompressRequestBody => EnvPrefix + "COMPRESS_REQUEST_BODY",
				DisableMetrics => EnvPrefix + "DISABLE_METRICS",
				Enabled => EnvPrefix + "ENABLED",
				OpenTelemetryBridgeEnabled => EnvPrefix + "OPENTELEMETRY_BRIDGE_ENABLED",
				OpenTelemetryBridgeAllowedActivitySources => EnvPrefix + "OPENTELEMETRY_BRIDGE_ALLOWED_ACTIVITY_SOURCES",
				OpenTelemetryBridgeDeniedActivitySources => EnvPrefix + "OPENTELEMETRY_BRIDGE_DENIED_ACTIVITY_SOURCES",
				OpenTelemetryBridgeExperimentalSourcesEnabled => EnvPrefix + "OPENTELEMETRY_BRIDGE_EXPERIMENTAL_SOURCES_ENABLED",
				ConfigurationOption.Environment => EnvPrefix + "ENVIRONMENT",
				ExcludedNamespaces => EnvPrefix + "EXCLUDED_NAMESPACES",
				ExitSpanMinDuration => EnvPrefix + "EXIT_SPAN_MIN_DURATION",
				FlushInterval => EnvPrefix + "FLUSH_INTERVAL",
				GlobalLabels => EnvPrefix + "GLOBAL_LABELS",
				HostName => EnvPrefix + "HOSTNAME",
				IgnoreMessageQueues => EnvPrefix + "IGNORE_MESSAGE_QUEUES",
				LogLevel => EnvPrefix + "LOG_LEVEL",
				MaxBatchEventCount => EnvPrefix + "MAX_BATCH_EVENT_COUNT",
				MaxQueueEventCount => EnvPrefix + "MAX_QUEUE_EVENT_COUNT",
				MetricsInterval => EnvPrefix + "METRICS_INTERVAL",
				Recording => EnvPrefix + "RECORDING",
				SanitizeFieldNames => EnvPrefix + "SANITIZE_FIELD_NAMES",
				SecretToken => EnvPrefix + "SECRET_TOKEN",
				ServerCert => EnvPrefix + "SERVER_CERT",
				ServerConnectionLifetime => EnvPrefix + "SERVER_CONNECTION_LIFETIME",
				ServerUrl => EnvPrefix + "SERVER_URL",
				ServerUrls => EnvPrefix + "SERVER_URLS",
				UseWindowsCredentials => EnvPrefix + "USE_WINDOWS_CREDENTIALS",
				ServiceName => EnvPrefix + "SERVICE_NAME",
				ServiceNodeName => EnvPrefix + "SERVICE_NODE_NAME",
				ServiceVersion => EnvPrefix + "SERVICE_VERSION",
				SpanCompressionEnabled => EnvPrefix + "SPAN_COMPRESSION_ENABLED",
				SpanCompressionExactMatchMaxDuration => EnvPrefix + "SPAN_COMPRESSION_EXACT_MATCH_MAX_DURATION",
				SpanCompressionSameKindMaxDuration => EnvPrefix + "SPAN_COMPRESSION_SAME_KIND_MAX_DURATION",
				SpanStackTraceMinDuration => EnvPrefix + "SPAN_STACK_TRACE_MIN_DURATION",
				SpanFramesMinDuration => EnvPrefix + "SPAN_FRAMES_MIN_DURATION",
				StackTraceLimit => EnvPrefix + "STACK_TRACE_LIMIT",
				TraceContextIgnoreSampledFalse => EnvPrefix + "TRACE_CONTEXT_IGNORE_SAMPLED_FALSE",
				TraceContinuationStrategy => EnvPrefix + "TRACE_CONTINUATION_STRATEGY",
				TransactionIgnoreUrls => EnvPrefix + "TRANSACTION_IGNORE_URLS",
				TransactionMaxSpans => EnvPrefix + "TRANSACTION_MAX_SPANS",
				TransactionNameGroups => EnvPrefix + "TRANSACTION_NAME_GROUPS",
				TransactionSampleRate => EnvPrefix + "TRANSACTION_SAMPLE_RATE",
				UseElasticTraceparentHeader => EnvPrefix + "USE_ELASTIC_TRACEPARENT_HEADER",
				UsePathAsTransactionName => EnvPrefix + "USE_PATH_AS_TRANSACTION_NAME",
				VerifyServerCert => EnvPrefix + "VERIFY_SERVER_CERT",
				FullFrameworkConfigurationReaderType => EnvPrefix + "FULL_FRAMEWORK_CONFIGURATION_READER_TYPE",
				ProxyUrl => EnvPrefix + "PROXY_URL",
				ProxyUserName => EnvPrefix + "PROXY_USERNAME",
				ProxyPassword => EnvPrefix + "PROXY_PASSWORD",
				_ => throw new ArgumentOutOfRangeException(nameof(option), option, null)
			};

		public static string ToConfigKey(this ConfigurationOption option) =>
			option switch
			{
				ApiKey => KeyPrefix + nameof(ApiKey),
				ApplicationNamespaces => KeyPrefix + nameof(ApplicationNamespaces),
				BaggageToAttach => KeyPrefix + nameof(BaggageToAttach),
				CaptureBody => KeyPrefix + nameof(CaptureBody),
				CaptureBodyContentTypes => KeyPrefix + nameof(CaptureBodyContentTypes),
				CaptureHeaders => KeyPrefix + nameof(CaptureHeaders),
				CentralConfig => KeyPrefix + nameof(CentralConfig),
				CloudProvider => KeyPrefix + nameof(CloudProvider),
				CompressRequestBody => KeyPrefix + nameof(CompressRequestBody),
				DisableMetrics => KeyPrefix + nameof(DisableMetrics),
				Enabled => KeyPrefix + nameof(Enabled),
				OpenTelemetryBridgeEnabled => KeyPrefix + nameof(OpenTelemetryBridgeEnabled),
				OpenTelemetryBridgeAllowedActivitySources => KeyPrefix + nameof(OpenTelemetryBridgeAllowedActivitySources),
				OpenTelemetryBridgeDeniedActivitySources => KeyPrefix + nameof(OpenTelemetryBridgeDeniedActivitySources),
				OpenTelemetryBridgeExperimentalSourcesEnabled => KeyPrefix + nameof(OpenTelemetryBridgeExperimentalSourcesEnabled),
				ConfigurationOption.Environment => KeyPrefix + nameof(ConfigurationOption.Environment),
				ExcludedNamespaces => KeyPrefix + nameof(ExcludedNamespaces),
				ExitSpanMinDuration => KeyPrefix + nameof(ExitSpanMinDuration),
				FlushInterval => KeyPrefix + nameof(FlushInterval),
				GlobalLabels => KeyPrefix + nameof(GlobalLabels),
				HostName => KeyPrefix + nameof(HostName),
				IgnoreMessageQueues => KeyPrefix + nameof(IgnoreMessageQueues),
				LogLevel => KeyPrefix + nameof(ConfigurationOption.LogLevel),
				MaxBatchEventCount => KeyPrefix + nameof(MaxBatchEventCount),
				MaxQueueEventCount => KeyPrefix + nameof(MaxQueueEventCount),
				MetricsInterval => KeyPrefix + nameof(MetricsInterval),
				Recording => KeyPrefix + nameof(Recording),
				SanitizeFieldNames => KeyPrefix + nameof(SanitizeFieldNames),
				SecretToken => KeyPrefix + nameof(SecretToken),
				ServerCert => KeyPrefix + nameof(ServerCert),
				ServerConnectionLifetime => KeyPrefix + nameof(ServerConnectionLifetime),
				ServerUrl => KeyPrefix + nameof(ServerUrl),
				UseWindowsCredentials => KeyPrefix + nameof(UseWindowsCredentials),
				ServiceName => KeyPrefix + nameof(ServiceName),
				ServiceNodeName => KeyPrefix + nameof(ServiceNodeName),
				ServiceVersion => KeyPrefix + nameof(ServiceVersion),
				SpanCompressionEnabled => KeyPrefix + nameof(SpanCompressionEnabled),
				SpanCompressionExactMatchMaxDuration => KeyPrefix + nameof(SpanCompressionExactMatchMaxDuration),
				SpanCompressionSameKindMaxDuration => KeyPrefix + nameof(SpanCompressionSameKindMaxDuration),
				SpanStackTraceMinDuration => KeyPrefix + nameof(SpanStackTraceMinDuration),
				StackTraceLimit => KeyPrefix + nameof(StackTraceLimit),
				TraceContinuationStrategy => KeyPrefix + nameof(TraceContinuationStrategy),
				TransactionIgnoreUrls => KeyPrefix + nameof(TransactionIgnoreUrls),
				TransactionMaxSpans => KeyPrefix + nameof(TransactionMaxSpans),
				TransactionNameGroups => KeyPrefix + nameof(TransactionNameGroups),
				TransactionSampleRate => KeyPrefix + nameof(TransactionSampleRate),
				UseElasticTraceparentHeader => KeyPrefix + nameof(UseElasticTraceparentHeader),
				UsePathAsTransactionName => KeyPrefix + nameof(UsePathAsTransactionName),
				VerifyServerCert => KeyPrefix + nameof(VerifyServerCert),
				ServerUrls => KeyPrefix + nameof(ServerUrls),
				SpanFramesMinDuration => KeyPrefix + nameof(SpanFramesMinDuration),
				TraceContextIgnoreSampledFalse => KeyPrefix + nameof(TraceContextIgnoreSampledFalse),
				FullFrameworkConfigurationReaderType => KeyPrefix + nameof(FullFrameworkConfigurationReaderType),
				ProxyUrl => KeyPrefix + nameof(ProxyUrl),
				ProxyUserName => KeyPrefix + nameof(ProxyUserName),
				ProxyPassword => KeyPrefix + nameof(ProxyPassword),
				_ => throw new ArgumentOutOfRangeException(nameof(option), option, null)
			};
	}
}
