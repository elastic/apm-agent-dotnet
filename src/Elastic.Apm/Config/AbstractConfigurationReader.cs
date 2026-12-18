// Licensed to Elasticsearch B.V under
// one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Elastic.Apm.Helpers;
using Elastic.Apm.Logging;
using static Elastic.Apm.Config.ConfigConsts;
using static Elastic.Apm.Config.ConfigurationOption;
using LogLevel = Elastic.Apm.Logging.LogLevel;

namespace Elastic.Apm.Config
{
	public abstract class AbstractConfigurationReader
	{
		private static readonly IReadOnlyList<WildcardMatcher> DefaultBaggageToAttach =
			new List<WildcardMatcher> { WildcardMatcher.ValueOf(DefaultValues.BaggageToAttach) }.AsReadOnly();

		// DefaultValues.TransactionNameGroups is exposed as IReadOnlyCollection, so it needs a list typed copy here.
		private static readonly IReadOnlyList<WildcardMatcher> DefaultTransactionNameGroups =
			new List<WildcardMatcher>(DefaultValues.TransactionNameGroups).AsReadOnly();

		private readonly IApmLogger _logger;
		private readonly ConfigurationDefaults _defaults;

		protected AbstractConfigurationReader(IApmLogger logger, string dbgDerivedClassName) : this(logger,
			new ConfigurationDefaults { DebugName = dbgDerivedClassName })
		{ }

		internal AbstractConfigurationReader(IApmLogger logger, ConfigurationDefaults defaults)
		{
			_logger = logger?.Scoped($"{nameof(AbstractConfigurationReader)} ({defaults?.DebugName})");
			_defaults = defaults;
		}

		protected bool ParseUseElasticTraceparentHeader(ConfigurationKeyValue kv) =>
			ParseBoolOption(kv, DefaultValues.UseElasticTraceparentHeader, "UseElasticTraceparentHeader");

		protected internal static bool TryParseLogLevel(string value, out LogLevel level)
		{
			level = default;
			if (string.IsNullOrEmpty(value))
				return false;

			var retLevel = DefaultLogLevel();
			if (!retLevel.HasValue)
				return false;

			level = retLevel.Value;
			return true;

			LogLevel? DefaultLogLevel()
			{
				switch (value.ToLowerInvariant())
				{
					case "trace":
						return LogLevel.Trace;
					case "debug":
						return LogLevel.Debug;
					case "information":
					case "info":
						return LogLevel.Information;
					case "warning":
						return LogLevel.Warning;
					case "error":
						return LogLevel.Error;
					case "critical":
						return LogLevel.Critical;
					case "off":
					case "none":
						return LogLevel.None;
					default:
						return null;
				}
			}
		}

		protected IReadOnlyList<WildcardMatcher> ParseSanitizeFieldNames(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultValues.SanitizeFieldNames, "SanitizeFieldNames", blankIsDefault: false);

		protected IReadOnlyList<WildcardMatcher> ParseBaggageToAttach(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultBaggageToAttach, "BaggageToAttach", blankIsDefault: false);

		protected IReadOnlyList<WildcardMatcher> ParseDisableMetrics(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultValues.DisableMetrics, "DisableMetrics", blankIsDefault: false);

