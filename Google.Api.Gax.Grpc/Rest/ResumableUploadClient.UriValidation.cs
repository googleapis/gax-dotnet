/*
 * Copyright 2026 Google LLC
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using Google.Apis.Util;
using System;

namespace Google.Api.Gax.Grpc.Rest;

internal static partial class ResumableUploadClient
{
    internal static Uri ParseStartUploadUri(string rawUploadUrl, Uri expectedBaseAddress = null)
    {
        if (string.IsNullOrEmpty(rawUploadUrl) ||
            !Uri.TryCreate(rawUploadUrl, UriKind.Absolute, out Uri uploadUri))
        {
            throw new InvalidOperationException("The upload session response did not contain a valid upload URI.");
        }

        ValidateUploadUri(uploadUri, expectedBaseAddress);
        return uploadUri;
    }

    internal static void ValidateUploadUri(Uri uri, Uri expectedBaseAddress = null)
    {
        if (GetUploadUriValidationError(uri, expectedBaseAddress) is string error)
        {
            throw new InvalidOperationException(error);
        }
    }

    internal static void ValidateUploadUriArgument(Uri uri, string paramName)
    {
        if (GetUploadUriValidationError(uri, expectedBaseAddress: null) is string error)
        {
            throw new ArgumentException(error, paramName);
        }
    }

    private static string GetUploadUriValidationError(Uri uri, Uri expectedBaseAddress)
    {
        if (uri is null ||
            !UriUtilities.IsHttpOrHttpsScheme(uri) ||
            string.IsNullOrEmpty(uri.Host) ||
            uri.Port <= 0 ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return "The upload URI must be an absolute HTTP or HTTPS URI without user information.";
        }

        if (expectedBaseAddress is not null && !AreEquivalentOrigin(expectedBaseAddress, uri))
        {
            return $"The upload URI origin '{UriUtilities.FormatOrigin(uri)}' does not match the expected origin '{UriUtilities.FormatOrigin(expectedBaseAddress)}'.";
        }

        return null;
    }

    internal static bool AreEquivalentOrigin(Uri expectedBase, Uri candidate) =>
        UriUtilities.AreSameOrigin(expectedBase, candidate) ||
        (expectedBase is not null &&
         candidate is not null &&
         expectedBase.IsAbsoluteUri &&
         candidate.IsAbsoluteUri &&
         string.Equals(expectedBase.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
         string.Equals(candidate.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
         expectedBase.Port > 0 &&
         expectedBase.Port == candidate.Port &&
         IsLoopbackHost(expectedBase.IdnHost) &&
         IsLoopbackHost(candidate.IdnHost));

    private static bool IsLoopbackHost(string idnHost) =>
        string.Equals(idnHost, "localhost", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(idnHost, "127.0.0.1", StringComparison.Ordinal) ||
        string.Equals(idnHost, "::1", StringComparison.Ordinal) ||
        string.Equals(idnHost, "[::1]", StringComparison.Ordinal);
}
