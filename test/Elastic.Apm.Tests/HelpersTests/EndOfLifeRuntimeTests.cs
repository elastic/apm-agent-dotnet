// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using Elastic.Apm.BackendComm.CentralConfig;
using Elastic.Apm.Config;
using Elastic.Apm.Helpers;
using Elastic.Apm.Logging;
using Elastic.Apm.Tests.Utilities;
using FluentAssertions;
using Xunit;

namespace Elastic.Apm.Tests.HelpersTests
{
	public class EndOfLifeRuntimeTests
	{
		[Theory]
		[InlineData(".NET 8.0.11", null, null, true, false)]
		[InlineData(".NET 9.0.0", null, null, true, false)]
		[InlineData(".NET 6.0.36", null, null, true, false)]
		[InlineData(".NET 10.0.0", null, null, false, false)]
		[InlineData(".NET 10.0.0-preview.1.25080.5", null, null, false, false)]
		[InlineData(".NET 11.0.0", null, null, false, false)]
		[InlineData(".NET Core 3.1.32", null, null, true, false)]
		[InlineData(".NET Core 2.1.30", null, null, true, false)]
		[InlineData(".NET Framework 4.8.9300.0", null, null, false, false)]
		[InlineData(".NET Framework 4.7.3190.0", null, null, false, false)]
		// Registry Release value: definitive
		[InlineData(".NET Framework 4.0.30319.42000", 394802, null, false, false)] // 4.6.2
		[InlineData(".NET Framework 4.0.30319.42000", 460798, null, false, false)] // 4.7
		[InlineData(".NET Framework 4.0.30319.42000", 394271, null, true, false)] // 4.6.1
		[InlineData(".NET Framework 4.0.30319.42000", 379893, null, true, false)] // 4.5.2
		[InlineData(".NET Framework 4.0.30319.42000", 394271, "4.6.1590.0", true, false)] // registry wins over mscorlib

		// No registry value: mscorlib build fallback, approximate
		[InlineData(".NET Framework 4.0.30319.42000", null, "4.6.1590.0", false, false)] // 4.6.2
		[InlineData(".NET Framework 4.0.30319.42000", null, "4.6.1080.0", true, true)] // 4.6.1
		[InlineData(".NET Framework 4.0.30319.42000", null, "4.0.30319.34209", true, true)] // 4.5
		[InlineData(".NET Framework 4.0.30319.42000", null, null, false, false)] // unknown: do not warn
		[InlineData("Mono 6.12.0", null, null, false, false)]
		[InlineData("", null, null, false, false)]
		[InlineData("garbage", null, null, false, false)]
		[InlineData(".NET xyz", null, null, false, false)]
		public void GetEndOfLifeReason_ReturnsExpected(string description, int? release, string mscorlibVersion, bool isEndOfLife,
			bool isApproximate)
		{
			var reason = EndOfLifeRuntime.GetEndOfLifeReason(description, release, mscorlibVersion, out var approximate);
			if (isEndOfLife)
				reason.Should().NotBeNullOrEmpty();
			else
				reason.Should().BeNull();
			approximate.Should().Be(isApproximate);
		}

#if NETFRAMEWORK
		[Fact]
		public void FrameworkProbes_ReadInstalledRuntime()
		{
			using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full");
			EndOfLifeRuntime.GetNetFrameworkRelease().Should().Be(key?.GetValue("Release") as int?);
			EndOfLifeRuntime.GetMscorlibVersion().Should().NotBeNullOrEmpty();
		}
#endif

		[Fact]
		public void ConfigurationStore_DoesNotThrow_AndWarnsOnlyOnEndOfLifeRuntime()
		{
			// Warning must be emitted even when Info is disabled, so use the Warning level.
			var logger = new TestLogger(LogLevel.Warning);
			_ = new ConfigurationStore(new RuntimeConfigurationSnapshot(new MockConfiguration(logger)), logger);

			var expectEndOfLife = EndOfLifeRuntime.GetEndOfLifeReason(
				System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
				EndOfLifeRuntime.GetNetFrameworkRelease(),
				EndOfLifeRuntime.GetMscorlibVersion(), out _) != null;

			if (expectEndOfLife)
				logger.Log.Should().Contain("past end of life");
			else
				logger.Log.Should().NotContain("past end of life");
		}
	}
}
