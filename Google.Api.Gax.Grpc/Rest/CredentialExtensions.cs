/*
 * Copyright 2020 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Grpc.Core;
using System;
using System.Collections.Generic;

namespace Google.Api.Gax.Grpc.Rest
{
    /// <summary>
    /// Validated REST channel credentials extracted from <see cref="ChannelCredentials"/>.
    /// </summary>
    internal readonly struct RestChannelCredentials
    {
        internal RestChannelCredentials(bool isSecure, AsyncAuthInterceptor authInterceptor)
        {
            IsSecure = isSecure;
            AuthInterceptor = authInterceptor;
        }

        internal bool IsSecure { get; }
        internal AsyncAuthInterceptor AuthInterceptor { get; }
    }

    /// <summary>
    /// Methods to convert ChannelCredentials and CallCredentials into AsyncAuthInterceptors,
    /// so we can ask them to populate auth headers.
    /// </summary>
    internal static class CredentialExtensions
    {
        /// <summary>
        /// Validates the given channel credentials and extracts whether the channel requires TLS
        /// along with any auth interceptor.
        /// </summary>
        /// <param name="credentials">The channel credentials to convert.</param>
        internal static RestChannelCredentials ToRestChannelCredentials(this ChannelCredentials credentials)
        {
            GaxPreconditions.CheckNotNull(credentials, nameof(credentials));
            var configurator = new RestChannelCredentialsConfigurator();
            credentials.InternalPopulateConfiguration(configurator, state: null);
            if (!configurator.IsSecure.HasValue)
            {
                throw new InvalidOperationException(
                    $"Unsupported channel credentials type '{credentials.GetType().FullName}' for RestGrpcAdapter.");
            }
            return new RestChannelCredentials(configurator.IsSecure.Value, configurator.AuthInterceptor);
        }

        /// <summary>
        /// Returns the async auth interceptor derived from the given call credentials.
        /// </summary>
        /// <param name="credentials">The call credentials to convert.</param>
        internal static AsyncAuthInterceptor ToAsyncAuthInterceptor(this CallCredentials credentials)
        {
            GaxPreconditions.CheckNotNull(credentials, nameof(credentials));
            var configurator = new RestCallCredentialsConfigurator();
            credentials.InternalPopulateConfiguration(configurator, state: null);
            if (configurator.Interceptor is null)
            {
                throw new InvalidOperationException(
                    $"Unsupported call credentials type '{credentials.GetType().FullName}' for RestGrpcAdapter.");
            }
            return configurator.Interceptor;
        }

        private sealed class RestChannelCredentialsConfigurator : ChannelCredentialsConfiguratorBase
        {
            internal bool? IsSecure { get; private set; }
            internal AsyncAuthInterceptor AuthInterceptor { get; private set; }

            public override void SetCompositeCredentials(object state, ChannelCredentials channelCredentials, CallCredentials callCredentials)
            {
                channelCredentials.InternalPopulateConfiguration(this, state);
                if (!IsSecure.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Unsupported channel credentials type '{channelCredentials.GetType().FullName}' for RestGrpcAdapter.");
                }
                if (!IsSecure.Value)
                {
                    throw new InvalidOperationException("CallCredentials cannot be composed with insecure channel credentials.");
                }
                if (AuthInterceptor is not null)
                {
                    throw new NotSupportedException("Composite credentials are not supported.");
                }
                AuthInterceptor = callCredentials.ToAsyncAuthInterceptor();
            }

            public override void SetInsecureCredentials(object state) =>
                IsSecure = false;

            public override void SetSslCredentials(object state, string rootCertificates, KeyCertificatePair keyCertificatePair, VerifyPeerCallback verifyPeerCallback)
            {
                if (!string.IsNullOrEmpty(rootCertificates) || keyCertificatePair is not null || verifyPeerCallback is not null)
                {
                    throw new InvalidOperationException(
                        "SslCredentials with custom root certificates, client key certificate pairs, or peer verification callbacks are not supported by RestGrpcAdapter.");
                }
                IsSecure = true;
            }
        }

        private sealed class RestCallCredentialsConfigurator : CallCredentialsConfiguratorBase
        {
            internal AsyncAuthInterceptor Interceptor { get; private set; }

            public override void SetAsyncAuthInterceptorCredentials(object state, AsyncAuthInterceptor interceptor)
            {
                Interceptor = interceptor;
            }

            public override void SetCompositeCredentials(object state, IReadOnlyList<CallCredentials> credentials) =>
                throw new NotSupportedException("Composite credentials are not supported");
        }
    }
}
