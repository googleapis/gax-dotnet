/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using System;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Google.Api.Gax.Tests;

public class GkePlatformDetailsTest
{
    // Static self-signed DER X.509 test certificate (CN=gax-redirect-test) compatible with both net8.0 and net462.
    private const string TestCertificateBase64 =
        "MIIDGTCCAgGgAwIBAgIUCKxQ4H50QVSeqT2FjwSPeEukc1cwDQYJKoZIhvcNAQEL" +
        "BQAwHDEaMBgGA1UEAwwRZ2F4LXJlZGlyZWN0LXRlc3QwHhcNMjYxMjE0MTkxNzQ0" +
        "WhcNMzYxMjExMTkxNzQ0WjAcMRowGAYDVQQDDBFnYXgtcmVkaXJlY3QtdGVzdDCC" +
        "ASIwDQYJKoZIhvcNAQEBBQADggEPADCCAQoCggEBAOg2GqYyMF9qmuqz3lNcP3t9" +
        "e7lWNeaTeJ+bnpY9522VDluK9dzyvbIzfFJ5wpnMg0AWgMYd/f5DF56lTFZvp9pC" +
        "B1LV36GjMTqUaR/Zu6uiW9UOSaWud3h+ZO0M/X94SNgrcpQ9WA8NE5g+M1xd/5yl" +
        "OZrw4v+2AaGxpDYWudaHQNv9cVjwIqfs8hgw57veHp/AAyD2U4JvxNeMoGfZ0H+P" +
        "5cp+jFiTRmh+x/t+kzL5dplsqoTLXX3loxIpCI8jDqEdEzDCzUk/kOMOXnzkxu8W" +
        "5wHMzk8t3l5NRloREwc4pZSLQw57rBHipgY28AVBbjgoZH1P8Bm/6ldEfsx+8OkC" +
        "AwEAAaNTMFEwHQYDVR0OBBYEFCIQfJyROk3nk2w21VHbeX8095pRMB8GA1UdIwQY" +
        "MBaAFCIQfJyROk3nk2w21VHbeX8095pRMA8GA1UdEwEB/wQFMAMBAf8wDQYJKoZI" +
        "hvcNAQELBQADggEBAAiGKNyYZQFtY3ex4p3QF+nGfM91rDG03K9fisqqC5bliCfC" +
        "amJyK6snIVvtc5S6Uj4Fb+3ClpUcP1vSPj/ZJW/eekbmOLIjwDPc1UL/Oj/dRpQB" +
        "iyGnaludYi8BSfrWyA0H34aKzUmrxNa7dTlXS+0OdkAZs7I+oFYiAAlwaIjGlaa0" +
        "9BT35dzhTNLhZAAcBNfkdAfEnOhY53Vicr7bZG0fZc5KZEFzfcKxvWBD+CfLTfyJ" +
        "8QOWM+JeI0uvGKbgDCKr7ky8NDhBFtVV84yC08TiofshGfEpwlts7p74clTw339g" +
        "ABkZktUhq+oPTgkqQ/ZbReoh1bYY1xiXIh//DcM=";

    private static X509Certificate2 CreateTestCertificate() =>
        new X509Certificate2(Convert.FromBase64String(TestCertificateBase64));

    [Fact]
    public void CreateKubernetesHttpClientHandler_DisablesAutoRedirect()
    {
        using var cert = CreateTestCertificate();
        using var handler = GkePlatformDetails.CreateKubernetesHttpClientHandler(cert);

        if (handler.SupportsRedirectConfiguration)
        {
            Assert.False(handler.AllowAutoRedirect);
        }
    }

    [Fact]
    public void CreateKubernetesHttpClientHandler_NullCertificate_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => GkePlatformDetails.CreateKubernetesHttpClientHandler(null));
    }

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task LoadKubernetesDataAsync_RedirectOnNamespace_ReturnsPartialDataWithoutPodRequest(int statusCode)
    {
        using var cert = CreateTestCertificate();
        string[] mountInfo = new[] { "mount-line-1" };
        using var handler = new RecordingHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage((HttpStatusCode) statusCode)
            {
                Content = new StringContent("<html><body>Redirect</body></html>", Encoding.UTF8, "text/html")
            };
            response.Headers.TryAddWithoutValidation("Location", "https://origin-b.example/api/v1/namespaces/default");
            return response;
        });

        var result = await GkePlatformDetails.LoadKubernetesDataAsync(
            "https://kubernetes.example/api/v1",
            "default",
            "test-pod",
            "test-k8s-token",
            cert,
            mountInfo,
            () => new HttpClient(handler, disposeHandler: false));

        Assert.NotNull(result);
        Assert.Equal("test-pod", result.PodName);
        Assert.Equal("default", result.NamespaceName);
        Assert.Same(mountInfo, result.MountInfo);
        Assert.Null(result.NamespaceJson);
        Assert.Null(result.PodJson);

        var recordedRequest = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, recordedRequest.Method);
        Assert.Equal("https://kubernetes.example/api/v1/namespaces/default", recordedRequest.RequestUri.ToString());
        Assert.Equal("Bearer test-k8s-token", recordedRequest.Headers["Authorization"]);
    }

    [Fact]
    public async Task LoadKubernetesDataAsync_ValidResponses_PopulatesNamespaceAndPodJson()
    {
        using var cert = CreateTestCertificate();
        string[] mountInfo = new[] { "mount-line-1" };
        const string namespaceJson = "{\"kind\":\"Namespace\"}";
        const string podJson = "{\"kind\":\"Pod\"}";
        using var handler = new RecordingHttpMessageHandler(request =>
        {
            string body = request.RequestUri.AbsolutePath.EndsWith("/pods/test-pod", StringComparison.Ordinal)
                ? podJson
                : namespaceJson;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        });

        var result = await GkePlatformDetails.LoadKubernetesDataAsync(
            "https://kubernetes.example/api/v1",
            "default",
            "test-pod",
            "test-k8s-token",
            cert,
            mountInfo,
            () => new HttpClient(handler, disposeHandler: false));

        Assert.NotNull(result);
        Assert.Equal("test-pod", result.PodName);
        Assert.Equal("default", result.NamespaceName);
        Assert.Same(mountInfo, result.MountInfo);
        Assert.Equal(namespaceJson, result.NamespaceJson);
        Assert.Equal(podJson, result.PodJson);

        Assert.Equal(2, handler.Requests.Count);
        foreach (var recordedRequest in handler.Requests)
        {
            Assert.Equal("Bearer test-k8s-token", recordedRequest.Headers["Authorization"]);
        }
    }
}
