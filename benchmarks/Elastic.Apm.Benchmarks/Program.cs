// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;

namespace Elastic.Apm.Benchmarks
{
	public class Program
	{
		public static void Main(string[] args)
		{
			//var thing = new FreeAndTotalMemoryProviderBenchmarks();
			//thing.Setup();
			//thing.GetSamplesOriginal();
			//thing.Cleanup();

			var config = DefaultConfig.Instance
					.WithSummaryStyle(new SummaryStyle(null, false, null, null, ratioStyle: RatioStyle.Percentage));

			BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
		}
	}
}
