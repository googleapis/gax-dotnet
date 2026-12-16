/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Grpc.Core;
using System;
using Xunit;

namespace Google.Api.Gax.Grpc.Rest.Tests;

public class ResumableUploadClientUriValidationTest
{
    [Fact]
    public void GetHeaderValue_NullMissingSingleAndDuplicate()
    {
        Assert.Null(ResumableUploadClient.GetHeaderValue(null, ResumableUploadClient.UploadUrlHeaderName));

        var emptyHeaders = new Metadata();
        Assert.Null(ResumableUploadClient.GetHeaderValue(emptyHeaders, ResumableUploadClient.UploadUrlHeaderName));

        var singleHeaders = new Metadata
        {
            { "x-goog-upload-url", "https://origin-a.example/upload/session-1" }
        };
        Assert.Equal(
            "https://origin-a.example/upload/session-1",
            ResumableUploadClient.GetHeaderValue(singleHeaders, ResumableUploadClient.UploadUrlHeaderName));

        var duplicateHeaders = new Metadata
        {
            { ResumableUploadClient.UploadUrlHeaderName, "https://origin-a.example/upload/one" },
            { "x-goog-upload-url", "https://origin-a.example/upload/two" }
        };
        Assert.Throws<InvalidOperationException>(() =>
            ResumableUploadClient.GetHeaderValue(duplicateHeaders, ResumableUploadClient.UploadUrlHeaderName));
    }

    [Theory]
    [InlineData("https://origin-a.example/", "HTTPS://ORIGIN-A.EXAMPLE:443/v1", true)]
    [InlineData("http://origin-a.example/", "http://origin-a.example:80/v1", true)]
    [InlineData("http://localhost:8080/", "http://127.0.0.1:8080/upload", true)]
    [InlineData("http://localhost:8080/", "http://[::1]:8080/upload", true)]
    [InlineData("http://127.0.0.1:8080/", "http://[::1]:8080/upload", true)]
    [InlineData("http://localhost:8080/", "http://127.0.0.1:8081/upload", false)]
    [InlineData("https://localhost:8443/", "https://127.0.0.1:8443/upload", false)]
    [InlineData("https://localhost:8443/", "https://[::1]:8443/upload", false)]
    [InlineData("https://origin-a.example/", "https://origin-b.example/upload", false)]
    public void AreEquivalentOrigin_HandlesSameOriginAndPlaintextLoopbackAliases(
        string expectedUri, string actualUri, bool expectedResult)
    {
        var expected = new Uri(expectedUri, UriKind.Absolute);
        var actual = new Uri(actualUri, UriKind.Absolute);
        Assert.Equal(expectedResult, ResumableUploadClient.AreEquivalentOrigin(expected, actual));
    }

    [Fact]
    public void AreEquivalentOrigin_NullOrRelative_ReturnsFalse()
    {
        var absolute = new Uri("https://origin-a.example/", UriKind.Absolute);
        var relative = new Uri("/upload", UriKind.Relative);

        Assert.False(ResumableUploadClient.AreEquivalentOrigin(null, absolute));
        Assert.False(ResumableUploadClient.AreEquivalentOrigin(absolute, null));
        Assert.False(ResumableUploadClient.AreEquivalentOrigin(relative, absolute));
        Assert.False(ResumableUploadClient.AreEquivalentOrigin(absolute, relative));
    }

    [Fact]
    public void ValidateUploadUriAndArgument_InvalidStructure_ThrowsExpectedExceptionType()
    {
        var baseAddress = new Uri("https://origin-a.example/");

        Assert.Throws<InvalidOperationException>(() => ResumableUploadClient.ValidateUploadUri(null, baseAddress));
        var nullArgEx = Assert.Throws<ArgumentException>(() =>
            ResumableUploadClient.ValidateUploadUriArgument(null, "uploadUri"));
        Assert.Equal("uploadUri", nullArgEx.ParamName);

        foreach (var invalid in new[]
        {
            new Uri("/upload?upload_id=private123", UriKind.Relative),
            new Uri("ftp://origin-a.example/upload?upload_id=private123", UriKind.Absolute),
            new Uri("https://user:pass@origin-a.example/upload?id=session-1", UriKind.Absolute)
        })
        {
            var opEx = Assert.Throws<InvalidOperationException>(() =>
                ResumableUploadClient.ValidateUploadUri(invalid, baseAddress));
            Assert.DoesNotContain("user:pass", opEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("session-1", opEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("private123", opEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("/upload", opEx.ToString(), StringComparison.Ordinal);

            var argEx = Assert.Throws<ArgumentException>(() =>
                ResumableUploadClient.ValidateUploadUriArgument(invalid, "uploadUri"));
            Assert.Equal("uploadUri", argEx.ParamName);
            Assert.DoesNotContain("user:pass", argEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("session-1", argEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("private123", argEx.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("/upload", argEx.ToString(), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("http://origin-a.example/upload?upload_id=private123", "http://origin-a.example", "https://origin-a.example")]
    [InlineData("https://origin-b.example/upload?upload_id=private123", "https://origin-b.example", "https://origin-a.example")]
    public void ValidateUploadUri_HttpAgainstHttpsOrCrossOrigin_ThrowsRedactedOriginMessage(
        string targetUriString, string expectedTargetOrigin, string expectedBaseOrigin)
    {
        var baseAddress = new Uri("https://origin-a.example/");
        var target = new Uri(targetUriString, UriKind.Absolute);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            ResumableUploadClient.ValidateUploadUri(target, baseAddress));

        Assert.Contains(expectedTargetOrigin, ex.Message, StringComparison.Ordinal);
        Assert.Contains(expectedBaseOrigin, ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("private123", ex.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", ex.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ParseStartUploadUri_ValidUris_ReturnsUploadUri()
    {
        var expectedHttps = new Uri("https://origin-a.example/");
        Assert.Equal(
            new Uri("https://origin-a.example/upload?upload_id=private123"),
            ResumableUploadClient.ParseStartUploadUri("https://origin-a.example/upload?upload_id=private123", expectedHttps));

        Assert.Equal(
            new Uri("https://origin-a.example/upload;v=2?a=1;b=2"),
            ResumableUploadClient.ParseStartUploadUri("https://origin-a.example/upload;v=2?a=1;b=2", expectedHttps));

        Assert.Equal(
            new Uri("http://127.0.0.1:8080/upload?id=session-1"),
            ResumableUploadClient.ParseStartUploadUri("http://127.0.0.1:8080/upload?id=session-1", new Uri("http://localhost:8080/")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/upload/session")]
    [InlineData("//origin-b.example/upload")]
    [InlineData("ftp://origin-a.example/upload")]
    [InlineData("https://user:pass@origin-a.example/upload?id=session-1")]
    [InlineData("http://origin-a.example/upload?upload_id=private123")]
    [InlineData("https://origin-b.example/upload?upload_id=private123")]
    public void ParseStartUploadUri_InvalidOrMismatched_ThrowsRedactedInvalidOperationException(string rawUploadUrl)
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ResumableUploadClient.ParseStartUploadUri(rawUploadUrl, new Uri("https://origin-a.example/")));
        string text = ex.ToString();
        Assert.DoesNotContain("user:pass", text, StringComparison.Ordinal);
        Assert.DoesNotContain("session-1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("private123", text, StringComparison.Ordinal);
        Assert.DoesNotContain("/upload", text, StringComparison.Ordinal);
    }
}
