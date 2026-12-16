/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Grpc.Core;
using System;
using System.Threading.Tasks;
using Xunit;

namespace Google.Api.Gax.Grpc.Rest.Tests;

public class CredentialExtensionsTest
{
    private static readonly AsyncAuthInterceptor s_dummyInterceptor = (_, _) => Task.CompletedTask;

    [Fact]
    public void ToRestChannelCredentials_Null_ThrowsArgumentNullException()
    {
        ChannelCredentials credentials = null;
        var ex = Assert.Throws<ArgumentNullException>(() => credentials.ToRestChannelCredentials());
        Assert.Equal("credentials", ex.ParamName);
    }

    [Fact]
    public void ToAsyncAuthInterceptor_Null_ThrowsArgumentNullException()
    {
        CallCredentials credentials = null;
        var ex = Assert.Throws<ArgumentNullException>(() => credentials.ToAsyncAuthInterceptor());
        Assert.Equal("credentials", ex.ParamName);
    }

    [Fact]
    public void ToRestChannelCredentials_DefaultSslCredentials_ReturnsSecureWithoutInterceptor()
    {
        foreach (var credentials in new[] { ChannelCredentials.SecureSsl, new SslCredentials(), new SslCredentials("") })
        {
            var result = credentials.ToRestChannelCredentials();
            Assert.True(result.IsSecure);
            Assert.Null(result.AuthInterceptor);
        }
    }

    [Theory]
    [InlineData("pem")]
    [InlineData("   ")]
    public void ToRestChannelCredentials_SslCredentialsWithRootCertificates_ThrowsInvalidOperationException(string rootCertificates)
    {
        var credentials = new SslCredentials(rootCertificates);
        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_SslCredentialsWithKeyCertificatePair_ThrowsInvalidOperationException()
    {
        var credentials = new SslCredentials(null, new KeyCertificatePair("", ""), null);
        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_SslCredentialsWithVerifyPeerCallback_ThrowsInvalidOperationException()
    {
        var credentials = new SslCredentials(null, null, _ => true);
        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_Insecure_ReturnsInsecureWithoutInterceptor()
    {
        var result = ChannelCredentials.Insecure.ToRestChannelCredentials();
        Assert.False(result.IsSecure);
        Assert.Null(result.AuthInterceptor);
    }

    [Fact]
    public void ToRestChannelCredentials_CompositeWithSecureSsl_ReturnsSecureWithInterceptor()
    {
        var callCredentials = CallCredentials.FromInterceptor(s_dummyInterceptor);
        var credentials = ChannelCredentials.Create(ChannelCredentials.SecureSsl, callCredentials);

        var result = credentials.ToRestChannelCredentials();
        Assert.True(result.IsSecure);
        Assert.Same(s_dummyInterceptor, result.AuthInterceptor);
    }

    [Fact]
    public void ToRestChannelCredentials_CompositeWithCustomSsl_ThrowsInvalidOperationException()
    {
        var callCredentials = CallCredentials.FromInterceptor(s_dummyInterceptor);
        var credentials = ChannelCredentials.Create(new SslCredentials("pem"), callCredentials);

        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_CompositeWithInsecure_ThrowsInvalidOperationException()
    {
        var callCredentials = CallCredentials.FromInterceptor(s_dummyInterceptor);
        var credentials = ChannelCredentials.Create(ChannelCredentials.Insecure, callCredentials);

        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_NestedCompositeChannelCredentials_ThrowsNotSupportedException()
    {
        var c1 = CallCredentials.FromInterceptor(s_dummyInterceptor);
        var c2 = CallCredentials.FromInterceptor((_, _) => Task.CompletedTask);
        var credentials = ChannelCredentials.Create(
            ChannelCredentials.Create(ChannelCredentials.SecureSsl, c1),
            c2);

        Assert.Throws<NotSupportedException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToAsyncAuthInterceptor_ValidCallCredentials_ReturnsInterceptor()
    {
        var callCredentials = CallCredentials.FromInterceptor(s_dummyInterceptor);
        Assert.Same(s_dummyInterceptor, callCredentials.ToAsyncAuthInterceptor());
    }

    [Fact]
    public void ToAsyncAuthInterceptor_ComposedCallCredentials_ThrowsNotSupportedException()
    {
        var c1 = CallCredentials.FromInterceptor(s_dummyInterceptor);
        var c2 = CallCredentials.FromInterceptor((_, _) => Task.CompletedTask);
        var composed = CallCredentials.Compose(c1, c2);

        Assert.Throws<NotSupportedException>(() => composed.ToAsyncAuthInterceptor());
        Assert.Throws<NotSupportedException>(() =>
            ChannelCredentials.Create(ChannelCredentials.SecureSsl, composed).ToRestChannelCredentials());
    }

    [Fact]
    public void ToRestChannelCredentials_UnrecognizedChannelCredentials_ThrowsInvalidOperationException()
    {
        var credentials = new NoOpChannelCredentials();
        Assert.Throws<InvalidOperationException>(() => credentials.ToRestChannelCredentials());
    }

    [Fact]
    public void ToAsyncAuthInterceptor_UnrecognizedCallCredentials_ThrowsInvalidOperationException()
    {
        var credentials = new NoOpCallCredentials();
        Assert.Throws<InvalidOperationException>(() => credentials.ToAsyncAuthInterceptor());
    }

    private sealed class NoOpChannelCredentials : ChannelCredentials
    {
        public override void InternalPopulateConfiguration(ChannelCredentialsConfiguratorBase configurator, object state)
        {
        }
    }

    private sealed class NoOpCallCredentials : CallCredentials
    {
        public override void InternalPopulateConfiguration(CallCredentialsConfiguratorBase configurator, object state)
        {
        }
    }
}
