/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Google.Api.Gax.Grpc.Rest;
using Google.Api.Gax.Grpc.Tests;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Grpc.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Google.Api.Gax.Grpc.Rest.Tests;

public class ResumableUploadClientTest
{
    private static readonly Method<SimpleRequest, SimpleResponse> s_originalMethod = new Method<SimpleRequest, SimpleResponse>(
        MethodType.Unary,
        serviceName: "google.showcase.v1beta1.ResumableUploadService",
        name: "UploadMedia",
        requestMarshaller: Marshallers.Create<SimpleRequest>(req => new byte[0], bytes => new SimpleRequest()),
        responseMarshaller: Marshallers.Create<SimpleResponse>(res => new byte[0], bytes => new SimpleResponse { Name = "response" }));

    private static MethodDescriptor CreateResumableUploadMethodDescriptor()
    {
        var methodProto = new MethodDescriptorProto
        {
            Name = "UploadMedia",
            InputType = ".google.api.gax.grpc.rest.tests.SimpleRequest",
            OutputType = ".google.api.gax.grpc.rest.tests.SimpleResponse",
            Options = new MethodOptions()
        };
        methodProto.Options.SetExtension(AnnotationsExtensions.Http, new HttpRule { Post = "/v1beta1/media/upload", Body = "*" });

        var fileProto = new FileDescriptorProto
        {
            Name = "showcase.proto",
            Package = "google.showcase.v1beta1",
            Dependency = { TestServiceReflection.Descriptor.Name, HttpRule.Descriptor.File.Name },
            Service =
            {
                new ServiceDescriptorProto
                {
                    Name = "ResumableUploadService",
                    Method = { methodProto }
                }
            }
        };

        byte[] bytes = fileProto.ToByteArray();
        var fileDescriptor = FileDescriptor.FromGeneratedCode(bytes, new[] { TestServiceReflection.Descriptor, HttpRule.Descriptor.File }, new GeneratedClrTypeInfo(null, null, null));
        return Assert.Single(fileDescriptor.Services, s => s.Name == "ResumableUploadService").FindMethodByName("UploadMedia");
    }

    private (ResumableUploadClient<SimpleRequest, SimpleResponse> client, FakeHttpMessageHandler handler) CreateClientAndHandler()
    {
        var descriptor = CreateResumableUploadMethodDescriptor();
        var apiMetadata = new ApiMetadata("google.showcase.v1beta1", new[] { descriptor.File });
        var handler = new FakeHttpMessageHandler();
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var serviceCollection = RestServiceCollection.Create(apiMetadata);
        var channel = new RestChannel(serviceCollection, "localhost", ChannelCredentials.Insecure, GrpcChannelOptions.Empty, httpClient);
        var callInvoker = (RestCallInvoker) channel.CreateCallInvoker();
        var client = new ResumableUploadClient<SimpleRequest, SimpleResponse>(callInvoker, s_originalMethod);
        return (client, handler);
    }