		protected double ParseExitSpanMinDuration(ConfigurationKeyValue kv)
		{
			string value;
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				value = DefaultValues.ExitSpanMinDuration;
			else
				value = kv.Value;

			double valueInMilliseconds;
			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.Ms))
				{
					_logger?.Error()
						?.Log("Failed to parse provided ParseExitSpanMinDuration `{ProvidedExitSpanMinDuration}' - " +
							"using default: {ExitSpanMinDuration}",
							value,
							DefaultValues.ExitSpanMinDuration);
					return DefaultValues.ExitSpanMinDurationInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e,
						nameof(ArgumentException) + " thrown from ParseExitSpanMinDuration which means a programming bug - " +
						"using default: {ParseExitSpanMinDuration}",
						DefaultValues.ExitSpanMinDuration);
				return DefaultValues.ExitSpanMinDurationInMilliseconds;
			}

			return valueInMilliseconds;
		}

		protected IReadOnlyList<WildcardMatcher> ParseIgnoreMessageQueues(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultValues.IgnoreMessageQueues, "IgnoreMessageQueues", blankIsDefault: true);

		protected string ParseSecretToken(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return null;

			return kv.Value;
		}

		protected string ParseServerCert(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return null;

			return kv.Value;
		}

		protected string ParseApiKey(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return null;

			return kv.Value;
		}

		protected bool ParseEnabled(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return true;

			if (bool.TryParse(kv.Value, out var isEnabledParsed))
				return isEnabledParsed;

			_logger?.Warning()?.Log("Failed parsing value for 'Enabled' setting to 'bool'. Received value: {receivedValue}", kv.Value);
			return true;
		}

		protected bool ParseOpenTelemetryBridgeEnabled(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return DefaultValues.OpenTelemetryBridgeEnabled;

			if (bool.TryParse(kv.Value, out var isOTelEnabled))
				return isOTelEnabled;

			_logger?.Warning()
				?.Log(
					"Failed parsing value for 'OpenTelemetryBridgeEnabled' setting to 'bool'. Received value: {receivedValue}",
					kv.Value);
			return DefaultValues.OpenTelemetryBridgeEnabled;
		}

		protected bool ParseOpenTelemetryBridgeExperimentalSourcesEnabled(ConfigurationKeyValue kv) =>
			ParseBoolOption(kv, DefaultValues.OpenTelemetryBridgeExperimentalSourcesEnabled, "OpenTelemetryBridgeExperimentalSourcesEnabled");

		protected IReadOnlyList<WildcardMatcher> ParseOpenTelemetryBridgeAllowedActivitySources(ConfigurationKeyValue kv) =>
			ParseWildcardMatchers(kv?.Value, DefaultValues.OpenTelemetryBridgeAllowedActivitySources,
				"OpenTelemetryBridgeAllowedActivitySources", blankIsDefault: true);

		protected IReadOnlyList<WildcardMatcher> ParseOpenTelemetryBridgeDeniedActivitySources(ConfigurationKeyValue kv) =>
			ParseWildcardMatchers(kv?.Value, DefaultValues.OpenTelemetryBridgeDeniedActivitySources,
				"OpenTelemetryBridgeDeniedActivitySources", blankIsDefault: true);

		/// <summary>
		/// Parses a comma separated list of wildcard patterns.
		/// </summary>
		/// <param name="value">The configured value, or <c>null</c> when the option is not set.</param>
		/// <param name="defaultValue">Returned when the value is absent, or cannot be parsed.</param>
		/// <param name="optionName">The name of the option, used for logging.</param>
		/// <param name="blankIsDefault">
		/// When <c>true</c>, a blank value, or one holding only separators such as ", ,", falls back to
		/// <paramref name="defaultValue" />, so that a stray empty setting cannot silently reduce an allow list to
		/// nothing. When <c>false</c>, such a value yields an empty list, which is the established meaning of
		/// explicitly emptying an older list option.
		/// </param>
		private IReadOnlyList<WildcardMatcher> ParseWildcardMatchers(string value, IReadOnlyList<WildcardMatcher> defaultValue,
			string optionName, bool blankIsDefault
		)
		{
			if (value is null || (blankIsDefault && string.IsNullOrWhiteSpace(value)))
				return defaultValue;

			try
			{
				_logger?.Trace()?.Log("Try parsing {OptionName}, values: {OptionValues}", optionName, value);

				var matchers = new List<WildcardMatcher>();
				foreach (var item in value.Split(','))
				{
					var trimmed = item.Trim();
					if (trimmed.Length > 0)
						matchers.Add(WildcardMatcher.ValueOf(trimmed));
				}

				return blankIsDefault && matchers.Count == 0 ? defaultValue : matchers;
			}
			catch (Exception e)
			{
				_logger?.Error()
					?.LogException(e, "Failed parsing {OptionName}, values in the config: {OptionValues}", optionName, value);
				return defaultValue;
			}
		}

		protected bool ParseRecording(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return true;

			if (bool.TryParse(kv.Value, out var isRecording))
				return isRecording;

			_logger?.Warning()?.Log("Failed parsing value for 'Recording' setting to 'bool'. Received value: {receivedValue}", kv.Value);
			return true;
		}

		protected string ParseTraceContinuationStrategy(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return DefaultValues.TraceContinuationStrategy;

			// ReSharper disable once InvertIf
			if (!SupportedValues.TraceContinuationStrategySupportedValues.Contains(kv.Value.ToLowerInvariant()))
			{
				_logger?.Error()
					?.Log(
						"The TraceContinuationStrategy value that was provided ('{EnteredValue}') in the configuration is not allowed. "
						+ "The default TraceContinuationStrategy (`continue`) will be used."
						+
						"The supported values are : ",
						kv.Value.ToLowerInvariant(), string.Join(", ", SupportedValues.TraceContinuationStrategySupportedValues));
				return DefaultValues.TraceContinuationStrategy;
			}

			return kv.Value.ToLowerInvariant();
		}

		protected bool ParseTraceContextIgnoreSampledFalse(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return DefaultValues.TraceContextIgnoreSampledFalse;

			// ReSharper disable once SimplifyConditionalTernaryExpression
			return bool.TryParse(kv.Value, out var value) ? value : DefaultValues.TraceContextIgnoreSampledFalse;
		}

		protected bool ParseUseWindowsCredentials(ConfigurationKeyValue kv) =>
			ParseBoolOption(kv, DefaultValues.CaptureHeaders, "UseWindowsCredentials");

		protected bool ParseVerifyServerCert(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return DefaultValues.VerifyServerCert;

			// ReSharper disable once SimplifyConditionalTernaryExpression
			return bool.TryParse(kv.Value, out var value) ? value : DefaultValues.VerifyServerCert;
		}

		protected bool ParseCaptureHeaders(ConfigurationKeyValue kv) => ParseBoolOption(kv, DefaultValues.CaptureHeaders, "CaptureHeaders");

		protected bool ParseCompressRequestBody(ConfigurationKeyValue kv) =>
			ParseBoolOption(kv, DefaultValues.CompressRequestBody, "CompressRequestBody");

		protected LogLevel ParseLogLevel(ConfigurationKeyValue kv)
		{
			if (TryParseLogLevel(kv?.Value, out var level))
				return level;

			if (kv?.Value == null)
				_logger?.Debug()?.Log("No log level provided. Defaulting to log level '{DefaultLogLevel}'", DefaultValues.LogLevel);
			else
			{
				_logger?.Error()
					?.Log("Failed parsing log level from {Origin}: {Key}, value: {Value}. Defaulting to log level '{DefaultLogLevel}'",
						kv.ReadFrom, kv.Key, kv.Value, DefaultValues.LogLevel);
			}

			return DefaultValues.LogLevel;
		}

		protected Uri ParseServerUrl(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
			{
				_logger?.Debug()?.Log("Using default ServerUrl: {ServerUrl}", DefaultValues.ServerUri);
				return DefaultValues.ServerUri;
			}

			if (TryParseUri(kv.Value, out var uri))
				return uri;

			_logger?.Error()?.Log("Failed parsing server URL from {Origin}: {Key}, value: {Value}", kv.ReadFrom, kv.Key, kv.Value);
			_logger?.Debug()?.Log("Using default ServerUrl: {ServerUrl}", DefaultValues.ServerUri);
			return DefaultValues.ServerUri;
		}

		protected Uri ParseProxyServerUrl(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
			{
				return null;
			}

			if (TryParseUri(kv.Value, out var uri))
				return uri;

			_logger?.Error()?.Log("Failed parsing proxy server URL from {Origin}: {Key}, value: {Value}", kv.ReadFrom, kv.Key, kv.Value);

			return null;
		}

		protected static string ParseProxyUserName(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				return null;

			return kv.Value;
		}

		protected static string ParseProxyPassword(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				return null;

			return kv.Value;
		}

		protected IReadOnlyList<Uri> ParseServerUrls(ConfigurationKeyValue kv)
		{
			var list = new List<Uri>();
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return LogAndReturnDefault().AsReadOnly();

			if (kv.Option == ServerUrls)
			{
				_logger?.Info()
					?.Log("{ServerUrls} is deprecated. Use {ServerUrl}",
						ServerUrls.ToConfigurationName(kv.Type),
						ServerUrl.ToConfigurationName(kv.Type)
					);
			}

			var uriStrings = kv.Value.Split(',');
			foreach (var u in uriStrings)
			{
				if (TryParseUri(u, out var uri))
				{
					list.Add(uri);
					continue;
				}

				_logger?.Error()?.Log("Failed parsing server URL from {Origin}: {Key}, value: {Value}", kv.ReadFrom, kv.Key, u);
			}

			if (list.Count > 1)
			{
				_logger?.Warning()
					?.Log(nameof(ServerUrls)
						+ " configuration option contains more than one URL which is not supported by the agent"
						+ " - only the first URL will be used."
						+ " Configuration option's source: {Origin}, key: `{Key}', value: `{Value}'."
						+ " The first URL: `{ApmServerUrl}'",
						kv.ReadFrom, kv.Key, kv.Value, list.First());
			}

			return list.Count == 0 ? LogAndReturnDefault().AsReadOnly() : list.AsReadOnly();

			List<Uri> LogAndReturnDefault()
			{
				list.Add(DefaultValues.ServerUri);
				_logger?.Debug()?.Log("Using default ServerUrl: {ServerUrl}", DefaultValues.ServerUri);
				return list;
			}
		}

		protected double ParseMetricsInterval(ConfigurationKeyValue kv)
		{
			string value;
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				value = DefaultValues.MetricsInterval;
			else
				value = kv.Value;

			double valueInMilliseconds;

			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.S))
				{
					_logger?.Error()
						?.Log("Failed to parse provided metrics interval `{ProvidedMetricsInterval}' - " +
							"using default: {DefaultMetricsInterval}",
							value,
							DefaultValues.MetricsInterval);
					return DefaultValues.MetricsIntervalInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e, "Failed to parse metrics interval, using default: {DefaultMetricsInterval}",
						DefaultValues.MetricsInterval);
				return DefaultValues.MetricsIntervalInMilliseconds;
			}

			// ReSharper disable once CompareOfFloatsByEqualityOperator - we compare to exactly zero here
			if (valueInMilliseconds == 0)
				return valueInMilliseconds;

			if (valueInMilliseconds < 0)
			{
				_logger?.Error()
					?.Log("Provided metrics interval `{ProvidedMetricsInterval}' is negative - " +
						"metrics collection will be disabled",
						value);
				return 0;
			}

			// ReSharper disable once InvertIf
			if (valueInMilliseconds < Constraints.MinMetricsIntervalInMilliseconds)
			{
				_logger?.Error()
					?.Log(
						"Provided metrics interval `{ProvidedMetricsInterval}' is smaller than allowed minimum: {MinProvidedMetricsInterval}ms - "
						+
						"metrics collection will be disabled",
						value,
						Constraints.MinMetricsIntervalInMilliseconds);
				return 0;
			}

			return valueInMilliseconds;
		}

		protected int ParseStackTraceLimit(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				return DefaultValues.StackTraceLimit;

			if (int.TryParse(kv.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				return result;

			_logger?.Error()
				?.Log("Failed to parse provided stack trace limit `{ProvidedStackTraceLimit}' - using default: {DefaultStackTraceLimit}",
					kv.Value, DefaultValues.StackTraceLimit);

			return DefaultValues.StackTraceLimit;
		}

		protected IReadOnlyList<WildcardMatcher> ParseTransactionIgnoreUrls(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultValues.TransactionIgnoreUrls, "TransactionIgnoreUrls", blankIsDefault: false);

		protected IReadOnlyCollection<WildcardMatcher> ParseTransactionNameGroups(ConfigurationKeyValue kv)
			=> ParseWildcardMatchers(kv?.Value, DefaultTransactionNameGroups, "TransactionNameGroups", blankIsDefault: false);

		protected bool ParseSpanCompressionEnabled(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return DefaultValues.SpanCompressionEnabled;

			if (bool.TryParse(kv.Value, out var isSpanCompressionEnable))
				return isSpanCompressionEnable;

			_logger?.Warning()
				?.Log(
					"Failed parsing value for 'ParseSpanCompressionEnabled' setting to 'bool'. Received value: {receivedValue} - using default {defaultVal}",
					kv.Value, DefaultValues.SpanCompressionEnabled);
			return DefaultValues.SpanCompressionEnabled;
		}

		protected double ParseSpanCompressionExactMatchMaxDuration(ConfigurationKeyValue kv)
		{
			string value;
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				value = DefaultValues.SpanCompressionExactMatchMaxDuration;
			else
				value = kv.Value;

			double valueInMilliseconds;
			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.Ms))
				{
					_logger?.Error()
						?.Log("Failed to parse provided SpanCompressionExactMatchMaxDuration `{ProvidedSpanCompressionExactMatchMaxDuration}' - "
							+
							"using default: {DefaultSpanCompressionExactMatchMaxDuration}",
							value,
							DefaultValues.SpanCompressionExactMatchMaxDuration);
					return DefaultValues.SpanCompressionExactMatchMaxDurationInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e,
						nameof(ArgumentException) + " thrown from ParseSpanCompressionExactMatchMaxDuration which means a programming bug - " +
						"using default: {SpanCompressionExactMatchMaxDuration}",
						DefaultValues.SpanCompressionExactMatchMaxDurationInMilliseconds);
				return DefaultValues.SpanCompressionExactMatchMaxDurationInMilliseconds;
			}

			return valueInMilliseconds;
		}

		protected double ParseSpanCompressionSameKindMaxDuration(ConfigurationKeyValue kv)
		{
			string value;
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				value = DefaultValues.SpanCompressionSameKindMaxDuration;
			else
				value = kv.Value;

			double valueInMilliseconds;

			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.Ms))
				{
					_logger?.Error()
						?.Log("Failed to parse provided SpanCompressionSameKindMaxDuration `{ProvidedSpanCompressionSameKindMaxDuration}' - " +
							"using default: {DefaultSpanCompressionSameKindMaxDuration}",
							value,
							DefaultValues.SpanCompressionSameKindMaxDuration);
					return DefaultValues.SpanCompressionSameKindMaxDurationInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e,
						nameof(ArgumentException) + " thrown from ParseSpanCompressionSameKindMaxDuration which means a programming bug - " +
						"using default: {SpanCompressionSameKindMaxDuration}",
						DefaultValues.SpanCompressionSameKindMaxDurationInMilliseconds);
				return DefaultValues.SpanCompressionSameKindMaxDurationInMilliseconds;
			}

			return valueInMilliseconds;
		}

		protected double ParseSpanStackTraceMinDurationInMilliseconds(ConfigurationKeyValue kv)
		{
			string value;
			if (string.IsNullOrWhiteSpace(kv?.Value))
				value = DefaultValues.SpanStackTraceMinDuration;
			else
				value = kv.Value;

			double valueInMilliseconds;

			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.Ms))
				{
					_logger?.Error()
						?.Log("Failed to parse provided span stack trace minimum duration `{ProvidedSpanStackTraceMinDuration}' - " +
							"using default: {DefaultSpanStackTraceMinDuration}",
							value,
							DefaultValues.SpanStackTraceMinDuration);
					return DefaultValues.SpanStackTraceMinDurationInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e, nameof(ArgumentException) + " thrown from TryParseTimeInterval which means a programming bug - " +
						"using default: {DefaultSpanStackTraceMinDuration}",
						DefaultValues.SpanStackTraceMinDuration);
				return DefaultValues.SpanStackTraceMinDurationInMilliseconds;
			}

			return valueInMilliseconds;
		}

		protected double ParseSpanFramesMinDurationInMilliseconds(ConfigurationKeyValue kv)
		{
			string value;
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				value = DefaultValues.SpanFramesMinDuration;
			else
				value = kv.Value;

			double valueInMilliseconds;

			try
			{
				if (!TryParseTimeInterval(value, out valueInMilliseconds, TimeSuffix.Ms))
				{
					_logger?.Error()
						?.Log("Failed to parse provided span frames minimum duration `{ProvidedSpanFramesMinDuration}' - " +
							"using default: {DefaultSpanFramesMinDuration}",
							value,
							DefaultValues.SpanFramesMinDuration);
					return DefaultValues.SpanFramesMinDurationInMilliseconds;
				}
			}
			catch (ArgumentException e)
			{
				_logger?.Critical()
					?.LogException(e, nameof(ArgumentException) + " thrown from TryParseTimeInterval which means a programming bug - " +
						"using default: {DefaultSpanFramesMinDuration}",
						DefaultValues.SpanFramesMinDuration);
				return DefaultValues.SpanFramesMinDurationInMilliseconds;
			}

			return valueInMilliseconds;
		}

		private int ParseMaxXyzEventCount(ConfigurationKeyValue kv, int defaultValue, string dbgOptionName)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
			{
				_logger?.Debug()
					?.Log(dbgOptionName + " configuration option doesn't have a valid value - using default: {Default" + dbgOptionName + "}",
						defaultValue);
				return defaultValue;
			}

			if (!int.TryParse(kv.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedValue))
			{
				_logger?.Error()
					?.Log(
						"Failed to parse provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' - using default: {Default"
						+ dbgOptionName
						+ "}",
						kv.Value, defaultValue);

				return defaultValue;
			}

			// ReSharper disable once InvertIf
			if (parsedValue <= 0)
			{
				_logger?.Error()
					?.Log("Provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' is invalid (it should be positive) - " +
						"using default: {Default" + dbgOptionName + "}",
						kv.Value, defaultValue);
				return defaultValue;
			}

			return parsedValue;
		}

		protected int ParseMaxBatchEventCount(ConfigurationKeyValue kv) =>
			ParseMaxXyzEventCount(kv, DefaultValues.MaxBatchEventCount, "MaxBatchEventCount");

		protected int ParseMaxQueueEventCount(ConfigurationKeyValue kv) =>
			ParseMaxXyzEventCount(kv, DefaultValues.MaxQueueEventCount, "MaxQueueEventCount");

		protected TimeSpan ParseFlushInterval(ConfigurationKeyValue kv) =>
			ParsePositiveOrZeroTimeIntervalInMillisecondsImpl(kv, TimeSuffix.S,
				TimeSpan.FromMilliseconds(DefaultValues.FlushIntervalInMilliseconds),
				"FlushInterval");

		protected TimeSpan ParseServerConnectionLifetime(ConfigurationKeyValue kv) =>
			ParsePositiveOrZeroTimeIntervalInMillisecondsImpl(kv, TimeSuffix.S,
				TimeSpan.FromMilliseconds(DefaultValues.ServerConnectionLifetimeInMilliseconds),
				"ServerConnectionLifetime");

		private TimeSpan ParsePositiveOrZeroTimeIntervalInMillisecondsImpl(ConfigurationKeyValue kv, TimeSuffix defaultSuffix,
			TimeSpan defaultValue, string dbgOptionName
		)
		{
			var value = ParseTimeIntervalImpl(kv, defaultSuffix, defaultValue, dbgOptionName);

			// ReSharper disable once InvertIf
			if (value < TimeSpan.Zero)
			{
				_logger?.Error()
					?.Log("Provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' is invalid (it should be positive or zero) - " +
						"using default: {Default" + dbgOptionName + "}",
						kv.Value, defaultValue);
				return defaultValue;
			}

			return value;
		}

		private TimeSpan ParseTimeIntervalImpl(ConfigurationKeyValue kv, TimeSuffix defaultSuffix, TimeSpan defaultValue, string dbgOptionName)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
			{
				_logger?.Debug()
					?.Log(dbgOptionName + " configuration option doesn't have a valid value - using default: {Default" + dbgOptionName + "}",
						defaultValue);
				return defaultValue;
			}

			double valueInMilliseconds;

			try
			{
				if (!TryParseTimeInterval(kv.Value, out valueInMilliseconds, defaultSuffix))
				{
					_logger?.Error()
						?.Log("Failed to parse provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' - " +
							"using default: {Default" + dbgOptionName + "}",
							kv.Value,
							defaultValue);
					return defaultValue;
				}
			}
			catch (ArgumentException ex)
			{
				_logger?.Critical()
					?.LogException(ex, "Exception thrown from TryParseTimeInterval which means a programming bug - " +
						"using default: {Default" + dbgOptionName + "}",
						defaultValue);
				return defaultValue;
			}

			try
			{
				return TimeSpan.FromMilliseconds(valueInMilliseconds);
			}
			catch (OverflowException)
			{
				// TryParseTimeInterval bounds the value, but TimeSpan.FromMilliseconds rounds on older runtimes and can still
				// overflow right at the edge of the representable range.
				_logger?.Error()
					?.Log("Provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' is out of range - " +
						"using default: {Default" + dbgOptionName + "}",
						kv.Value,
						defaultValue);
				return defaultValue;
			}
		}

		private bool TryParseTimeInterval(string valueAsString, out double valueInMilliseconds, TimeSuffix defaultSuffix)
		{
			valueInMilliseconds = 0;

			TimeSuffix suffix;
			string number;
			if (valueAsString.EndsWith("ms", StringComparison.OrdinalIgnoreCase))
			{
				suffix = TimeSuffix.Ms;
				number = valueAsString.Substring(0, valueAsString.Length - 2);
			}
			else if (valueAsString.EndsWith("s", StringComparison.OrdinalIgnoreCase))
			{
				suffix = TimeSuffix.S;
				number = valueAsString.Substring(0, valueAsString.Length - 1);
			}
			else if (valueAsString.EndsWith("m", StringComparison.OrdinalIgnoreCase))
			{
				suffix = TimeSuffix.M;
				number = valueAsString.Substring(0, valueAsString.Length - 1);
			}
			else
			{
				suffix = defaultSuffix;
				number = valueAsString;
			}

			// double.TryParse accepts "NaN", "Infinity" and magnitudes far beyond what a TimeSpan can hold. Treat those as parse
			// failures so callers fall back to the default instead of the TimeSpan conversions throwing during agent setup.
			if (!TryParseFloatingPoint(number, out var parsed) || double.IsNaN(parsed) || double.IsInfinity(parsed))
				return false;

			try
			{
				switch (suffix)
				{
					case TimeSuffix.M:
						valueInMilliseconds = TimeSpan.FromMinutes(parsed).TotalMilliseconds;
						break;
					case TimeSuffix.S:
						valueInMilliseconds = TimeSpan.FromSeconds(parsed).TotalMilliseconds;
						break;
					case TimeSuffix.Ms:
						// Kept as parsed (not routed through TimeSpan) to preserve sub-millisecond precision on older runtimes.
						valueInMilliseconds = parsed;
						break;
					default:
						throw new ArgumentException($"Unexpected TimeSuffix value: {suffix}", /* paramName: */ nameof(defaultSuffix));
				}
			}
			catch (OverflowException)
			{
				return false;
			}

			return Math.Abs(valueInMilliseconds) <= TimeSpan.MaxValue.TotalMilliseconds;
		}

		private static AssemblyName DiscoverEntryAssemblyName()
		{
			var entryAssemblyName = Assembly.GetEntryAssembly()?.GetName();
			if (entryAssemblyName != null && !IsMsOrElastic(entryAssemblyName.GetPublicKeyToken()))
				return entryAssemblyName;

			return null;
		}

		internal static string DiscoverDefaultServiceName()
		{
			var entryAssemblyName = DiscoverEntryAssemblyName();
			if (entryAssemblyName != null)
				return entryAssemblyName.Name;

			var stackFrames = new StackTrace().GetFrames();
			if (stackFrames == null)
				return null;

			foreach (var frame in stackFrames)
			{
				var currentAssemblyName = frame?.GetMethod()?.DeclaringType?.Assembly.GetName();
				if (currentAssemblyName != null && !IsMsOrElastic(currentAssemblyName.GetPublicKeyToken()))
					return currentAssemblyName.Name;
			}

			return null;
		}

		internal static string AdaptServiceName(string originalName) =>
			originalName != null
				? Regex.Replace(originalName, "[^a-zA-Z0-9 _-]", "_")
				: null;

		protected string ParseServiceName(ConfigurationKeyValue kv)
		{
			var nameInConfig = kv.Value;
			if (!string.IsNullOrEmpty(nameInConfig))
			{
				var adaptedServiceName = AdaptServiceName(nameInConfig);

				if (nameInConfig == adaptedServiceName)
					_logger?.Debug()?.Log("Service name provided in configuration is {ServiceName}", nameInConfig);
				else
				{
					_logger?.Warning()
						?.Log("Service name provided in configuration ({ServiceNameInConfiguration}) was adapted to {ServiceName}", nameInConfig,
							adaptedServiceName);
				}
				return adaptedServiceName;
			}

			_logger?.Info()?.Log("The agent was started without a service name. The service name will be automatically discovered.");

			var discoveredName = AdaptServiceName(_defaults?.ServiceName ?? DiscoverDefaultServiceName());
			if (discoveredName != null)
			{
				_logger?.Info()
					?.Log("The agent was started without a service name. The automatically discovered service name is {ServiceName}", discoveredName);
				return discoveredName;
			}

			_logger?.Error()
				?.Log("Failed to discover service name, the service name will be '{DefaultServiceName}'." +
					" You can fix this by setting the service name to a specific value (e.g. by using the environment variable {ServiceNameVariable})",
					DefaultValues.UnknownServiceName, ServiceName.ToEnvironmentVariable());
			return DefaultValues.UnknownServiceName;
		}

		private string DiscoverServiceVersion()
		{
			var entryAssembly = Assembly.GetEntryAssembly();
			if (entryAssembly != null && !IsMsOrElastic(entryAssembly.GetName().GetPublicKeyToken()))
				return entryAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

			return null;
		}

		protected string ParseServiceVersion(ConfigurationKeyValue kv)
		{
			var versionInConfig = kv.Value;

			if (!string.IsNullOrEmpty(versionInConfig))
				return versionInConfig;

			_logger?.Info()?.Log("The agent was started without a service version. The service version will be automatically discovered.");

			var discoveredVersion = DiscoverServiceVersion();
			if (discoveredVersion != null)
			{
				_logger?.Info()
					?.Log("The agent was started without a service version. The automatically discovered service version is {ServiceVersion}",
						discoveredVersion);
				return discoveredVersion;
			}

			_logger?.Warning()?.Log("Failed to discover service version, the service version will be omitted.");

			return null;
		}

		protected string ParseEnvironment(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return null;

			return kv.Value;
		}

		protected string ParseServiceNodeName(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
				return null;

			return kv.Value;
		}

		private static bool TryParseFloatingPoint(string valueAsString, out double result) =>
			double.TryParse(valueAsString, NumberStyles.Float, CultureInfo.InvariantCulture, out result);

		protected double ParseTransactionSampleRate(ConfigurationKeyValue kv)
		{
			if (kv?.Value == null)
			{
				_logger?.Debug()
					?.Log("No transaction sample rate provided. Defaulting to '{DefaultTransactionSampleRate}'",
						DefaultValues.TransactionSampleRate);
				return DefaultValues.TransactionSampleRate;
			}

			if (!TryParseFloatingPoint(kv.Value, out var parsedValue))
			{
				_logger?.Error()
					?.Log("Failed to parse provided transaction sample rate `{ProvidedTransactionSampleRate}' - " +
						"using default: {DefaultTransactionSampleRate}",
						kv.Value,
						DefaultValues.TransactionSampleRate);
				return DefaultValues.TransactionSampleRate;
			}

			if (!Sampler.IsValidRate(parsedValue))
			{
				_logger?.Error()
					?.Log(
						"Provided transaction sample rate is invalid {ProvidedTransactionSampleRate} - " +
						"using default: {DefaultTransactionSampleRate}",
						parsedValue,
						DefaultValues.TransactionSampleRate);
				return DefaultValues.TransactionSampleRate;
			}

			_logger?.Debug()
				?.Log("Using provided transaction sample rate `{ProvidedTransactionSampleRate}' parsed as {ProvidedTransactionSampleRate}",
					kv.Value,
					parsedValue);
			return parsedValue;
		}

		protected int ParseTransactionMaxSpans(ConfigurationKeyValue kv)
		{
			if (kv?.Value == null)
			{
				_logger?.Debug()
					?.Log("No transaction max spans provided. Defaulting to '{DefaultTransactionMaxSpans}'",
						DefaultValues.TransactionMaxSpans);
				return DefaultValues.TransactionMaxSpans;
			}

			if (int.TryParse(kv.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				if (result < -1)
				{
					_logger?.Error()
						?.Log(
							"Provided transaction max spans '{ProvidedTransactionMaxSpans}' is invalid (only positive, '0' and '-1' numbers are allowed) - using default: '{DefaultTransactionMaxSpans}'",
							result, DefaultValues.TransactionMaxSpans);
					return DefaultValues.TransactionMaxSpans;
				}

				_logger?.Debug()
					?.Log("Using provided transaction max spans '{ProvidedTransactionMaxSpans}' parsed as '{ParsedTransactionMaxSpans}'",
						kv.Value, result);
				return result;
			}


			_logger?.Error()
				?.Log("Failed to parse provided transaction max spans '{ProvidedTransactionMaxSpans}' - using default: {DefaultTransactionMaxSpans}",
					kv.Value, DefaultValues.TransactionMaxSpans);

			return DefaultValues.TransactionMaxSpans;
		}

		protected bool ParseUsePathAsTransactionName(ConfigurationKeyValue kv) =>
			ParseBoolOption(kv, DefaultValues.UsePathAsTransactionName, "UsePathAsTransactionName");

		internal static bool IsMsOrElastic(byte[] array)
		{
			var elasticToken = new byte[] { 174, 116, 0, 210, 193, 137, 207, 34 };
			var mscorlibToken = new byte[] { 183, 122, 92, 86, 25, 52, 224, 137 };
			var systemWebToken = new byte[] { 176, 63, 95, 127, 17, 213, 10, 58 };
			var systemPrivateCoreLibToken = new byte[] { 124, 236, 133, 215, 190, 167, 121, 142 };
			var msAspNetCoreHostingToken = new byte[] { 173, 185, 121, 56, 41, 221, 174, 96 };

			if (array.Length != 8)
				return false;

			var isMsCorLib = true;
			var isElasticApm = true;
			var isSystemWeb = true;
			var isSystemPrivateCoreLib = true;
			var isMsAspNetCoreHosting = true;

			for (var i = 0; i < 8; i++)
			{
				if (array[i] != elasticToken[i])
					isElasticApm = false;
				if (array[i] != mscorlibToken[i])
					isMsCorLib = false;
				if (array[i] != systemWebToken[i])
					isSystemWeb = false;
				if (array[i] != systemPrivateCoreLibToken[i])
					isSystemPrivateCoreLib = false;
				if (array[i] != msAspNetCoreHostingToken[i])
					isMsAspNetCoreHosting = false;

				if (!isMsCorLib && !isElasticApm && !isSystemWeb && !isSystemPrivateCoreLib && !isMsAspNetCoreHosting)
					return false;
			}

			return true;
		}

		protected string ParseCaptureBody(ConfigurationKeyValue kv)
		{
			var captureBodyInConfig = kv.Value;
			if (string.IsNullOrEmpty(captureBodyInConfig))
				return DefaultValues.CaptureBody;

			// ReSharper disable once InvertIf
			if (!SupportedValues.CaptureBodySupportedValues.Contains(captureBodyInConfig.ToLowerInvariant()))
			{
				_logger?.Error()
					?.Log(
						"The CaptureBody value that was provided ('{DefaultServiceName}') in the configuration is not allowed. request body will not be captured."
						+
						"The supported values are : ",
						captureBodyInConfig.ToLowerInvariant(), string.Join(", ", SupportedValues.CaptureBodySupportedValues));
				return DefaultValues.CaptureBody;
			}
			return captureBodyInConfig.ToLowerInvariant();
		}

		protected List<string> ParseCaptureBodyContentTypes(ConfigurationKeyValue kv)
		{
			var valueToParse = kv.Value;

			if (string.IsNullOrEmpty(valueToParse))
				valueToParse = DefaultValues.CaptureBodyContentTypes;

			return valueToParse.Split(',').Select(p => p.Trim()).ToList();
		}

		protected bool ParseCentralConfig(ConfigurationKeyValue kv) => ParseBoolOption(kv, DefaultValues.CentralConfig, "CentralConfig");

		protected string ParseCloudProvider(ConfigurationKeyValue kv)
		{
			var cloudProvider = kv.Value;
			if (string.IsNullOrEmpty(cloudProvider))
				return DefaultValues.CloudProvider;

			if (!SupportedValues.CloudProviders.Contains(cloudProvider))
			{
				_logger?.Error()
					?.Log("The CloudProvider value '{CloudProvider}' is not supported. " +
						"Falling back to {DefaultValue}. Supported values are: {SupportedValues} or leave empty",
						cloudProvider, DefaultValues.CloudProvider, string.Join(", ", SupportedValues.CloudProviders));

				return DefaultValues.CloudProvider;
			}

			return cloudProvider.ToLowerInvariant();
		}

		private bool ParseBoolOption(ConfigurationKeyValue kv, bool defaultValue, string dbgOptionName)
		{
			if (kv == null || string.IsNullOrWhiteSpace(kv.Value))
			{
				_logger?.Debug()
					?.Log(dbgOptionName + " configuration option doesn't have a valid value - using default: {Default" + dbgOptionName + "}",
						defaultValue);
				return defaultValue;
			}

			// ReSharper disable once InvertIf
			if (!bool.TryParse(kv.Value, out var parsedValue))
			{
				_logger?.Error()
					?.Log(
						"Failed to parse provided " + dbgOptionName + ": `{Provided" + dbgOptionName + "}' - using default: {Default" + dbgOptionName
						+ "}",
						kv.Value, defaultValue);

				return defaultValue;
			}

			return parsedValue;
		}

		protected IReadOnlyDictionary<string, string> ParseGlobalLabels(ConfigurationKeyValue kv) => ParseKeyValuePairs(kv, "GlobalLabels");

		protected string ParseHostName(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return null;

			return kv.Value;
		}

		private IReadOnlyDictionary<string, string> ParseKeyValuePairs(ConfigurationKeyValue kv, string dbgOptionName)
		{
			//
			// Value format:
			// 					key=value[,key=value[,...]]
			//

			if (kv?.Value == null)
			{
				_logger?.Debug()?.Log(dbgOptionName + " configuration option doesn't have a valid value - using default (empty map)");
				return new Dictionary<string, string>();
			}

			// Treat empty string as zero key-value pairs
			var pairs = kv.Value.IsEmpty() ? Array.Empty<string>() : kv.Value.Split(',');
			var result = new Dictionary<string, string>();
			foreach (var pair in pairs)
			{
				var keyValueSeparatorIndex = pair.IndexOf('=');
				if (keyValueSeparatorIndex == -1)
				{
					_logger?.Error()
						?.Log(dbgOptionName + " configuration option's value is invalid: one of key-value pairs is missing key-value delimiter"
							+ " - using default (empty map)."
							+ " Key-value pair with missing delimiter: `{KeyValue}'."
							+ " Option's value: `{Provided" + dbgOptionName + "}'."
							, pair, kv.Value);
					return new Dictionary<string, string>();
				}

				var key = pair.Substring(0, keyValueSeparatorIndex);
				if (result.ContainsKey(key))
				{
					_logger?.Error()
						?.Log(dbgOptionName + " configuration option's value is invalid: there's more 'more than one key-value pair with the same key"
							+ " - using default (empty map)."
							+ " Key that appears in more than one key-value pair: `{Key}'."
							+ " Option's value: `{Provided" + dbgOptionName + "}'."
							, key, kv.Value);
					return new Dictionary<string, string>();
				}
				result.Add(key, pair.Substring(keyValueSeparatorIndex + 1, pair.Length - (keyValueSeparatorIndex + 1)));
			}

			_logger?.Debug()
				?.Log(dbgOptionName + " configuration option's value: `{Provided" + dbgOptionName + "}'."
					+ " Parsed to: {Parsed" + dbgOptionName + "}."
					, kv.Value, ToLogString(result));

			return result;
		}

		internal static string ToLogString(IReadOnlyDictionary<string, string> stringToStringMap)
		{
			if (stringToStringMap == null)
				return ObjectExtensions.NullAsString;

			// [count: 3]: [0]: `key0': `value0', [1]: `key1': `value1', [2]: `key2': `value2'
			var result = new StringBuilder();

			result.Append($"[count: {stringToStringMap.Count}]");
			var index = 0;
			foreach (var keyValuePair in stringToStringMap)
			{
				var prefix = index == 0 ? ':' : ',';
				result.Append($"{prefix} [{index}]: `{keyValuePair.Key}': `{keyValuePair.Value}'");
				++index;
			}

			return result.ToString();
		}

		protected IReadOnlyList<string> ParseExcludedNamespaces(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return LogAndReturnDefault().AsReadOnly();

			var list = kv.Value.Split(',').ToList();

			return list.Count == 0 ? LogAndReturnDefault().AsReadOnly() : list.Select(n => n.Trim()).ToList().AsReadOnly();

			List<string> LogAndReturnDefault()
			{
				_logger?.Debug()?.Log("Using default excluded namespaces: {ExcludedNamespaces}", DefaultValues.DefaultExcludedNamespaces);
				return DefaultValues.DefaultExcludedNamespaces.ToList();
			}
		}

		protected IReadOnlyList<string> ParseApplicationNamespaces(ConfigurationKeyValue kv)
		{
			if (kv == null || string.IsNullOrEmpty(kv.Value))
				return LogAndReturnDefault().AsReadOnly();

			var list = kv.Value.Split(',').ToList();

			return list.Count == 0 ? LogAndReturnDefault().AsReadOnly() : list.Select(n => n.Trim()).ToList().AsReadOnly();

			List<string> LogAndReturnDefault()
			{
				_logger?.Debug()?.Log("Using default application namespaces: {ApplicationNamespaces}", DefaultValues.DefaultApplicationNamespaces);
				return DefaultValues.DefaultApplicationNamespaces.ToList();
			}
		}

		private static bool TryParseUri(string u, out Uri uri)
		{
			// https://stackoverflow.com/a/33573337
			uri = null;
			if (!Uri.TryCreate(u, UriKind.Absolute, out uri))
				return false;

			return uri.IsWellFormedOriginalString() && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
		}

		private enum TimeSuffix
		{
			M,
			Ms,
			S
		}
	}
}
