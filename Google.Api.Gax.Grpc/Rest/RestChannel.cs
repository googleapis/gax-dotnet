/*
 * Copyright 2020 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Google.Apis.Util;
using Google.Protobuf.WellKnownTypes;
using Google.Protobuf;
using Grpc.Core;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace Google.Api.Gax.Grpc.Rest
{
    /// <summary>
    /// gRPC "channel" that really uses REST/JSON over HTTP to make RPCs.
    /// The channel is aware of which APIs it supports, so that it's able to perform the
    /// appropriate request translation.
    /// </summary>
    /// <remarks>
    /// By default, this channel creates an <see cref="HttpClient"/> with automatic HTTP redirects disabled.
    /// Any custom <see cref="HttpClient"/> passed to this channel should also disable automatic HTTP redirects.
    /// </remarks>
    internal sealed class RestChannel : ChannelBase
    {
        private static readonly string RestVersion = new VersionHeaderBuilder()
            .AppendDotNetEnvironment()
            .AppendAssemblyVersion("gapic", typeof(RestChannel))
            .AppendAssemblyVersion("gax", typeof(CallSettings))
            .AppendAssemblyVersion("rest", typeof(HttpClient))
            .AppendAssemblyVersion("pb", typeof(Duration))
            .ToString();

        private readonly AsyncAuthInterceptor _channelAuthInterceptor;
        private readonly HttpClient _httpClient;
        private readonly RestServiceCollection _serviceCollection;
        private readonly CallInvoker _callInvoker;

        internal Uri BaseAddress => _httpClient.BaseAddress;

        internal RestChannel(
            RestServiceCollection serviceCollection, string endpoint, ChannelCredentials credentials,
            GrpcChannelOptions options, HttpClient httpClient = null) : base(endpoint)
        {
            GaxPreconditions.CheckNotNull(serviceCollection, nameof(serviceCollection));
            GaxPreconditions.CheckNotNull(credentials, nameof(credentials));
            var restCredentials = credentials.ToRestChannelCredentials();
            var baseAddress = ParseEndpoint(endpoint, restCredentials.IsSecure);

            _serviceCollection = serviceCollection;

            // Reuse a single CallInvoker however many times CreateCallInvoker is called.
            _callInvoker = new RestCallInvoker(this);
            _channelAuthInterceptor = restCredentials.AuthInterceptor;

            // TODO: Avoid creating an HTTP Client for every channel?
            _httpClient = httpClient ?? CreateDefaultHttpClient(baseAddress);

            // TODO: Use options where appropriate.
        }

        internal static Uri ParseEndpoint(string endpoint, bool isSecure)
        {
            GaxPreconditions.CheckNotNull(endpoint, nameof(endpoint));
            if (endpoint.Length == 0 || endpoint[0] == '/')
            {
                throw new ArgumentException("Endpoint must be a valid HTTP or HTTPS URI or host.", nameof(endpoint));
            }

            string endpointWithScheme = endpoint.IndexOf("://", StringComparison.Ordinal) >= 0
                ? endpoint
                : $"{(isSecure ? Uri.UriSchemeHttps : Uri.UriSchemeHttp)}://{endpoint}";

            if (!Uri.TryCreate(endpointWithScheme, UriKind.Absolute, out Uri baseAddress) ||
                !UriUtilities.IsHttpOrHttpsScheme(baseAddress) ||
                string.IsNullOrEmpty(baseAddress.Host) ||
                baseAddress.Port <= 0 ||
                !string.IsNullOrEmpty(baseAddress.UserInfo) ||
                !string.IsNullOrEmpty(baseAddress.Query) ||
                !string.IsNullOrEmpty(baseAddress.Fragment))
            {
                throw new ArgumentException(
                    "Endpoint must be a valid absolute HTTP or HTTPS URI or host without user info, query, or fragment.",
                    nameof(endpoint));
            }

            if (isSecure && !string.Equals(baseAddress.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Channel is configured with secure credentials and cannot use an '{baseAddress.Scheme}' endpoint.");
            }

            return baseAddress;
        }

        // Internal for testing.
        internal static HttpClientHandler CreateDefaultHttpClientHandler()
        {
            var handler = new HttpClientHandler();
            try
            {
                if (handler.SupportsRedirectConfiguration)
                {
                    handler.AllowAutoRedirect = false;
                }
                return handler;
            }
            catch
            {
                handler.Dispose();
                throw;
            }
        }

        // Internal for testing.
        internal static HttpClient CreateDefaultHttpClient(Uri baseAddress)
        {
            GaxPreconditions.CheckNotNull(baseAddress, nameof(baseAddress));
            var handler = CreateDefaultHttpClientHandler();
            HttpClient client = null;
            try
            {
                client = new HttpClient(handler);
                client.BaseAddress = baseAddress;
                return client;
            }
            catch
            {
                if (client is not null)
                {
                    client.Dispose();
                }
                else
                {
                    handler.Dispose();
                }
                throw;
            }
        }

        internal static void ValidateHost(string host)
        {
            if (host is not null)
            {
                throw new NotSupportedException("Per-call host override is not supported by RestGrpcAdapter.");
            }
        }

        public override CallInvoker CreateCallInvoker() => _callInvoker;

        /// <summary>
        /// Equivalent to <see cref="CallInvoker.AsyncUnaryCall{TRequest, TResponse}(Method{TRequest, TResponse}, string, CallOptions, TRequest)"/>.
        /// </summary>
        internal AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options, TRequest request)
        {
            ValidateHost(host);
            var restMethod = _serviceCollection.GetRestMethod(method);

            var cancellationContext = RpcCancellationContext.FromOptions(method.FullName, options);

            var httpResponseTask = cancellationContext.RunAsync(
                cancellationToken => SendAsync(restMethod, options, request, HttpCompletionOption.ResponseContentRead, cancellationToken));
            var readResponseTask = ReadResponseAsync(httpResponseTask, cancellationContext);

            var responseTask = restMethod.ReadResponseAsync<TResponse>(readResponseTask);
            var responseHeadersTask = ReadHeadersAsync(readResponseTask);
            Func<Status> statusFunc = () => GetStatus(readResponseTask);
            Func<Metadata> trailersFunc = () => GetTrailers(readResponseTask);
            return new AsyncUnaryCall<TResponse>(responseTask, responseHeadersTask, statusFunc, trailersFunc, cancellationContext.Cancel);
        }

        /// <summary>
        /// Equivalent to <see cref="CallInvoker.AsyncServerStreamingCall{TRequest, TResponse}(Method{TRequest, TResponse}, string, CallOptions, TRequest)"/>.
        /// </summary>
        public AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TResponse, TRequest>(Method<TRequest, TResponse> method, string host, CallOptions options, TRequest request)
        {
            ValidateHost(host);
            var restMethod = _serviceCollection.GetRestMethod(method);

            var cancellationContext = RpcCancellationContext.FromOptions(method.FullName, options);

            Task<HttpResponseMessage> httpResponseTask = cancellationContext.RunAsync(
                cancellationToken => SendAsync(restMethod, options, request, HttpCompletionOption.ResponseHeadersRead, cancellationToken));

            Task<Metadata> responseHeadersTask = ReadHeadersAsync(httpResponseTask);
            // The response will either contain the response (which is streaming, so we don't
            // want to wait for it to finish) or error details (in which case we *do* want it
            // to finish). The simplest way of providing status/trailer functionality is
            // to create a separate ReadHttpResponseMessage with either empty content or
            // the full original content. That's only used for status/trailers, and both
            // GetStatus and GetTrailers only succeed when the response task has completed.
            var statusResponseSource = new TaskCompletionSource<ReadHttpResponseMessage>();
            var readerTask = CreateReaderTask();
            Func<Status> statusFunc = () => GetStatus(statusResponseSource.Task);
            Func<Metadata> trailersFunc = () => GetTrailers(statusResponseSource.Task);

            // The response stream will dispose of the cancellation context if:
            // - The user disposes of the PartialDecodingStreamReader directly
            // - The user disposes of the AsyncServerStreamingCall
            // - Any exception is thrown while reading an element
            // - We reach the last element
            PartialDecodingStreamReader<TResponse> responseStream = new PartialDecodingStreamReader<TResponse>(readerTask, restMethod.ParseJson<TResponse>, cancellationContext);
            Action disposalAction = () =>
            {
                cancellationContext.Cancel();
                responseStream.Dispose();
            };
            return new AsyncServerStreamingCall<TResponse>(responseStream, responseHeadersTask, statusFunc, trailersFunc, disposalAction);

            async Task<TextReader> CreateReaderTask()
            {
                var httpResponse = await httpResponseTask.ConfigureAwait(false);
                if (httpResponse.IsSuccessStatusCode)
                {
                    // The status for a successful response is empty, in terms of an error response.
                    // We set the result of the task to allow the status and trailers to be read.
                    statusResponseSource.SetResult(new ReadHttpResponseMessage(httpResponse, ""));
                    var stream = await httpResponse.Content.ReadAsStreamAsync().ConfigureAwait(false);
                    return new StreamReader(stream);
                }

                // Read the content from the HttpResponseMessage, and populate a new ReadHttpResponseMessage.
                // We use this for status/trailer reporting. The parent PartialDecodingStreamReader is still responsible
                // for disposing of the cancellation context: while we could dispose it now, that would make
                // a call to MoveNext fail because we couldn't obtain a cancellation token.
                // This should be fine, so long as the returned PartialDecodingStreamReader is used or disposed.
                var errorResponse = await ReadResponseAsync(httpResponseTask, cancellationContext: null).ConfigureAwait(false);
                statusResponseSource.SetResult(errorResponse);
                throw new RpcException(errorResponse.GetStatus(), errorResponse.GetTrailers());
            }
        }

        /// <summary>
        /// Creates an HTTP request, adds headers from CallOptions, and sends the request.
        /// </summary>
        /// <typeparam name="TRequest">The type of request</typeparam>
        /// <param name="restMethod">The RPC being called; used to convert the request</param>
        /// <param name="options">The gRPC call options, used for headers and cancellation</param>
        /// <param name="request">The RPC request</param>
        /// <param name="httpCompletionOption">The option indicating at what point the method should complete,
        /// within HTTP response processing</param>
        /// <param name="cancellationToken">The cancellation token for the RPC.</param>
        private async Task<HttpResponseMessage> SendAsync<TRequest>(
            RestMethod restMethod, CallOptions options, TRequest request,
            HttpCompletionOption httpCompletionOption, CancellationToken cancellationToken)
        {
            // Ideally, add the header in the client builder instead of in the ServiceSettingsBase...
            var httpRequest = restMethod.CreateRequest((IMessage)request);
            foreach (var headerKeyValue in (options.Headers ?? Enumerable.Empty<Metadata.Entry>())
                .Where(mh => !mh.IsBinary)
                .Where(mh => mh.Key != VersionHeaderBuilder.HeaderName))
            {
                httpRequest.Headers.Add(headerKeyValue.Key, headerKeyValue.Value);
            }

            httpRequest.Headers.Add(VersionHeaderBuilder.HeaderName, RestVersion);

            await AddAuthHeadersAsync(httpRequest, restMethod, cancellationToken).ConfigureAwait(false);
            return await _httpClient.SendAsync(httpRequest, httpCompletionOption, cancellationToken).ConfigureAwait(false);
        }

        private async Task<ReadHttpResponseMessage> ReadResponseAsync(Task<HttpResponseMessage> msgTask, RpcCancellationContext cancellationContext)
        {
            try
            {
                HttpResponseMessage httpResponseMessage = await msgTask.ConfigureAwait(false);
                if (ReadHttpResponseMessage.IsRedirectStatusCode(httpResponseMessage.StatusCode))
                {
                    // Avoid reading response content on unexpected redirects.
                    httpResponseMessage.Content?.Dispose();
                    return new ReadHttpResponseMessage(httpResponseMessage, "");
                }

                try
                {
                    string content = httpResponseMessage.Content is null
                        ? ""
                        : await httpResponseMessage.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return new ReadHttpResponseMessage(httpResponseMessage, content);
                }
                catch (Exception ex)
                {
                    // Let's defer the throwing of this exception to when it's actually needed,
                    // so that we can at least read headers and other metadata.
                    var exInfo = ExceptionDispatchInfo.Capture(ex);
                    return new ReadHttpResponseMessage(httpResponseMessage, exInfo);
                }
            }
            finally
            {
                // Once we've read the response, whether successfully or not, there's nothing to cancel, so we can
                // clean up any resources associated with it.
                cancellationContext?.Dispose();
            }
        }

        private async Task AddAuthHeadersAsync(HttpRequestMessage request, RestMethod restMethod, CancellationToken combinedCancellationToken)
        {
            if (_channelAuthInterceptor is null)
            {
                return;
            }

            Uri hostUri = request.RequestUri.IsAbsoluteUri ? request.RequestUri : BaseAddress;
            string schemeAndAuthority = UriUtilities.FormatOrigin(hostUri);

            var metadata = new Metadata();
            var context = new AuthInterceptorContext(schemeAndAuthority, restMethod.FullName);

            var combinedCancellationTask = Task.Delay(-1, combinedCancellationToken);
            var channelTask = _channelAuthInterceptor(context, metadata);
            var resultTask = await Task.WhenAny(channelTask, combinedCancellationTask).ConfigureAwait(false);

            // If the combinedCancellationTask "wins" `Task.WhenAny` by being cancelled, the following await will throw TaskCancelledException.
            // If the channelTask "wins" by being faulted, the await will rethrow its exception.
            // Finally, if the channelTask completes, the await does nothing.
            await resultTask.ConfigureAwait(false);
            // If we're here, the channelTask has completed successfully.
           
            foreach (var entry in metadata)
            {
                request.Headers.Add(entry.Key, entry.Value);
            }
        }

        private async Task<Metadata> ReadHeadersAsync(Task<ReadHttpResponseMessage> httpResponseTask) =>
            (await httpResponseTask.ConfigureAwait(false)).GetHeaders();

        private async Task<Metadata> ReadHeadersAsync(Task<HttpResponseMessage> httpResponseTask) =>
            ReadHttpResponseMessage.ReadHeaders((await httpResponseTask.ConfigureAwait(false)).Headers);

        private static Status GetStatus(Task<ReadHttpResponseMessage> httpResponseTask) => httpResponseTask.Status switch
        {
            TaskStatus.RanToCompletion => httpResponseTask.Result.GetStatus(),
            TaskStatus.Faulted => new Status(StatusCode.Unknown, "HTTP task faulted", httpResponseTask.Exception.InnerException),
            TaskStatus.Canceled => new Status(StatusCode.Cancelled, "Request cancelled"),
            _ => throw new InvalidOperationException("Cannot call GetStatus with an incomplete HTTP call")
        };

        private Metadata GetTrailers(Task<ReadHttpResponseMessage> httpResponseTask)
        {
            if (!httpResponseTask.IsCompleted)
            {
                throw new InvalidOperationException("Cannot call GetTrailers with an incomplete HTTP call");
            }
            return httpResponseTask.Result.GetTrailers();
        }
    }
}
