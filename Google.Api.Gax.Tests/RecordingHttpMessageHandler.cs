/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Google.Api.Gax.Tests;

internal sealed class RecordedHttpRequest
{
    public HttpMethod Method { get; }
    public Uri RequestUri { get; }
    public IReadOnlyDictionary<string, string> Headers { get; }
    public IReadOnlyDictionary<string, string> ContentHeaders { get; }
    public string Body { get; }

    public RecordedHttpRequest(
        HttpMethod method,
        Uri requestUri,
        IReadOnlyDictionary<string, string> headers,
        IReadOnlyDictionary<string, string> contentHeaders,
        string body)
    {
        Method = method;
        RequestUri = requestUri;
        Headers = headers;
        ContentHeaders = contentHeaders;
        Body = body;
    }
}

// Note: Intentionally duplicated from Google.Api.Gax.Grpc.Tests; Google.Api.Gax.Testing is a
// published package without InternalsVisibleTo and test projects do not reference each other,
// so there is no clean way to share this test helper without adding public API.
internal sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<RecordedHttpRequest, HttpResponseMessage> _responseFactory;

    public ConcurrentQueue<RecordedHttpRequest> Requests { get; } = new ConcurrentQueue<RecordedHttpRequest>();

    public RecordingHttpMessageHandler(Func<RecordedHttpRequest, HttpResponseMessage> responseFactory)
    {
        _responseFactory = responseFactory ?? throw new ArgumentNullException(nameof(responseFactory));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var headers = CopyHeaders(request.Headers);
        var contentHeaders = request.Content is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : CopyHeaders(request.Content.Headers);
        string body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync().ConfigureAwait(false);

        var recorded = new RecordedHttpRequest(request.Method, request.RequestUri, headers, contentHeaders, body);
        Requests.Enqueue(recorded);
        return _responseFactory(recorded);
    }

    private static Dictionary<string, string> CopyHeaders(HttpHeaders source)
    {
        var copy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in source)
        {
            copy[header.Key] = string.Join(", ", header.Value);
        }
        return copy;
    }
}
