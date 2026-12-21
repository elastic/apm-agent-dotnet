// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using FluentAssertions;
using FluentAssertions.Numeric;

namespace Elastic.Apm.Tests.Utilities
{
	public static class ShouldWaitDurationExtensions
	{
		// Task.Delay and Thread.Sleep can return slightly early, for example 0.964 ms for a 1 ms delay.
		// The asserts accept half of the expected duration. They still prove that the delay was measured.
		private const double Tolerance = 0.5;

		public static AndConstraint<NullableNumericAssertions<double>>
			BeGreaterOrEqualToMinimumSleepLength(this NullableNumericAssertions<double> duration) =>
				duration.NotBeNull().And.BeGreaterOrEqualTo(WaitHelpers.SleepLength * Tolerance);

		public static AndConstraint<NullableNumericAssertions<double>> BeGreaterOrEqualToMinimumSleepLength(
			this NullableNumericAssertions<double> duration,
			int numberOfSleeps)
		{
			var expectedTransactionLength = numberOfSleeps * WaitHelpers.SleepLength * Tolerance;
			return duration.NotBeNull()
				.And.BeGreaterOrEqualTo(expectedTransactionLength, $"we expected {numberOfSleeps} to influence the total duration");
		}
	}
}