    [Fact]
    public async Task StartAsync_SendsHeaders_AndExtractsUploadUri()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "http://localhost/upload/session123");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);
        handler.ResponseHeaders.Add(ResumableUploadClient.ChunkGranularityHeaderName, "262144");

        var request = new SimpleRequest { Name = "test" };
        var response = await client.StartAsync(request);

        Assert.Equal("resumable", handler.LastRequestHeaders.GetValues(ResumableUploadClient.ProtocolHeaderName).FirstOrDefault());
        Assert.Equal("start", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
        Assert.NotNull(response);
        Assert.Equal(new Uri("http://localhost/upload/session123"), response.UploadUri);
        Assert.Equal(ResumableUploadClient.ActiveStatusValue, response.Status);
        Assert.Equal(262144, response.ChunkGranularity);
    }

    [Fact]
    public async Task StartAsync_PreservesCustomCallOptionsHeaders()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "http://localhost/upload/session123");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var request = new SimpleRequest { Name = "test" };
        var customHeaders = new Metadata { { "x-custom-header", "custom-value" } };
        var options = new CallOptions(headers: customHeaders);

        var response = await client.StartAsync(request, options);

        Assert.Equal("custom-value", handler.LastRequestHeaders.GetValues("x-custom-header").FirstOrDefault());
        Assert.Equal("resumable", handler.LastRequestHeaders.GetValues(ResumableUploadClient.ProtocolHeaderName).FirstOrDefault());
        Assert.Equal("start", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
    }

    [Fact]
    public async Task UploadChunkAsync_SendsHeaders_AndExtractsCommittedOffset()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "1024");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var chunk = new ResumableUploadChunk(new byte[1024], bufferOffset: 0, count: 1024, uploadOffset: 0);
        var request = new ResumableUploadRequest(new Uri("http://localhost/upload/session123"), chunk);
        var response = await client.UploadChunkAsync(request);

        Assert.Equal("upload", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
        Assert.Equal("0", handler.LastRequestHeaders.GetValues(ResumableUploadClient.OffsetHeaderName).FirstOrDefault());
        Assert.NotNull(response);
        Assert.Equal(1024, response.CommittedOffset);
        Assert.Equal(ResumableUploadClient.ActiveStatusValue, response.Status);
        Assert.False(response.IsFinal);
        Assert.Null(response.ResponseBody);
    }

    [Fact]
    public async Task UploadFinalizeAsync_SendsHeaders_AndExtractsFinalStatusAndPayload()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "2048");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.FinalStatusValue);
        handler.ResponseBody = "{\"name\":\"completed\"}";

        var chunk = new ResumableUploadChunk(new byte[1024], bufferOffset: 0, count: 1024, uploadOffset: 1024);
        var request = new ResumableUploadRequest(new Uri("http://localhost/upload/session123"), chunk);
        var response = await client.UploadFinalizeAsync(request);

        Assert.Equal("upload, finalize", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
        Assert.Equal("1024", handler.LastRequestHeaders.GetValues(ResumableUploadClient.OffsetHeaderName).FirstOrDefault());
        Assert.NotNull(response);
        Assert.Equal(2048, response.CommittedOffset);
        Assert.Equal(ResumableUploadClient.FinalStatusValue, response.Status);
        Assert.True(response.IsFinal);
        Assert.NotNull(response.ResponseBody);
        Assert.Equal("completed", response.ResponseBody.Name);
    }

    [Fact]
    public async Task QueryOffsetAsync_SendsHeaders()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "512");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var request = new ResumableUploadRequest(new Uri("http://localhost/upload/session123"));
        var response = await client.QueryOffsetAsync(request);

        Assert.Equal("query", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
        Assert.False(handler.LastRequestHeaders.Contains(ResumableUploadClient.OffsetHeaderName));
        Assert.NotNull(response);
        Assert.Equal(512, response.CommittedOffset);
        Assert.Equal(ResumableUploadClient.ActiveStatusValue, response.Status);
        Assert.Null(response.ResponseBody);
    }

    [Fact]
    public async Task FinalizeAsync_SendsHeaders_WithoutOffsetHeader()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "4096");
        handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.FinalStatusValue);
        handler.ResponseBody = "{\"name\":\"done\"}";

        var request = new ResumableUploadRequest(new Uri("http://localhost/upload/session123"));
        var response = await client.FinalizeAsync(request);

        Assert.Equal("finalize", handler.LastRequestHeaders.GetValues(ResumableUploadClient.CommandHeaderName).FirstOrDefault());
        Assert.False(handler.LastRequestHeaders.Contains(ResumableUploadClient.OffsetHeaderName));
        Assert.NotNull(response);
        Assert.Equal(4096, response.CommittedOffset);
        Assert.True(response.IsFinal);
        Assert.NotNull(response.ResponseBody);
    }

    [Fact]
    public async Task Error_PropagatesRpcException()
    {
        var (client, handler) = CreateClientAndHandler();
        handler.StatusCode = HttpStatusCode.Unauthorized;

        var request = new SimpleRequest { Name = "test" };
        var ex = await Assert.ThrowsAsync<RpcException>(async () => await client.StartAsync(request));
        Assert.Equal(StatusCode.Unauthenticated, ex.StatusCode);
    }

    [Fact]
    public async Task StartAsync_ValidSameOriginAndPlaintextLoopbackAlias_Succeed()
    {
        using var httpsScope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        httpsScope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "https://origin-a.example/upload?upload_id=private123");
        httpsScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var httpsResponse = await httpsScope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync;
        Assert.Equal(new Uri("https://origin-a.example/upload?upload_id=private123"), httpsResponse.UploadUri);

        using var semicolonScope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        semicolonScope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "https://origin-a.example/upload;v=2?a=1;b=2");
        semicolonScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var semicolonResponse = await semicolonScope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync;
        Assert.Equal(new Uri("https://origin-a.example/upload;v=2?a=1;b=2"), semicolonResponse.UploadUri);

        using var httpScope = CreateClientScope("http://localhost:8080/", ChannelCredentials.Insecure);
        httpScope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "http://127.0.0.1:8080/upload?id=session-1");
        httpScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var httpResponse = await httpScope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync;
        Assert.Equal(new Uri("http://127.0.0.1:8080/upload?id=session-1"), httpResponse.UploadUri);

        using var httpsLoopbackScope = CreateClientScope("https://localhost:8443/", ChannelCredentials.SecureSsl);
        httpsLoopbackScope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, "https://127.0.0.1:8443/upload?id=session-1");
        httpsLoopbackScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            httpsLoopbackScope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync);
        Assert.DoesNotContain("session-1", ex.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_MissingUploadUrlHeader_ThrowsInvalidOperationException()
    {
        using var scope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        scope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync);
    }

    [Fact]
    public void StartUploadResponse_FromResponseHeaders_DuplicateMetadataEntries_ThrowsRedactedInvalidOperationException()
    {
        var headers = new Metadata
        {
            { ResumableUploadClient.UploadUrlHeaderName, "https://origin-a.example/upload/one?upload_id=private123" },
            { "x-goog-upload-url", "https://origin-a.example/upload/two?upload_id=private123" },
            { ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue }
        };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            StartUploadResponse.FromResponseHeaders(headers, new Uri("https://origin-a.example/")));
        Assert.DoesNotContain("private123", ex.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", ex.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://origin-b.example/upload/1?upload_id=private123", "https://origin-a.example/upload/2?upload_id=private123")]
    [InlineData("https://origin-a.example", "https://origin-b.example")]
    public async Task StartAsync_DuplicateCrossOriginOrPathlessHttpUploadUrlHeaders_ThrowsRedactedInvalidOperationException(
        string firstUrl, string secondUrl)
    {
        using var scope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        scope.Handler.ExtraResponseHeaders.Add(new KeyValuePair<string, string>(ResumableUploadClient.UploadUrlHeaderName, firstUrl));
        scope.Handler.ExtraResponseHeaders.Add(new KeyValuePair<string, string>("x-goog-upload-url", secondUrl));
        scope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync);
        string text = ex.ToString();
        Assert.DoesNotContain("private123", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/upload/session-1")]
    [InlineData("//origin-b.example/upload")]
    [InlineData("ftp://origin-a.example/upload?upload_id=private123")]
    [InlineData("https://user:pass@origin-a.example/upload?id=session-1")]
    [InlineData("http://origin-a.example/upload?upload_id=private123")]
    [InlineData("https://origin-b.example/upload?upload_id=private123")]
    public async Task StartAsync_InvalidOrCrossOriginUploadUrl_ThrowsRedactedInvalidOperationException(string uploadUrl)
    {
        using var scope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        scope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, uploadUrl);
        scope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync);
        string text = ex.ToString();
        Assert.DoesNotContain("user:pass", text, StringComparison.Ordinal);
        Assert.DoesNotContain("session-1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("private123", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://origin-b.example/upload?upload_id=private123")]
    public async Task StartAsync_ServiceUnavailableWithMissingOrInvalidUploadUrl_PreservesRpcException(string uploadUrl)
    {
        using var scope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        scope.Handler.StatusCode = HttpStatusCode.ServiceUnavailable;
        if (uploadUrl is not null)
        {
            scope.Handler.ResponseHeaders.Add(ResumableUploadClient.UploadUrlHeaderName, uploadUrl);
        }

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            scope.Client.StartAsync(new SimpleRequest { Name = "test" }).ResponseAsync);
        Assert.Equal(StatusCode.Unavailable, ex.StatusCode);
    }

    [Theory]
    [InlineData("https://origin-b.example/upload?upload_id=private123")]
    [InlineData("http://origin-a.example/upload?upload_id=private123")]
    [InlineData("ftp://origin-a.example/upload?upload_id=private123")]
    [InlineData("https://user:pass@origin-a.example/upload?id=session-1")]
    public void StartedCommands_InvalidOrCrossOriginUri_ThrowSynchronouslyWithoutAuthOrHttp(string uploadUriString)
    {
        using var scope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl, trackAuth: true);
        var uploadUri = new Uri(uploadUriString, UriKind.Absolute);
        var chunk = new ResumableUploadChunk(new byte[16], bufferOffset: 0, count: 16, uploadOffset: 0);
        var chunkRequest = new ResumableUploadRequest(uploadUri, chunk);
        var controlRequest = new ResumableUploadRequest(uploadUri);

        foreach (var ex in new[]
        {
            Assert.Throws<InvalidOperationException>(() => scope.Client.QueryOffsetAsync(controlRequest)),
            Assert.Throws<InvalidOperationException>(() => scope.Client.UploadChunkAsync(chunkRequest)),
            Assert.Throws<InvalidOperationException>(() => scope.Client.UploadFinalizeAsync(chunkRequest)),
            Assert.Throws<InvalidOperationException>(() => scope.Client.FinalizeAsync(controlRequest))
        })
        {
            string text = ex.ToString();
            Assert.DoesNotContain("user:pass", text, StringComparison.Ordinal);
            Assert.DoesNotContain("session-1", text, StringComparison.Ordinal);
            Assert.DoesNotContain("private123", text, StringComparison.Ordinal);
            Assert.DoesNotContain("/upload", text, StringComparison.Ordinal);
        }

        Assert.Equal(0, scope.AuthCallCount);
        Assert.Equal(0, scope.Handler.RequestCount);
    }

    [Fact]
    public async Task StartedCommands_ValidSameOriginAndPlaintextLoopbackAlias_Succeed()
    {
        using var httpsScope = CreateClientScope("https://origin-a.example/", ChannelCredentials.SecureSsl);
        httpsScope.Handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "16");
        httpsScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.FinalStatusValue);
        httpsScope.Handler.ResponseBody = "{\"name\":\"ok\"}";

        var httpsUri = new Uri("https://origin-a.example/upload?upload_id=private123");
        var chunk = new ResumableUploadChunk(new byte[16], bufferOffset: 0, count: 16, uploadOffset: 0);
        Assert.Equal(16, (await httpsScope.Client.QueryOffsetAsync(new ResumableUploadRequest(httpsUri)).ResponseAsync).CommittedOffset);
        Assert.Equal(16, (await httpsScope.Client.UploadChunkAsync(new ResumableUploadRequest(httpsUri, chunk)).ResponseAsync).CommittedOffset);
        Assert.True((await httpsScope.Client.UploadFinalizeAsync(new ResumableUploadRequest(httpsUri, chunk)).ResponseAsync).IsFinal);
        Assert.True((await httpsScope.Client.FinalizeAsync(new ResumableUploadRequest(httpsUri)).ResponseAsync).IsFinal);

        using var httpScope = CreateClientScope("http://localhost:8080/", ChannelCredentials.Insecure);
        httpScope.Handler.ResponseHeaders.Add(ResumableUploadClient.SizeReceivedHeaderName, "16");
        httpScope.Handler.ResponseHeaders.Add(ResumableUploadClient.StatusHeaderName, ResumableUploadClient.ActiveStatusValue);

        var loopbackUri = new Uri("http://127.0.0.1:8080/upload?id=session-1");
        var loopbackResponse = await httpScope.Client.QueryOffsetAsync(new ResumableUploadRequest(loopbackUri)).ResponseAsync;
        Assert.Equal(16, loopbackResponse.CommittedOffset);
    }

    private static ClientScope CreateClientScope(string endpoint, ChannelCredentials credentials, bool trackAuth = false)
    {
        var descriptor = CreateResumableUploadMethodDescriptor();
        var apiMetadata = new ApiMetadata("google.showcase.v1beta1", new[] { descriptor.File });
        return new ClientScope(apiMetadata, endpoint, credentials, trackAuth);
    }

    private sealed class ClientScope : IDisposable
    {
        public FakeHttpMessageHandler Handler { get; }
        public HttpClient HttpClient { get; }
        public ResumableUploadClient<SimpleRequest, SimpleResponse> Client { get; }
        public int AuthCallCount { get; private set; }

        public ClientScope(ApiMetadata apiMetadata, string endpoint, ChannelCredentials credentials, bool trackAuth)
        {
            Handler = new FakeHttpMessageHandler();
            HttpClient = new HttpClient(Handler, disposeHandler: false) { BaseAddress = new Uri(endpoint) };
            var serviceCollection = RestServiceCollection.Create(apiMetadata);
            var effectiveCredentials = trackAuth
                ? ChannelCredentials.Create(credentials, CallCredentials.FromInterceptor((_, metadata) =>
                {
                    AuthCallCount++;
                    metadata.Add("authorization", "Bearer interceptor-token");
                    return Task.CompletedTask;
                }))
                : credentials;
            var channel = new RestChannel(serviceCollection, endpoint, effectiveCredentials, GrpcChannelOptions.Empty, HttpClient);
            Client = new ResumableUploadClient<SimpleRequest, SimpleResponse>((RestCallInvoker) channel.CreateCallInvoker(), s_originalMethod);
        }

        public void Dispose()
        {
            HttpClient.Dispose();
            Handler.Dispose();
        }
    }

    private class FakeHttpMessageHandler : HttpMessageHandler
    {
        internal Dictionary<string, string> ResponseHeaders { get; } = new Dictionary<string, string>();
        internal List<KeyValuePair<string, string>> ExtraResponseHeaders { get; } = new List<KeyValuePair<string, string>>();
        internal string ResponseBody { get; set; } = "";
        internal HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
        internal HttpRequestHeaders LastRequestHeaders { get; private set; }
        internal int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            LastRequestHeaders = request.Headers;
            var response = new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(ResponseBody)
            };

            foreach (var kvp in ResponseHeaders)
            {
                response.Headers.TryAddWithoutValidation(kvp.Key, kvp.Value);
            }
            foreach (var kvp in ExtraResponseHeaders)
            {
                response.Headers.TryAddWithoutValidation(kvp.Key, kvp.Value);
            }

            return Task.FromResult(response);
        }
    }
}
