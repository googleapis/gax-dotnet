# Changelog

## [4.16.2](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.16.1...Google.Api.Gax-4.16.2) (2026-12-16)


### Bug Fixes

* add resumable upload URI validation helpers ([01e3587](https://github.com/googleapis/gax-dotnet/commit/01e358788e8b50a161d62b6ff9ad48316c0175d7))
* disable auto-redirects in Platform ([66f0ab2](https://github.com/googleapis/gax-dotnet/commit/66f0ab2907cb49ee2c790d5cad4156cbfe78a75d))
* disable auto-redirects in RestChannel ([1300bfc](https://github.com/googleapis/gax-dotnet/commit/1300bfcc00dfd643f88e332e52bec5f9e1642269))
* disable GkePlatformDetails auto-redirects ([bbf2773](https://github.com/googleapis/gax-dotnet/commit/bbf2773e95abbce5da9f4ebac5af91229e103605))
* reject per-call host overrides ([058bdc4](https://github.com/googleapis/gax-dotnet/commit/058bdc4187da2964c824741783582881401703b0))
* return generic status for 3xx responses ([c78b7e6](https://github.com/googleapis/gax-dotnet/commit/c78b7e6b6241ab20b2bba24fa311000dd896171a))
* Update Google.Apis.Auth minimum version to 1.80.0 ([6af77a2](https://github.com/googleapis/gax-dotnet/commit/6af77a213253b6b4a256af2a539ffe4fbb8496d2))
* validate RestChannel credentials ([ce45289](https://github.com/googleapis/gax-dotnet/commit/ce452892aaea5b2f895cb41d0eb5ad496550489e))
* validate RestChannel endpoints ([636a3d3](https://github.com/googleapis/gax-dotnet/commit/636a3d397713873d97a89a994fe7ff9133cde638))
* validate resumed and started upload URIs ([9eb9235](https://github.com/googleapis/gax-dotnet/commit/9eb9235fd0ae1aac91113d903c47dfb6ac96ae4d))
* validate X-Goog-Upload-URL on upload start ([6dbc530](https://github.com/googleapis/gax-dotnet/commit/6dbc5308537d513ced24844e77300949343c7822))

## [4.16.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.16.0...Google.Api.Gax-4.16.1) (2026-12-04)


### Bug Fixes

* Update Google.Apis.Auth minimum version to 1.79.0 ([f17bb03](https://github.com/googleapis/gax-dotnet/commit/f17bb03690b3408f33e5f7bd5e41281ddce3fb56))

## [4.16.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.15.2...Google.Api.Gax-4.16.0) (2026-11-02)


### Features

* Update Auth and gRPC dependencies ([e344e9b](https://github.com/googleapis/gax-dotnet/commit/e344e9b4befed0f35f1d6d03326b9849e8c9389a))
* Update protobuf version and regenerate protos ([583fe43](https://github.com/googleapis/gax-dotnet/commit/583fe43bd20223426d7617de4d6728d06c38d613))
* Update System and Microsoft.Extensions dependencies ([e0eb2ed](https://github.com/googleapis/gax-dotnet/commit/e0eb2eda918b8ea0c9512b271fd093628353306e))

## [4.15.2](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.15.1...Google.Api.Gax-4.15.2) (2026-10-14)


### Bug Fixes

* Relax detection of resumable upload methods. ([fabc8c4](https://github.com/googleapis/gax-dotnet/commit/fabc8c4b2aa907545934f0f98ba2913fb2597de9))

## [4.15.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.15.0...Google.Api.Gax-4.15.1) (2026-09-28)


### Bug Fixes

* Validate path parameters against path traversal dot segments ([#914](https://github.com/googleapis/gax-dotnet/issues/914)) ([503a728](https://github.com/googleapis/gax-dotnet/commit/503a72841363f57064a23a27e0da218064cbd700))

## [4.15.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.14.0...Google.Api.Gax-4.15.0) (2026-08-21)


### Features

* ClientHelper supports resumable uploads. ([aef3de9](https://github.com/googleapis/gax-dotnet/commit/aef3de911acebe079c693c30fe27ca7decbec3eb))
* HttpRuleTranscoder supports resumable upload URI prefix for the start command. ([c74c04f](https://github.com/googleapis/gax-dotnet/commit/c74c04fe5d439f65093733c4af20aa143f8848b8))
* Identify resumable upload methods and config. ([58eac2b](https://github.com/googleapis/gax-dotnet/commit/58eac2bf6943ccf7a7fc3aeeec9e155cf57bdbde))
* Implement ResumableUploadStream. ([7c7bb7b](https://github.com/googleapis/gax-dotnet/commit/7c7bb7bb0cdcdc4a4788f50b3b1624b266d041ca))
* Implement the low level ResumableUploadClient. ([3cf408f](https://github.com/googleapis/gax-dotnet/commit/3cf408ff1f384b8b39ae1b836ca0099a0c71b600))
* RestMethod.Create supports resumable uploads. ([af876f0](https://github.com/googleapis/gax-dotnet/commit/af876f050d7c6a21d440a2c17810c3def0530062))
* Retry transient errors in resumable upload. ([67b1f9f](https://github.com/googleapis/gax-dotnet/commit/67b1f9f44b1f0847edce874a411b87c6ef8ed48a))
* Support building a rest call invoker from a client builder. ([0dacd27](https://github.com/googleapis/gax-dotnet/commit/0dacd27436200942c6bd4e88014365cb9d4e35e7))
* Support progress reporting in resumable uplaod. ([0a6d5c1](https://github.com/googleapis/gax-dotnet/commit/0a6d5c1eb2fce6a6e219eba54124caf5f358e15f))
* Support resumable upload sessions. ([f895140](https://github.com/googleapis/gax-dotnet/commit/f895140121b0e57410e3b7f912051bf75097d15b))
* Support resumable upload transcoding. ([49aa781](https://github.com/googleapis/gax-dotnet/commit/49aa781119b7559d0710def4fcee53f919fc298b))
* Support user provided settings for resumable upload. ([b040261](https://github.com/googleapis/gax-dotnet/commit/b040261771e9cbcca00f03dec34e3a23c17039f0))


### Bug Fixes

* ChunkSize and Granularity of resumable uploads should be int. ([c80d91f](https://github.com/googleapis/gax-dotnet/commit/c80d91f41ca638d4f4b94d173434f24b2d04581a))

## [4.14.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.13.1...Google.Api.Gax-4.14.0) (2026-05-01)


### Features

* add new CloudRunJob platform ([3fc8872](https://github.com/googleapis/gax-dotnet/commit/3fc88727b63555b406efa1d2de12d136861d505c))

## [4.13.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.13.0...Google.Api.Gax-4.13.1) (2026-03-03)


### Bug Fixes

* Stop checking returned page size against requested page size. ([c388c56](https://github.com/googleapis/gax-dotnet/commit/c388c568d7c158d52a3f531ba5a0390e895a6c70))

## [4.13.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.12.1...Google.Api.Gax-4.13.0) (2025-12-04)


### Features

* Support multiple Channel Affinity Commands per method ([#857](https://github.com/googleapis/gax-dotnet/issues/857)) ([e48def9](https://github.com/googleapis/gax-dotnet/commit/e48def90c9efc1ecb205c66ade09afaea01f34eb))

## [4.12.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.12.0...Google.Api.Gax-4.12.1) (2025-10-16)


### Bug Fixes

* encode bytes query parameters as web-safe base64 ([315634a](https://github.com/googleapis/gax-dotnet/commit/315634ae40d998aee38caf3ba365e6c41447242e))

## [4.12.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.11.1...Google.Api.Gax-4.12.0) (2025-10-10)


### Features

* **grpc:** Deprecate JsonCredentials and CredentialsPath ([97b1fea](https://github.com/googleapis/gax-dotnet/commit/97b1fea7cabc9762a7a9f2fa77d1372ac5a955ee))
* **rest:** Deprecate JsonCredentials and CredentialsPath ([d06bc32](https://github.com/googleapis/gax-dotnet/commit/d06bc324e7a269b864ee71ca8f9397d615b2345a))
* Upgrade authentication library 1.71 -&gt; 1.72 ([1b6c8ca](https://github.com/googleapis/gax-dotnet/commit/1b6c8ca9d468966cd6f9f6c5e4ca232815921f41))

## [4.11.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.11.0...Google.Api.Gax-4.11.1) (2025-09-16)


### Bug Fixes

* Return default response if http content is empty ([#846](https://github.com/googleapis/gax-dotnet/issues/846)) ([26bf621](https://github.com/googleapis/gax-dotnet/commit/26bf621b9c5fa024217f606d3a833ea7e7667179))

## [4.11.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.10.0...Google.Api.Gax-4.11.0) (2025-05-29)


### Features

* Add a GetAllStatusDetails extension method for RpcException ([46758ed](https://github.com/googleapis/gax-dotnet/commit/46758edbecdf9ee2e08b42b15a1675b2661b8075))
* Update common protos ([689f704](https://github.com/googleapis/gax-dotnet/commit/689f704423c08e9738151b66d3bce2fd614d9b0b))

## [4.10.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.9.0...Google.Api.Gax-4.10.0) (2025-01-24)


### Features

* Support GOOGLE_CLOUD_UNIVERSE_DOMAIN environment variable. ([1ac8d14](https://github.com/googleapis/gax-dotnet/commit/1ac8d14d3e4d40575020b759f78397f3081ae9da))

## [4.9.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.8.0...Google.Api.Gax-4.9.0) (2024-09-25)


### Features

* Add helper methods to obtain ActivitySources ([36ee7d3](https://github.com/googleapis/gax-dotnet/commit/36ee7d3bfa12833aba1174c9af1959eedcf17471))
* Add support for Help and LocalizedMessage status details ([159dcb9](https://github.com/googleapis/gax-dotnet/commit/159dcb98ed797cedfdb36ebef7271e80336647e1))
* Allow ActivitySource to be specified in ServiceSettingsBase ([0501add](https://github.com/googleapis/gax-dotnet/commit/0501addabe6c0d7702bcaec2703543cf74e11010))
* Make the gRPC ClientBuilderBase&lt;T&gt;.ApiKey property public ([16c8952](https://github.com/googleapis/gax-dotnet/commit/16c89526f8e3503a23684f8bfdb66aa8e669516f))
* Support ActivitySource in ClientHelper ([d6fa8a1](https://github.com/googleapis/gax-dotnet/commit/d6fa8a1518ffa1487ad4b84a7d1c2b2f4e9a66f3))
* Update grpc and Google.Apis.Auth dependencies ([c456c9c](https://github.com/googleapis/gax-dotnet/commit/c456c9ccf1fe6049b6e695309fa3184403131060))

## [4.8.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.8.0-alpha01...Google.Api.Gax-4.8.0) (2024-03-25)


### Miscellaneous Chores

* GA release of GAX targeting netstandard2.0 ([#774](https://github.com/googleapis/gax-dotnet/issues/774)) ([e2cd3b1](https://github.com/googleapis/gax-dotnet/commit/e2cd3b10155de5c227434b6868e759047af631d4))

## [4.8.0-alpha01](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.7.0...Google.Api.Gax-4.8.0-alpha01) (2024-03-20)


### Features

* Target netstandard2.0 in GAX ([cffd733](https://github.com/googleapis/gax-dotnet/commit/cffd733091641a91ae4c0f71339be43c378052f1))

## [4.7.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.6.0...Google.Api.Gax-4.7.0) (2024-03-14)


### Features

* Support for API version header ([df1467b](https://github.com/googleapis/gax-dotnet/commit/df1467b15e7fd82e7754f7b53796c1c1d7a3fc2d))

## [4.6.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.6.0-beta02...Google.Api.Gax-4.6.0) (2024-02-22)


### Features

* Universe domain support for Discovery based libraries. ([b43bae5](https://github.com/googleapis/gax-dotnet/commit/b43bae5dd37cbc86216a5ac08c32595e294c3773))

## [4.6.0-beta02](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.6.0-beta01...Google.Api.Gax-4.6.0-beta02) (2024-02-09)


### Features

* Add a FieldFormats static class for auto-populated fields ([f1d44a4](https://github.com/googleapis/gax-dotnet/commit/f1d44a4228ef59a76c5d9c03be857050be64e52e))
* Detect grpc-dotnet support on Windows under .NET Framework ([bfa72ad](https://github.com/googleapis/gax-dotnet/commit/bfa72add6d62740498aae9b4077f00c8a1a65506))
* Update common protos ([690670e](https://github.com/googleapis/gax-dotnet/commit/690670e2dcc8b43795bdb54a94cfb20efefc348b))

## [4.6.0-beta01](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.5.0...Google.Api.Gax-4.6.0-beta01) (2024-02-02)


### Features

* Adds UniverseDomain client option. ([e9ee219](https://github.com/googleapis/gax-dotnet/commit/e9ee219dc7268b4a2ab7842d309a55970d60003e))
* Use the universe domain to build service endpoints. ([f1fee08](https://github.com/googleapis/gax-dotnet/commit/f1fee0868b624f0f3ebecb44b405381b74d9415b))
* Validate that client and credential universe domain are the same. ([bac7369](https://github.com/googleapis/gax-dotnet/commit/bac7369d11e80a47c08fe2e384db02095b240324))

## [4.5.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.4.0...Google.Api.Gax-4.5.0) (2024-01-22)


### Features

* Add FieldInfo for API field information ([051bf9b](https://github.com/googleapis/gax-dotnet/commit/051bf9be21046f1e8b69fb9518da813d32ad488a))
* Introduce API Key support into ClientBuilderBase ([efb0bdd](https://github.com/googleapis/gax-dotnet/commit/efb0bdd3c44d0b14efd340f9b69e96da37106cd2))
* Keep a copy of common protos within Google.Api.CommonProtos/protos ([5f981dd](https://github.com/googleapis/gax-dotnet/commit/5f981ddd17370983c21e12e5f96129e3b1144b52))
* Make CallSettings.FromGoogleRequestParamsHeader public ([6449aa5](https://github.com/googleapis/gax-dotnet/commit/6449aa50b423f2ca4ea31f0d7483cbc629f7c67c))
* Pack protos in NuGet package for Google.Api.CommonProtos ([4eb8a70](https://github.com/googleapis/gax-dotnet/commit/4eb8a70d30399a0bb8209ed2b1bea6ea528418da))
* Regenerate common protos ([1af2b4e](https://github.com/googleapis/gax-dotnet/commit/1af2b4e3ecbf879d655e6dd804a8bd423123b028))


### Bug Fixes

* Encode unknown enums as numeric values for REGAPIC paths and query parameters, and routing headers ([5508b25](https://github.com/googleapis/gax-dotnet/commit/5508b2551e46503e86626908b9b2bd60fa46854e))
* Update gRPC adapter detection to always use Grpc.Core on .NET Framework ([2c97fa5](https://github.com/googleapis/gax-dotnet/commit/2c97fa56c7d1988fc0c9576c18edccbee7c2d5c2))
* Use ordinal string operations ([9456e22](https://github.com/googleapis/gax-dotnet/commit/9456e228162f8baf7c6a559e9ac4d5d1bb982848))

## [4.4.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.3.1...Google.Api.Gax-4.4.0) (2023-05-17)


### Features

* Make all gRPC streams implement IDisposable ([e51f919](https://github.com/googleapis/gax-dotnet/commit/e51f919665873bb66b00483a1e9ac94d47707131))


### Documentation

* Clarify FlowControlSettings documentation


## [4.3.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.3.0...Google.Api.Gax-4.3.1) (2023-01-30)


### Bug Fixes

* Concatenate request header parameters. ([5f45144](https://github.com/googleapis/gax-dotnet/commit/5f45144254a77b3ca436e3d86f4e964543ca9d9a))

## [4.3.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.3.0-beta01...Google.Api.Gax-4.3.0) (2023-01-11)


### Miscellaneous Chores

* Prompt release-please to create a 4.3.0 release ([#669](https://github.com/googleapis/gax-dotnet/issues/669)) ([89dcb70](https://github.com/googleapis/gax-dotnet/commit/89dcb700703b3908f7a50f75c4074103416e796a))

## [4.3.0-beta01](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.3.0...Google.Api.Gax-4.3.0-beta01) (2022-12-08)


### Features

* Add scoped self-signed JWT support for REST ([8f62655](https://github.com/googleapis/gax-dotnet/commit/8f6265559d516cf09b7265e6d3c0a56621ad0419))
* Improve handling of bad/missing/unsupported methods in REGAPIC ([703f386](https://github.com/googleapis/gax-dotnet/commit/703f386c67b39b9bf128e6aa3e901b422effb908)), closes [#623](https://github.com/googleapis/gax-dotnet/issues/623)
* Improve server streaming exception behavior ([28f759a](https://github.com/googleapis/gax-dotnet/commit/28f759afd8fb247a95a1cce157162d64fcc16de2))
* Regenerate common protos ([4e6ec67](https://github.com/googleapis/gax-dotnet/commit/4e6ec674c091fbda6c11bb3d73db2c2d5f3cc7a8))
* rest server streaming support ([a7f122a](https://github.com/googleapis/gax-dotnet/commit/a7f122a4108ad940ef460dbb15c0ab7b2edfb46d))


### Bug Fixes

* Change default for UseSelfSignedJwtsWithScopes in REST to false ([20663c1](https://github.com/googleapis/gax-dotnet/commit/20663c158c8675c008237196c8b3faa53c1f2437))
* Close TextReader when we've found the end of responses ([302e8b6](https://github.com/googleapis/gax-dotnet/commit/302e8b6493340214f5f78d174385cd15d0ff7bd9))
* Dispose of CancellationTokenSources when a method is "done" ([c6e3502](https://github.com/googleapis/gax-dotnet/commit/c6e35020ff72b74ac2c6eb4321137cfac6229d64)), closes [#592](https://github.com/googleapis/gax-dotnet/issues/592)
* Drop trailing hex characters from version header values ([b3e2cf9](https://github.com/googleapis/gax-dotnet/commit/b3e2cf9e91dd3ce3b626a4f002a68a5f666caf9f)), closes [#636](https://github.com/googleapis/gax-dotnet/issues/636)
* Fix cancellation (including deadlines) for REGAPIC streaming ([3df4f82](https://github.com/googleapis/gax-dotnet/commit/3df4f82712f3ed308432cc28d11636703495e946)), closes [#648](https://github.com/googleapis/gax-dotnet/issues/648)
* Fix error handling for server-streaming REGAPIC ([9b0336f](https://github.com/googleapis/gax-dotnet/commit/9b0336f7745539766134d95bb7ec4021ae04ec09)), closes [#655](https://github.com/googleapis/gax-dotnet/issues/655)
* Keep the gRPC full method name in RestServiceCollection ([fcb1173](https://github.com/googleapis/gax-dotnet/commit/fcb1173bbc867a223e6d6a32e5a9f3bdd2b8a29f)), closes [#650](https://github.com/googleapis/gax-dotnet/issues/650)
* Throw RpcException if transcoding fails ([49c7349](https://github.com/googleapis/gax-dotnet/commit/49c7349049384670d50748a7c806e273542c22a7)), closes [#659](https://github.com/googleapis/gax-dotnet/issues/659)

## [4.2.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.1.1...Google.Api.Gax-4.2.0) (2022-11-03)

### Features

* Support HTTP rule overrides, primarily for mix-ins ([cbfdfe0](https://github.com/googleapis/gax-dotnet/commit/cbfdfe0fce202b990f9e9aed94cdb56d94541ea9))
* Add formatting method for routing header values ([f4064f9](https://github.com/googleapis/gax-dotnet/commit/f4064f9e5d2cb94d157445751b20acef5b5f7472))

### Bug Fixes

* Add correct formatting for well-known types ([75bcdd8](https://github.com/googleapis/gax-dotnet/commit/75bcdd86a539ffa9cace9f08f7b483acb4451818))
* Revert to "slash isn't allowed in single-star wildcard in path templates" ([2a8ec9f](https://github.com/googleapis/gax-dotnet/commit/2a8ec9f18288cb622196645d03c43f3cdf816dcc))
* Transcode well-known types (Timestamp etc) for query parameters ([33b3a95](https://github.com/googleapis/gax-dotnet/commit/33b3a9520ab01c8200677f534b87dd13c27bd66f))
* Parse error details more robustly ([67b3438](https://github.com/googleapis/gax-dotnet/commit/67b34387f4e06fd9dc11b46cde95aaa9b636d330))

## [4.1.1](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.1.0...Google.Api.Gax-4.1.1) (2022-09-06)


### Features

* Allow endpoints with schemes in RestGrpcAdapter ([8b40dcd](https://github.com/googleapis/gax-dotnet/commit/8b40dcdfe4028b2a7db2e6ef8c968da6aa64207e))
* Allow non-string/integer fields in path templates ([112f890](https://github.com/googleapis/gax-dotnet/commit/112f89053e22dff2b9a44622b472ca29ffa8eb87))


### Bug Fixes

* Avoid an NRE in RestMethod when a method doesn't have an options ([8a1acd0](https://github.com/googleapis/gax-dotnet/commit/8a1acd0a8288ddd43e9c11c43d851827e3cf3e15))
* Convert enum values appropriately for query parameters ([b1945d7](https://github.com/googleapis/gax-dotnet/commit/b1945d7c7ec51947fe26a5f805ea0b4c2f816233))
* Correction to query parameter population in gRPC transcoding ([b97297d](https://github.com/googleapis/gax-dotnet/commit/b97297dabd26fbfe2167d6cdf4fada50895d0743))
* Fix transcoding of path templates including doubly-nested fields ([dc0ef55](https://github.com/googleapis/gax-dotnet/commit/dc0ef55797a4672e4b500a18d4c875cc1f9804a7))
* Format Boolean query parameters as true/false ([120d416](https://github.com/googleapis/gax-dotnet/commit/120d416675869dce99b04c3784c72a98c79ade64))
* Handle empty credentials in RestChannel ([533703d](https://github.com/googleapis/gax-dotnet/commit/533703d969722c9262b72f95851677e48451c01d))
* Skip streaming methods during REST method discovery ([ad85def](https://github.com/googleapis/gax-dotnet/commit/ad85deff827a79ec480e3469ec3df24a94ce3413))


### Miscellaneous Chores

* release 4.1.1 ([#596](https://github.com/googleapis/gax-dotnet/issues/596)) ([7d13a21](https://github.com/googleapis/gax-dotnet/commit/7d13a21c60a124a3345acf4c91d3671c8b498718))

## [4.1.0](https://github.com/googleapis/gax-dotnet/compare/Google.Api.Gax-4.0.0...Google.Api.Gax-4.1.0) (2022-09-05)


### Features

* Add WithRequestNumericEnumJsonEncoding to ApiMetadata ([8369921](https://github.com/googleapis/gax-dotnet/commit/8369921fe07d9dad1371905afb446f30524a3bda))
* Apply $alt query parameter when numeric enum encoding is required ([ba6c969](https://github.com/googleapis/gax-dotnet/commit/ba6c969097576c926c98c47e55901b8023abbe40))
* Finish (in terms of feature completeness) gRPC transcoding ([ab88585](https://github.com/googleapis/gax-dotnet/commit/ab88585d417c2102f6959b17795648a0a5fe2906))
* gRPC transcoding improvements ([0d20c00](https://github.com/googleapis/gax-dotnet/commit/0d20c005da086c3c1cadd835f43aea58fc4a6668))
* Preserve query parameters in TranscodingOutput ([13e9816](https://github.com/googleapis/gax-dotnet/commit/13e981697877098b3cc5f4ea8fd7950927a396a0))


### Bug Fixes

* Allow slashes in single-star wildcard fields (gRPC transcoding) ([612b49f](https://github.com/googleapis/gax-dotnet/commit/612b49f16c24bfce244f734ceb2e1326cf1e297d))
* Improve query parameter transcoding ([b747591](https://github.com/googleapis/gax-dotnet/commit/b74759126dd91cdf6f28626489dfee69fd9c200d))
* More transcoding tests, and a couple of bug fixes for transcoding that they exposed ([d87d1ef](https://github.com/googleapis/gax-dotnet/commit/d87d1efa314c07057781adf8326a203f77aad1f0))
