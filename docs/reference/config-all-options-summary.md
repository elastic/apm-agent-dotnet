---
mapped_pages:
  - https://www.elastic.co/guide/en/apm/agent/dotnet/current/config-all-options-summary.html
description: "Quick-reference table of all available Elastic APM .NET Agent configuration options, grouped by category, with links to detailed documentation."
applies_to:
  stack:
  serverless:
    observability:
  product:
    apm_agent_dotnet: ga
---

# All options summary [config-all-options-summary]

| Option name | [![dynamic config](images/dynamic-config.svg "")](/reference/configuration.md#dynamic-configuration) | Keywords |
| --- | --- | --- |
| [`ApiKey`](/reference/config-reporter.md#config-api-key) | No | Reporter |
| [`ApplicationNamespaces`](/reference/config-stacktrace.md#config-application-namespaces) | No | Stacktrace |
| [`BaggageToAttach`](/reference/config-http.md#config-baggage-to-attach) | Yes | HTTP |
| [`CaptureBody`](/reference/config-http.md#config-capture-body) | Yes | HTTP, Performance |
| [`CaptureBodyContentTypes`](/reference/config-http.md#config-capture-body-content-types) | Yes | HTTP, Performance |
| [`CaptureHeaders`](/reference/config-http.md#config-capture-headers) | Yes | HTTP, Performance |
| [`CentralConfig`](/reference/config-core.md#config-central-config) | No | Core |
| [`CloudProvider`](/reference/config-reporter.md#config-cloud-provider) | No | Reporter |
| [`CompressRequestBody`](/reference/config-reporter.md#config-compress-request-body) | No | Reporter |
| [`DisableMetrics`](/reference/config-reporter.md#config-disable-metrics) | No | Reporter |
| [`Enabled`](/reference/config-core.md#config-enabled) | No | Core |
| [`OpentelemetryBridgeEnabled`](/reference/config-core.md#config-opentelemetry-bridge-enabled) | No | Core |
| [`OpenTelemetryBridgeAllowedActivitySources`](/reference/config-core.md#config-opentelemetry-bridge-allowed-activity-sources) | No | Core |
| [`OpenTelemetryBridgeDeniedActivitySources`](/reference/config-core.md#config-opentelemetry-bridge-denied-activity-sources) | No | Core |
| [`OpenTelemetryBridgeExperimentalSourcesEnabled`](/reference/config-core.md#config-opentelemetry-bridge-experimental-sources-enabled) | No | Core |
| [`Environment`](/reference/config-core.md#config-environment) | No | Core |
| [`ExcludedNamespaces`](/reference/config-stacktrace.md#config-excluded-namespaces) | No | Stacktrace |
| [`ExitSpanMinDuration`](/reference/config-core.md#config-exit-span-min-duration) | Yes | Core, Performance |
| [`FlushInterval`](/reference/config-reporter.md#config-flush-interval) | No | Reporter |
| [`FullFrameworkConfigurationReaderType`](/reference/configuration-on-asp-net.md#config-full-framework-configuration-reader-type) | No | Reporter |
| [`GlobalLabels`](/reference/config-core.md#config-global-labels) | No | Core |
| [`IgnoreMessageQueues`](/reference/config-messaging.md#config-ignore-message-queues) | Yes | Messaging, Performance |
| [`HostName`](/reference/config-core.md#config-hostname) | No | Core |
| [`LogLevel`](/reference/config-supportability.md#config-log-level) | Yes | Supportability |
| [`MaxBatchEventCount`](/reference/config-reporter.md#config-max-batch-event-count) | No | Reporter |
| [`MaxQueueEventCount`](/reference/config-reporter.md#config-max-queue-event-count) | No | Reporter |
| [`MetricsInterval`](/reference/config-reporter.md#config-metrics-interval) | No | Reporter |
| [`Recording`](/reference/config-core.md#config-recording) | Yes | Core |
| [`SanitizeFieldNames`](/reference/config-core.md#config-sanitize-field-names) | Yes | Core |
| [`SecretToken`](/reference/config-reporter.md#config-secret-token) | No | Reporter |
| [`ServerCert`](/reference/config-reporter.md#config-server-cert) | No | Reporter |
| [`ServerConnectionLifetime`](/reference/config-reporter.md#config-server-connection-lifetime) | No | Reporter |
| [`ServerUrl`](/reference/config-reporter.md#config-server-url) | No | Reporter |
| [`ServiceName`](/reference/config-core.md#config-service-name) | No | Core |
| [`ServiceNodeName`](/reference/config-core.md#config-service-node-name) | No | Core |
| [`ServiceVersion`](/reference/config-core.md#config-service-version) | No | Core |
| [`SpanCompressionEnabled`](/reference/config-core.md#config-span-compression-enabled) | Yes | Core, Performance |
| [`SpanCompressionExactMatchMaxDuration`](/reference/config-core.md#config-span-compression-exact-match-max-duration) | Yes | Core, Performance |
| [`SpanCompressionSameKindMaxDuration`](/reference/config-core.md#config-span-compression-same-kind-max-duration) | Yes | Core, Performance |
| [`SpanStackTraceMinDuration`](/reference/config-stacktrace.md#config-span-stack-trace-min-duration) | Yes | Stacktrace, Performance |
| [`StackTraceLimit`](/reference/config-stacktrace.md#config-stack-trace-limit) | Yes | Stacktrace, Performance |
| [`TraceContextIgnoreSampledFalse`](/reference/config-http.md#config-trace-context-ignore-sampled-false) *(deprecated — use `TraceContinuationStrategy`)* | No | Core |
| [`TransactionIgnoreUrls`](/reference/config-http.md#config-transaction-ignore-urls) | Yes | HTTP, Performance |
| [`TransactionNameGroups`](/reference/config-http.md#config-transaction-name-groups) | Yes | HTTP |
| [`TransactionMaxSpans`](/reference/config-core.md#config-transaction-max-spans) | Yes | Core, Performance |
| [`TransactionSampleRate`](/reference/config-core.md#config-transaction-sample-rate) | Yes | Core, Performance |
| [`TraceContinuationStrategy`](/reference/config-http.md#config-trace-continuation-strategy) | Yes | HTTP, Performance |
| [`UseElasticTraceparentHeader`](/reference/config-http.md#config-use-elastic-apm-traceparent-header) | No | HTTP |
| [`UsePathAsTransactionName`](/reference/config-http.md#config-use-path-as-transaction-name) | Yes | HTTP |
| [`UseWindowsCredentials`](/reference/config-http.md#config-use-windows-credentials) | No | HTTP |
| [`VerifyServerCert`](/reference/config-reporter.md#config-verify-server-cert) | No | Reporter |
| [`ProxyUrl`](/reference/config-http.md#add-proxy-apm) | No | HTTP |
| [`ProxyUserName`](/reference/config-http.md#add-proxy-apm) | No | HTTP |
| [`ProxyPassword`](/reference/config-http.md#add-proxy-apm) | No | HTTP |
