/*
 * Copyright 2017 Google Inc. All Rights Reserved.
 * Use of this source code is governed by a BSD-style
 * license that can be found in the LICENSE file or at
 * https://developers.google.com/open-source/licenses/bsd
 */

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Google.Api.Gax.Tests
{
    public class PlatformTest
    {
        private string LoadResourceString(string name)
        {
            var assembly = typeof(PlatformTest).GetTypeInfo().Assembly;
            var stream = assembly.GetManifestResourceStream($"Google.Api.Gax.Tests.Resources.{name}");
            var ms = new MemoryStream();
            stream.CopyTo(ms);
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        [Fact]
        public void Gae_NoData()
        {
            Assert.Throws<ArgumentNullException>(() => new GaePlatformDetails(null, "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GaePlatformDetails("", null, "", ""));
            Assert.Throws<ArgumentNullException>(() => new GaePlatformDetails("", "", null, ""));
            Assert.Throws<ArgumentNullException>(() => new GaePlatformDetails("", "", "", null));
        }

        [Fact]
        public void Gce_NoData()
        {
            Assert.Throws<ArgumentNullException>(() => GcePlatformDetails.TryLoad(null));
            Assert.Null(GcePlatformDetails.TryLoad(""));
            Assert.Throws<ArgumentNullException>(() => new GcePlatformDetails(null, "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GcePlatformDetails("", null, "", ""));
            Assert.Throws<ArgumentNullException>(() => new GcePlatformDetails("", "", null, ""));
            Assert.Throws<ArgumentNullException>(() => new GcePlatformDetails("", "", "", null));
        }

        [Fact]
        public void Gce_ValidZoneFormatLocation()
        {
            var metadataJson = "{'project':{'projectId':'FakeProjectId'},'instance':{'id':'123','zone':'projects/123456/zones/FakeLocation'}}";
            var gce = new GcePlatformDetails(metadataJson, "FakeProjectId", "123", "projects/123456/zones/FakeLocation");
            Assert.Equal("FakeLocation", gce.Location);
        }

        [Fact]
        public void Gce_InvalidZoneFormatLocation()
        {
            var metadataJson = "{'project':{'projectId':'FakeProjectId'},'instance':{'id':'123','zone':'FakeLocation'}}";
            var gce = new GcePlatformDetails(metadataJson, "FakeProjectId", "123", "FakeLocation");
            Assert.Throws<InvalidOperationException>(() => gce.Location);
        }

        [Fact]
        public void CloudRun_Valid()
        {
            var details = new CloudRunPlatformDetails("json", "project", "us-central1-1", "service", "revision", "configuration");
            Assert.Equal("json", details.MetadataJson);
            Assert.Equal("project", details.ProjectId);
            Assert.Equal("us-central1-1", details.Zone);
            Assert.Equal("us-central1", details.Region);
            Assert.Equal("service", details.ServiceName);
            Assert.Equal("revision", details.RevisionName);
            Assert.Equal("configuration", details.ConfigurationName);
        }

        [Fact]
        public void CloudRun_Invalid()
        {
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails(null, "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails("", null, "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails("", "", null, "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails("", "", "", null, "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails("", "", "", "", null, ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunPlatformDetails("", "", "", "", "", null));
        }

        [Fact]
        public void CloudRunJob_Valid()
        {
            var details = new CloudRunJobPlatformDetails("json", "project", "us-central1-1", "job");
            Assert.Equal("json", details.MetadataJson);
            Assert.Equal("project", details.ProjectId);
            Assert.Equal("us-central1-1", details.Zone);
            Assert.Equal("us-central1", details.Region);
            Assert.Equal("job", details.JobName);
        }

        [Fact]
        public void CloudRunJob_Invalid()
        {
            Assert.Throws<ArgumentNullException>(() => new CloudRunJobPlatformDetails(null, "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunJobPlatformDetails("", null, "", ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunJobPlatformDetails("", "", null, ""));
            Assert.Throws<ArgumentNullException>(() => new CloudRunJobPlatformDetails("", "", "", null));
        }

        [Fact]
        public void Gke_NoData()
        {
            Assert.Throws<ArgumentNullException>(() => GkePlatformDetails.TryLoad(null, new GkePlatformDetails.KubernetesData()));
            Assert.Throws<ArgumentNullException>(() => GkePlatformDetails.TryLoad("", null));
            Assert.Null(GkePlatformDetails.TryLoad("", new GkePlatformDetails.KubernetesData()));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails(null, "", "", "", "", "", "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", null, "", "", "", "", "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", null, "", "", "", "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", null, "", "", "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", null, "", "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", null, "", "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", "", null, "", "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", "", "", null, "", "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", "", "", "", null, "", ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", "", "", "", "", null, ""));
            Assert.Throws<ArgumentNullException>(() => new GkePlatformDetails("", "", "", "", "", "", "", "", "", "", null));
        }

        [Theory]
        [InlineData(null, null, "", "")]
        [InlineData("", "", "", "")]
        [InlineData("podName", null, "podName", "")]
        [InlineData(null, "namespace", "", "namespace")]
        [InlineData("podName", "namespace", "podName", "namespace")]
        public void Gke_PartialData(string podName, string namespaceName, string expectedPodName, string expectedNamespaceName)
        {
            var kubernetesData = new GkePlatformDetails.KubernetesData
            {
                PodName = podName,
                NamespaceName = namespaceName
            };
            var gke = GkePlatformDetails.TryLoad(LoadResourceString("Metadata.json"), kubernetesData);
            Assert.NotNull(gke);
            Assert.Equal("chrisbacon-testing", gke.ProjectId);
            Assert.Equal("platformintegrationtest", gke.ClusterName);
            Assert.Equal("europe-west2-c", gke.Location);
            Assert.Equal(expectedPodName, gke.HostName);
            Assert.Equal("2917200381659545756", gke.InstanceId);
            Assert.Equal("projects/233772281425/zones/europe-west2-c", gke.Zone);
            Assert.Equal(expectedNamespaceName, gke.NamespaceId);
            Assert.Equal(expectedPodName, gke.PodId);
            Assert.Equal("", gke.ContainerName);
        }

        [Theory, CombinatorialData]
        public void Gke_WithData(bool withPodName)
        {
            var kubernetesData = new GkePlatformDetails.KubernetesData
            {
                PodName = withPodName ? "platformintegrationtest-1135066300-rpzm4" : null,
                NamespaceJson = LoadResourceString("Namespace.json"),
                PodJson = LoadResourceString("Pod.json"),
                MountInfo = new[]
                {
                    "1591 1575 8:1 /var/lib/kubelet/pods/de3bf4eb-b036-11e7-8e33-42010a9a0fdd/containers/platformintegrationtest/7672e8ec " +
                    "/dev/termination-log rw,relatime - ext4 /dev/sda1 rw,commit=30,data=ordered"
                }
            };
            var gke = GkePlatformDetails.TryLoad(LoadResourceString("Metadata.json"), kubernetesData);
            Assert.NotNull(gke);
            Assert.Equal("chrisbacon-testing", gke.ProjectId);
            Assert.Equal("platformintegrationtest", gke.ClusterName);
            Assert.Equal("europe-west2-c", gke.Location);
            Assert.Equal("platformintegrationtest-1135066300-rpzm4", gke.HostName);
            Assert.Equal("2917200381659545756", gke.InstanceId);
            Assert.Equal("projects/233772281425/zones/europe-west2-c", gke.Zone);
            Assert.Equal("default", gke.NamespaceId);
            Assert.Equal("platformintegrationtest-1135066300-rpzm4", gke.PodId);
            Assert.Equal("platformintegrationtest", gke.ContainerName);
        }

        const string metadataValid = "{'project':{'projectId':'FakeProjectId'},'instance':{'attributes':{'cluster-name':'FakeClusterName', 'cluster-location':'FakeClusterLocation'},'id':'123','zone':'projects/FakeProject/zones/FakeLocation'}}";
        const string metadataIncomplete = "{'project':{'projectId':'FakeProjectId'},'instance':{'attr";
        const string namespaceValid = "{'kind':'Namespace','metadata':{'name':'namespacename'}}";
        const string namespaceMissingKind = "{'notkind':'Namespace','metadata':{'name':'namespacename'}}";
        const string namespaceWrongKind = "{'kind':'NotNamespace','metadata':{'name':'namespacename'}}";
        const string namespaceIncomplete = "{'kind':'Namespace','m";
        const string podValid = "{'kind':'Pod','metadata':{'name':'podname','uid':'poduid'}}";
        const string podMissingKind = "{'notkind':'Pod','metadata':{'name':'podname','uid':'poduid'}}";
        const string podWrongKind = "{'kind':'NotPod','metadata':{'name':'podname','uid':'poduid'}}";
        const string podIncomplete = "{'kind':'Pod','metadata':{";
        const string mountInfoValid = "1 2 3 /var/lib/kubelet/pods/poduid/containers/containername/ /dev/termination-log xyz\nabc";
        const string mountInfoMultipleContainers = "/var/lib/kubelet/pods/poduid/containers/containername1/ /dev/termination-log xyz\n1 2 3/var/lib/kubelet/pods/poduid/containers/containername2/ /dev/termination-log xyz";
        const string mountInfoMissing = "1 2 3 /var/lib/kubelet/pods/poduid/notcontainers/containername/ /dev/termination-log xyz\nabc";
        const string mountInfoOtherPod = "1 2 3 /var/lib/kubelet/pods/otherpoduid/containers/containername/ /dev/termination-log xyz\nabc";
        const string mountInfoMixedPods = mountInfoValid + "\n" + mountInfoOtherPod;

        [Theory, PairwiseData]
        public void Gke_IncompleteData(
            [CombinatorialValues("", metadataIncomplete, metadataValid)] string metadataJson,
            [CombinatorialValues(null, "", namespaceIncomplete, namespaceWrongKind, namespaceMissingKind, namespaceValid)] string namespaceJson,
            [CombinatorialValues(null, "", podIncomplete, podWrongKind, podMissingKind, podValid)] string podJson,
            [CombinatorialValues(null, "", mountInfoMultipleContainers, mountInfoMissing, mountInfoValid)] string mountInfo)
        {
            var kubernetesData = new GkePlatformDetails.KubernetesData
            {
                NamespaceJson = namespaceJson,
                PodJson = podJson,
                MountInfo = mountInfo?.Split('\n').Where(x => x != "").ToArray()
            };
            var gke = GkePlatformDetails.TryLoad(metadataJson, kubernetesData);
            if (metadataJson != metadataValid)
            {
                Assert.Null(gke);
                return;
            }
            Assert.NotNull(gke);
            if (namespaceJson == namespaceValid)
            {
                Assert.Equal("namespacename", gke.NamespaceId);
            }
            else
            {
                Assert.Equal("", gke.NamespaceId);
            }
            if (podJson == podValid)
            {
                Assert.Equal("podname", gke.PodId);
                Assert.Equal("podname", gke.HostName);
            }
            else
            {
                Assert.Equal("", gke.PodId);
                Assert.Equal("", gke.HostName);
            }
            if (mountInfo == mountInfoValid)
            {
                Assert.Equal("containername", gke.ContainerName);
            }
            else
            {
                Assert.Equal("", gke.ContainerName);
            }
        }

        [Theory]
        [InlineData(true, mountInfoValid, "containername")]
        [InlineData(true, mountInfoMultipleContainers, "")]
        [InlineData(true, mountInfoOtherPod, "")]
        // Even though we *could* tell which is correct here, it's an unexpected situation: just say we don't know.
        [InlineData(true, mountInfoMixedPods, "")]
        [InlineData(false, mountInfoValid, "containername")]
        [InlineData(false, mountInfoMultipleContainers, "")]
        // When we have the "wrong" pod in the mountinfo but we can't tell, we'll use that
        [InlineData(false, mountInfoOtherPod, "containername")]
        // When there are multiple pods but we don't have a pod ID, we can't tell which is right.
        [InlineData(false, mountInfoMixedPods, "")]
        public void Gke_ContainerNameFromMountInfo(bool havePodUid, string mountInfo, string expectedContainerName)
        {
            var kubernetesData = new GkePlatformDetails.KubernetesData
            {
                NamespaceJson = "",
                PodJson = havePodUid ? podValid : "",
                MountInfo = mountInfo?.Split('\n').ToArray()
            };
            var gke = GkePlatformDetails.TryLoad(metadataValid, kubernetesData);
            Assert.NotNull(gke);
            Assert.Equal(expectedContainerName, gke.ContainerName);
        }

        [Fact]
        public void Project_Gke()
        {
            var details = new GkePlatformDetails(
                "json", "gke-project", "cluster", "location", "host", "instance",
                "projects/123/zone", "namespace", "pod", "container", "clusterLocation");
            var platform = new Platform(details);
            Assert.Equal("gke-project", platform.ProjectId);
        }

        [Fact]
        public void Project_Gce()
        {
            var details = new GcePlatformDetails("json", "gce-project", "instance", "projects/123/zones/zone");
            var platform = new Platform(details);
            Assert.Equal("gce-project", platform.ProjectId);
        }

        [Fact]
        public void Project_Gae()
        {
            var details = new GaePlatformDetails("gae-project", "instance", "service", "version");
            var platform = new Platform(details);
            Assert.Equal("gae-project", platform.ProjectId);
        }

        [Fact]
        public void Project_CloudRun()
        {
            var details = new CloudRunPlatformDetails("json", "cr-project", "us-central1-1", "service", "revision", "configuration");
            var platform = new Platform(details);
            Assert.Equal("cr-project", platform.ProjectId);
        }

        [Fact]
        public void Project_CloudRunJob()
        {
            var details = new CloudRunJobPlatformDetails("json", "crj-project", "us-central1-1", "job");
            var platform = new Platform(details);
            Assert.Equal("crj-project", platform.ProjectId);
        }

        [Fact]
        public void Project_Unknown()
        {
            var platform = new Platform();
            Assert.Null(platform.ProjectId);
        }

        [Theory]
        [InlineData(null, null, Platform.DefaultMetadataHost)]
        [InlineData("", null, Platform.DefaultMetadataHost)]
        [InlineData(null, "", Platform.DefaultMetadataHost)]
        [InlineData("123.123.45.45", null, "123.123.45.45")]
        [InlineData(null, "123.123.45.45", "123.123.45.45")]
        // GCE_METADATA_HOST takes priority
        [InlineData("111.111.111.111", "222.222.222.222", "111.111.111.111")]
        public void GetEffectiveMetadataHost(string metadataHostEnv, string metadataEmulatorEnv, string expectedResult)
        {
            using var restorer1 = new EnvironmentVariableRestorer(Platform.MetadataHostOverrideEnvironmentVariable, metadataHostEnv);
            using var restorer2 = new EnvironmentVariableRestorer(Platform.MetadataEmulatorHostEnvironmentVariable, metadataEmulatorEnv);
            Assert.Equal(expectedResult, Platform.GetEffectiveMetadataHost());
        }

        [Fact]
        public void CreateMetadataHttpClientHandler_DisablesAutoRedirect()
        {
            using var handler = Platform.CreateMetadataHttpClientHandler();
            if (handler.SupportsRedirectConfiguration)
            {
                Assert.False(handler.AllowAutoRedirect);
            }
        }

        [Fact]
        public async Task LoadMetadataAsync_NullMetadataUrl_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Platform.LoadMetadataAsync(null));
        }

        [Theory]
        [InlineData(300)]
        [InlineData(301)]
        [InlineData(302)]
        [InlineData(303)]
        [InlineData(304)]
        [InlineData(307)]
        [InlineData(308)]
        public async Task LoadMetadataAsync_RedirectStatus_ReturnsNullAndDoesNotRetry(int statusCode)
        {
            DisposalTrackingContent createdContent = null;
            using var handler = new RecordingHttpMessageHandler(_ =>
            {
                createdContent = new DisposalTrackingContent(statusCode == 304 ? string.Empty : "<html><body>Redirect</body></html>");
                var response = new HttpResponseMessage((HttpStatusCode) statusCode)
                {
                    Content = createdContent
                };
                response.Headers.TryAddWithoutValidation("Location", "https://origin-b.example/computeMetadata/v1/?recursive=true");
                response.Headers.TryAddWithoutValidation("Metadata-Flavor", "Google");
                return response;
            });

            string result = await Platform.LoadMetadataAsync(
                $"http://{Platform.DefaultMetadataHost}/computeMetadata/v1/?recursive=true",
                () => new HttpClient(handler, disposeHandler: false));

            Assert.Null(result);
            Assert.NotNull(createdContent);
            Assert.True(createdContent.IsDisposed);
            var recordedRequest = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, recordedRequest.Method);
            Assert.Equal("Google", recordedRequest.Headers["Metadata-Flavor"]);
        }

        [Fact]
        public async Task LoadMetadataAsync_ValidResponse_ReturnsBody()
        {
            const string expectedMetadata = "{\"project\":{\"projectId\":\"test-project\"}}";
            using var handler = new RecordingHttpMessageHandler(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(expectedMetadata, Encoding.UTF8, "application/json")
                };
                response.Headers.TryAddWithoutValidation("Metadata-Flavor", "Google");
                return response;
            });

            string result = await Platform.LoadMetadataAsync(
                $"http://{Platform.DefaultMetadataHost}/computeMetadata/v1/?recursive=true",
                () => new HttpClient(handler, disposeHandler: false));

            Assert.Equal(expectedMetadata, result);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task LoadMetadataAsync_TransientServerError_RetriesAndReturnsBody()
        {
            const string expectedMetadata = "{\"project\":{\"projectId\":\"test-project\"}}";
            int attempt = 0;
            using var handler = new RecordingHttpMessageHandler(_ =>
            {
                attempt++;
                if (attempt == 1)
                {
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError);
                }

                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(expectedMetadata, Encoding.UTF8, "application/json")
                };
                response.Headers.TryAddWithoutValidation("Metadata-Flavor", "Google");
                return response;
            });

            string result = await Platform.LoadMetadataAsync(
                $"http://{Platform.DefaultMetadataHost}/computeMetadata/v1/?recursive=true",
                () => new HttpClient(handler, disposeHandler: false));

            Assert.Equal(expectedMetadata, result);
            Assert.Equal(2, handler.Requests.Count);
        }

        private sealed class DisposalTrackingContent : StringContent
        {
            public bool IsDisposed { get; private set; }

            public DisposalTrackingContent(string content) : base(content)
            {
            }

            protected override void Dispose(bool disposing)
            {
                IsDisposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
