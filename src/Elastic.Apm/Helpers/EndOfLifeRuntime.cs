// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Elastic.Apm.Logging;

namespace Elastic.Apm.Helpers
{
	/// <summary>
	/// Detects runtimes that are past end of life. Detection uses the runtime that is running,
	/// not the target framework the agent was built for.
	/// </summary>
	internal static class EndOfLifeRuntime
	{
		/// <summary>Lowest supported major version of modern .NET.</summary>
		internal const int MinimumSupportedDotNetMajor = 10;

		/// <summary>
		/// Value of the registry <c>Release</c> DWORD for .NET Framework 4.6.2 (Windows 10 Anniversary Update).
		/// Documented by Microsoft. Earlier 4.6.1 values are 394254 and 394271.
		/// </summary>
		private const int MinimumNetFrameworkRelease = 394802;

		/// <summary>
		/// First mscorlib build number that ships with .NET Framework 4.6.2. Fallback only, best effort: 4.6.1 builds seen are
		/// 4.6.1080 to 4.6.1087, and 4.6.2 builds start at 4.6.1586 (Windows 10 1607) and 4.6.1590 (stand-alone release).
		/// Not verified on every OS and update level.
		/// </summary>
		private const int MinimumNetFrameworkMscorlibBuild = 1586;

		private const string NetFrameworkPrefix = ".NET Framework";
		private const string NetCorePrefix = ".NET Core";
		private const string NetPrefix = ".NET ";

		/// <summary>
		/// Logs one warning when the current runtime is past end of life.
		/// </summary>
		internal static void LogWarningIfEndOfLife(IApmLogger logger)
		{
			try
			{
				var description = RuntimeInformation.FrameworkDescription;
				var reason = GetEndOfLifeReason(description, GetNetFrameworkRelease(), GetMscorlibVersion(), out var approximate);

				if (reason == null)
					return;

				if (approximate)
				{
					logger?.Warning()
						?.Log("The runtime '{RunTime}' appears to be unsupported based on its build number. " +
							"Ensure that you are running .NET Framework 4.6.2 or newer.", description);
				}
				else
				{
					logger?.Warning()
						?.Log("The runtime '{RunTime}' is {Reason}. It is past end of life and not supported by the Elastic APM .NET Agent. " +
							"Upgrade to .NET {MinimumDotNet} or later, or .NET Framework 4.6.2 or later.",
							description, reason, MinimumSupportedDotNetMajor);
				}
			}
			catch (Exception e)
			{
				logger?.Debug()?.LogException(e, "Failed to check for an end of life runtime");
			}
		}

		/// <summary>
		/// Returns a short reason when the runtime is end of life. Returns <c>null</c> when it is supported or unknown.
		/// </summary>
		/// <param name="frameworkDescription">Value of <see cref="RuntimeInformation.FrameworkDescription" />.</param>
		/// <param name="netFrameworkRelease">Registry <c>Release</c> value. Used only for .NET Framework 4.6.x and earlier.</param>
		/// <param name="mscorlibVersion">File version of mscorlib. Fallback when the registry value is not available.</param>
		/// <param name="approximate"><c>true</c> when the result came from the mscorlib build number fallback.</param>
		internal static string GetEndOfLifeReason(string frameworkDescription, int? netFrameworkRelease, string mscorlibVersion,
			out bool approximate)
		{
			approximate = false;
			if (string.IsNullOrWhiteSpace(frameworkDescription))
				return null;

			if (frameworkDescription.StartsWith(NetFrameworkPrefix, StringComparison.OrdinalIgnoreCase))
				return GetNetFrameworkReason(frameworkDescription.Substring(NetFrameworkPrefix.Length), netFrameworkRelease,
					mscorlibVersion, out approximate);

			// Check ".NET Core" before ".NET " because the first is a longer match of the second.
			if (frameworkDescription.StartsWith(NetCorePrefix, StringComparison.OrdinalIgnoreCase))
				return "an older .NET Core version";

			if (frameworkDescription.StartsWith(NetPrefix, StringComparison.OrdinalIgnoreCase)
				&& TryParseVersion(frameworkDescription.Substring(NetPrefix.Length), out var version))
				return version.Major < MinimumSupportedDotNetMajor ? $".NET {version.Major}" : null;

			return null;
		}

		private static string GetNetFrameworkReason(string versionText, int? release, string mscorlibVersion, out bool approximate)
		{
			approximate = false;

			if (!TryParseVersion(versionText, out var version))
				return null;

			// .NET Framework 4.7.1 and later report the product version, such as 4.8.9300.0.
			if (version.Major == 4 && version.Minor >= 7)
				return null;

			// Earlier releases report the CLR version, 4.0.30319.x, for all of 4.0 to 4.7.
			// The registry Release value is the documented way to tell them apart.
			if (release.HasValue)
				return release.Value < MinimumNetFrameworkRelease ? ".NET Framework before 4.6.2" : null;

			// Fallback: the mscorlib build number. Less certain, so the caller words the message with a hedge.
			if (!TryParseVersion(mscorlibVersion, out var mscorlib) || mscorlib.Major != 4)
				return null;

			if (mscorlib.Minor < 6 || (mscorlib.Minor == 6 && mscorlib.Build < MinimumNetFrameworkMscorlibBuild))
			{
				approximate = true;
				return $".NET Framework {mscorlib.Major}.{mscorlib.Minor} (before 4.6.2)";
			}

			return null;
		}

		private static bool TryParseVersion(string text, out Version version)
		{
			version = null;
			if (string.IsNullOrWhiteSpace(text))
				return false;

			// Drop pre-release and build metadata, such as "10.0.0-preview.1" or "8.0.1+abc".
			var trimmed = text.Trim();
			var end = trimmed.IndexOfAny(['-', '+', ' ']);
			if (end > 0)
				trimmed = trimmed.Substring(0, end);

			// Version.TryParse needs at least major.minor.
			if (!trimmed.Contains("."))
				trimmed += ".0";

			return Version.TryParse(trimmed, out version);
		}

		// Probe the running runtime even in Framework builds: the profiler can load them on older runtimes.
		// Read the registry by reflection to avoid adding a Microsoft.Win32.Registry package reference.

		/// <summary>
		/// Reads the registry <c>Release</c> value. Returns <c>null</c> when not available.
		/// </summary>
		internal static int? GetNetFrameworkRelease()
		{
			if (!PlatformDetection.IsDotNetFullFramework)
				return null;

			try
			{
				var registryType = Type.GetType("Microsoft.Win32.Registry");
				var localMachine = registryType?.GetField("LocalMachine")?.GetValue(null);

				if (localMachine == null)
					return null;

				var key = localMachine.GetType().GetMethod("OpenSubKey", [typeof(string)])
					?.Invoke(localMachine, [@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"]);

				if (key == null)
					return null;

				try
				{
					var value = key.GetType().GetMethod("GetValue", [typeof(string)])?.Invoke(key, ["Release"]);
					return value is int release ? release : (int?)null;
				}
				finally
				{
					(key as IDisposable)?.Dispose();
				}
			}
			catch
			{
				return null;
			}
		}

		/// <summary>
		/// Reads the mscorlib file version. Returns <c>null</c> when not available.
		/// </summary>
		internal static string GetMscorlibVersion()
		{
			if (!PlatformDetection.IsDotNetFullFramework)
				return null;

			try
			{
				return typeof(object).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
			}
			catch
			{
				return null;
			}
		}
	}
}
