// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Elastic.Apm.Tests.Utilities
{
	/// <summary>
	/// Reads the body of an intake request the agent sent, decompressing it when the agent compressed it.
	/// </summary>
	public static class IntakeRequestContent
	{
		public static async Task<string> ReadIntakeBodyAsync(this HttpContent content)
		{
			using var stream = await content.ReadAsStreamAsync();
			return ReadIntakeBody(stream, content.Headers.ContentEncoding.Contains("gzip"));
		}

		public static string ReadIntakeBody(Stream body, bool isGzip)
		{
			using var decoded = isGzip ? new GZipStream(body, CompressionMode.Decompress, leaveOpen: true) : body;
			using var reader = new StreamReader(decoded, Encoding.UTF8);
			return reader.ReadToEnd();
		}
	}
}
