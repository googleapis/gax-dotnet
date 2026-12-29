/*
 * Copyright 2025 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Google.Api.Gax.Grpc.Tests;
using Google.Api.Gax.Testing;
using Google.Protobuf;
using Grpc.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Google.Api.Gax.Grpc.Gcp.Tests;

public class GcpCallInvokerTest
{
    private static readonly ServiceMetadata s_serviceMetadata = TestServiceMetadata.TestService;
    private const string Target = "test.googleapis.com";
    private static readonly ChannelCredentials s_credentials = ChannelCredentials.Insecure;
    private static readonly GrpcChannelOptions s_options = GrpcChannelOptions.Empty;

    private const string BindMethodName = "/test.v1.TestService/BindMethod";
    private const string BoundMethodName = "/test.v1.TestService/BoundMethod";
    private const string BindAndBoundMethodName = "/test.v1.TestService/BindAndBoundMethod";
    private const string BoundAndUnbindMethodName = "/test.v1.TestService/BoundAndUnbindMethod";
    private const string UnbindMethodName = "/test.v1.TestService/UnbindMethod";

    private static readonly Method<SimpleRequest, SimpleResponse> s_bindMethod = NewMethod("BindMethod");
    private static readonly Method<SimpleRequest, SimpleResponse> s_boundMethod = NewMethod("BoundMethod");
    private static readonly Method<SimpleRequest, SimpleResponse> s_bindAndBoundMethod = NewMethod("BindAndBoundMethod");
    private static readonly Method<SimpleRequest, SimpleResponse> s_boundAndUnbindMethod = NewMethod("BoundAndUnbindMethod");
    private static readonly Method<SimpleRequest, SimpleResponse> s_unbindMethod = NewMethod("UnbindMethod");

    private static Method<SimpleRequest, SimpleResponse> NewMethod(string methodName) =>
        new Method<SimpleRequest, SimpleResponse>(MethodType.Unary, "test.v1.TestService", methodName, Marshallers.Create(pb => pb.ToByteArray(), SimpleRequest.Parser.ParseFrom), Marshallers.Create(pb => pb.ToByteArray(), SimpleResponse.Parser.ParseFrom));

    private static readonly ApiConfig s_apiConfig = new ApiConfig
    {
        ChannelPool = new ChannelPoolConfig { MaxSize = 10, MaxConcurrentStreamsLowWatermark = 1 },
        Method =
        {
            new MethodConfig { Name = { BindMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Bind, AffinityKey = "name" } },
            new MethodConfig { Name = { BoundMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Bound, AffinityKey = "name" } },
            new MethodConfig { Name = { BindAndBoundMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Bind, AffinityKey = "name" } },
            new MethodConfig { Name = { BindAndBoundMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Bound, AffinityKey = "name" } },
            new MethodConfig { Name = { BoundAndUnbindMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Bound, AffinityKey = "name" } },
            new MethodConfig { Name = { BoundAndUnbindMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Unbind, AffinityKey = "name" } },
            new MethodConfig { Name = { UnbindMethodName }, Affinity = new AffinityConfig { Command = AffinityConfig.Types.Command.Unbind, AffinityKey = "name" } },
        }
    };

    [Fact]
    public async Task BindOnly_UsesAvailableChannel()
    {
        // Arrange
        var fakeAdapter = new FakeGrpcAdapter();
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var key = "testKey1";
        var request = new SimpleRequest { Name = key };

        // Act
        await invoker.AsyncUnaryCall(s_bindMethod, null, default, request).ResponseAsync;

        // Assert
        Assert.Single(fakeAdapter.CreatedChannels);
        var channel = fakeAdapter.CreatedChannels[0];
        var bindCall = Assert.Single(channel.CallInvoker.Calls);
        Assert.Equal(s_bindMethod, bindCall.Method);
    }

    [Fact]
    public async Task BindAndBound_DiffRpc_SameAffinity_ReusesChannel()
    {
        // Arrange
        var fakeAdapter = new FakeGrpcAdapter();
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var key = "sharedKey1";
        var bindRequest = new SimpleRequest { Name = key };
        var boundRequest = new SimpleRequest { Name = key };

        // Act 1: Bind
        await invoker.AsyncUnaryCall(s_bindMethod, null, default, bindRequest).ResponseAsync;
        var bindChannel = fakeAdapter.CreatedChannels.Last();

        // Act 2: Bound
        await invoker.AsyncUnaryCall(s_boundMethod, null, default, boundRequest).ResponseAsync;
        var boundChannel = fakeAdapter.CreatedChannels.Last();

        // Assert
        Assert.Single(fakeAdapter.CreatedChannels);
        Assert.Same(bindChannel, boundChannel);
        Assert.Equal(s_bindMethod, bindChannel.CallInvoker.Calls[0].Method);
        Assert.Equal(s_boundMethod, bindChannel.CallInvoker.Calls[1].Method);
    }

    [Fact]
    public async Task BindAndBound_DiffRpc_DiffAffinity_NewChannel()
    {
        // Arrange
        var scheduler = new FakeScheduler();
        var fakeAdapter = new FakeGrpcAdapter(scheduler);
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var nonSharedKeyBound1 = "nonSharedKey1";
        var nonSharedKeyBound2 = "nonSharedKey2";

        // Important to have the TimeDelayMs set here to make sure we mimic a long running task.
        var bindRequest = new SimpleRequest { Name = nonSharedKeyBound1, TimeDelayMs = 5000 };
        var boundRequest = new SimpleRequest { Name = nonSharedKeyBound2, TimeDelayMs = 5000 };

        // Bind and Bound RPCs need to run in parallel to be able to create a new Channel each based on the MaxConcurrentStreamsLowWatermark setting.
        Task task1 = invoker.AsyncUnaryCall(s_bindMethod, null, default, bindRequest).ResponseAsync;
        Task task2 = invoker.AsyncUnaryCall(s_boundMethod, null, default, boundRequest).ResponseAsync;

        await scheduler.RunAsync(() => Task.WhenAll(task1, task2));

        var bindChannel = fakeAdapter.CreatedChannels.First();
        var boundChannel = fakeAdapter.CreatedChannels.Last();

        // Assert
        Assert.Equal(2, fakeAdapter.CreatedChannels.Count);
        Assert.NotEqual(bindChannel, boundChannel);
        var bindCall = Assert.Single(bindChannel.CallInvoker.Calls);
        var boundCall = Assert.Single(boundChannel.CallInvoker.Calls);
        Assert.Equal(s_bindMethod, bindCall.Method);
        Assert.Equal(s_boundMethod, boundCall.Method);
    }

    [Fact]
    public async Task BindAndBound_SameRpc_ReusesChannel()
    {
        // Arrange
        var fakeAdapter = new FakeGrpcAdapter();
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var key = "selfBoundKey1";
        var request = new SimpleRequest { Name = key };
        // Act 1: First call (binds)
        await invoker.AsyncUnaryCall(s_bindAndBoundMethod, null, default, request).ResponseAsync;
        var channel1 = fakeAdapter.CreatedChannels.Last();
        // Act 2: Second call (should use bound channel)
        await invoker.AsyncUnaryCall(s_bindAndBoundMethod, null, default, request).ResponseAsync;
        var channel2 = fakeAdapter.CreatedChannels.Last();
        // Assert
        Assert.Single(fakeAdapter.CreatedChannels);
        Assert.Same(channel1, channel2);
        Assert.Equal(2, channel1.CallInvoker.Calls.Count);
        Assert.Equal(s_bindAndBoundMethod, channel1.CallInvoker.Calls[0].Method);
        Assert.Equal(s_bindAndBoundMethod, channel1.CallInvoker.Calls[1].Method);
    }

    [Fact]
    public async Task BindAndUnbind_Success()
    {
        // Arrange
        var fakeAdapter = new FakeGrpcAdapter();
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var key = "bindUnbindKey1";
        var bindRequest = new SimpleRequest { Name = key };
        var unbindRequest = new SimpleRequest { Name = key };

        // Act 1: Bind
        await invoker.AsyncUnaryCall(s_bindMethod, null, default, bindRequest).ResponseAsync;
        var bindChannel = fakeAdapter.CreatedChannels.Last();

        // Act 2: Unbind
        await invoker.AsyncUnaryCall(s_unbindMethod, null, default, unbindRequest).ResponseAsync;

        // Assert
        Assert.Single(fakeAdapter.CreatedChannels);
        Assert.Equal(s_bindMethod, bindChannel.CallInvoker.Calls[0].Method);
        Assert.Equal(s_unbindMethod, bindChannel.CallInvoker.Calls[1].Method);
    }

    [Fact]
    public async Task BoundAndUnbind_UsesBoundChannelAndUnbinds()
    {
        // Arrange
        var scheduler = new FakeScheduler();
        var fakeAdapter = new FakeGrpcAdapter(scheduler);
        var invoker = new GcpCallInvoker(s_serviceMetadata, Target, s_credentials, s_options, s_apiConfig, fakeAdapter);
        var key1 = "boundUnbindKey1";
        var key2 = "boundUnbindKey2";

        // Bind key1 to channel 0 and key2 to channel 1 concurrently so two channels are created.
        Task bind1 = invoker.AsyncUnaryCall(s_bindMethod, null, default, new SimpleRequest { Name = key1, TimeDelayMs = 5000 }).ResponseAsync;
        Task bind2 = invoker.AsyncUnaryCall(s_bindMethod, null, default, new SimpleRequest { Name = key2, TimeDelayMs = 5000 }).ResponseAsync;
        await scheduler.RunForSecondsAsync(5);
        await Task.WhenAll(bind1, bind2);

        // Keep channel 1 busy with a long-running bound call on key2 while channel 0 is idle.
        Task busyChannel1 = invoker.AsyncUnaryCall(s_boundMethod, null, default, new SimpleRequest { Name = key2, TimeDelayMs = 5000 }).ResponseAsync;

        // BoundAndUnbind on key2 should route to its bound channel (channel 1) despite channel 0 being idle,
        // and unbind key2 upon completion while busyChannel1 is still in flight.
        Task boundAndUnbind = invoker.AsyncUnaryCall(s_boundAndUnbindMethod, null, default, new SimpleRequest { Name = key2, TimeDelayMs = 1000 }).ResponseAsync;
        await scheduler.RunForSecondsAsync(1);
        await boundAndUnbind;

        // Now that key2 is unbound and channel 1 is still busy, a subsequent Bound call for key2 should use idle channel 0.
        await invoker.AsyncUnaryCall(s_boundMethod, null, default, new SimpleRequest { Name = key2 }).ResponseAsync;

        await scheduler.RunForSecondsAsync(4);
        await busyChannel1;

        // Assert
        Assert.Equal(2, fakeAdapter.CreatedChannels.Count);
        var channel0 = fakeAdapter.CreatedChannels[0];
        var channel1 = fakeAdapter.CreatedChannels[1];

        Assert.Equal(2, channel0.CallInvoker.Calls.Count);
        Assert.Equal((s_bindMethod, key1), (channel0.CallInvoker.Calls[0].Method, channel0.CallInvoker.Calls[0].Request.Name));
        Assert.Equal((s_boundMethod, key2), (channel0.CallInvoker.Calls[1].Method, channel0.CallInvoker.Calls[1].Request.Name));

        Assert.Equal(3, channel1.CallInvoker.Calls.Count);
        Assert.Equal((s_bindMethod, key2), (channel1.CallInvoker.Calls[0].Method, channel1.CallInvoker.Calls[0].Request.Name));
        Assert.Equal((s_boundMethod, key2), (channel1.CallInvoker.Calls[1].Method, channel1.CallInvoker.Calls[1].Request.Name));
        Assert.Equal((s_boundAndUnbindMethod, key2), (channel1.CallInvoker.Calls[2].Method, channel1.CallInvoker.Calls[2].Request.Name));
    }
}

public class FakeGrpcAdapter : GrpcAdapter
{
    private readonly IScheduler _scheduler;

    public List<FakeChannel> CreatedChannels { get; } = new List<FakeChannel>();

    public FakeGrpcAdapter(IScheduler scheduler = null) : base(ApiTransports.Grpc) =>
        _scheduler = scheduler;

    private protected override ChannelBase CreateChannelImpl(ServiceMetadata serviceMetadata, string endpoint, ChannelCredentials credentials, GrpcChannelOptions options)
    {
        var channel = new FakeChannel(CreatedChannels.Count.ToString(), _scheduler);
        CreatedChannels.Add(channel);
        return channel;
    }
}

public class FakeChannel : ChannelBase
{
    public string Id { get; }
    public FakeCallInvoker CallInvoker { get; }

    public FakeChannel(string id, IScheduler scheduler = null) : base("test-" + id)
    {
        Id = id;
        CallInvoker = new FakeCallInvoker(this, scheduler);
    }

    public override CallInvoker CreateCallInvoker() => CallInvoker;
}

public class FakeCallInvoker : CallInvoker
{
    private readonly IScheduler _scheduler;

    public FakeChannel Channel { get; }
    public List<(Method<SimpleRequest, SimpleResponse> Method, SimpleRequest Request)> Calls { get; } = new List<(Method<SimpleRequest, SimpleResponse>, SimpleRequest)>();

    public FakeCallInvoker(FakeChannel channel, IScheduler scheduler = null)
    {
        Channel = channel;
        _scheduler = scheduler ?? SystemScheduler.Instance;
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options, TRequest request)
    {
        if (method is Method<SimpleRequest, SimpleResponse> srMethod && request is SimpleRequest srRequest)
        {
            Calls.Add((srMethod, srRequest));

            SimpleResponse response = new SimpleResponse();
            // For Bind methods, the key is extracted from the response's "name" field.
            // We use the request's "name" to populate this for the test.
            response.Name = srRequest.Name;

            return CreateAsyncUnaryCall(response as TResponse, srRequest.TimeDelayMs);
        }
        throw new NotSupportedException($"Method type not supported in fake: {method.Type}");
    }

    private AsyncUnaryCall<TResponse> CreateAsyncUnaryCall<TResponse>(TResponse response, int delayInMs) where TResponse : class
    {
        Task<TResponse> responseTask = delayInMs > 0
            ? DelayAndReturnAsync()
            : Task.FromResult(response);
        return new AsyncUnaryCall<TResponse>(responseTask, Task.FromResult(new Metadata()), () => Status.DefaultSuccess, () => new Metadata(), () => { });

        async Task<TResponse> DelayAndReturnAsync()
        {
            await _scheduler.Delay(TimeSpan.FromMilliseconds(delayInMs), CancellationToken.None).ConfigureAwait(false);
            return response;
        }
    }

    public override TResponse BlockingUnaryCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options, TRequest request) => throw new NotImplementedException();
    public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options) => throw new NotImplementedException();
    public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options) => throw new NotImplementedException();
    public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest, TResponse>(Method<TRequest, TResponse> method, string host, CallOptions options, TRequest request) => throw new NotImplementedException();
}