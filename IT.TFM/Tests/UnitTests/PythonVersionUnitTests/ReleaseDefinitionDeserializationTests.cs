using AzureDevOps.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PythonVersionUnitTests
{
    public class ReleaseDefinitionDeserializationTests
    {
        [Theory]
        [InlineData("preDeployApprovals")]
        [InlineData("postDeployApprovals")]
        public void ReleaseDetails_DoesNotMaterializeUnusedApprovalGraph(string propertyName)
        {
            var environment = JObject.Parse("""
                {
                  "name": "Synthetic environment",
                  "deployStep": { "id": 7 }
                }
                """);
            environment[propertyName] = JObject.Parse("""
                {
                  "approvals": [
                    { "id": 1, "approver": { "displayName": "Synthetic approver" } }
                  ],
                  "approvalOptions": { "timeoutInMinutes": 60 }
                }
                """);
            var json = new JObject { ["environments"] = new JArray(environment) }.ToString();

            var details = JsonConvert.DeserializeObject<AzDoReleaseDetails>(json);

            Assert.NotNull(details);
            var result = Assert.Single(details.Environments);
            Assert.Null(result.PreDeployApprovals);
            Assert.Null(result.PostDeployApprovals);
            Assert.Equal("Synthetic environment", result.Name);
            Assert.NotNull(result.DeployStep);
            Assert.Equal(7, result.DeployStep.Id);
        }

        [Fact]
        public void ReleaseDetails_PreservesMetadataEnvironmentAndArtifactFields()
        {
            const string json = """
                {
                  "id": 42,
                  "name": "Synthetic release",
                  "revision": 3,
                  "isDisabled": false,
                  "lastRelease": { "id": 10, "name": "Synthetic run" },
                  "variableGroups": [11],
                  "environments": [
                    {
                      "id": 5,
                      "name": "Synthetic environment",
                      "variableGroups": [12],
                      "preDeployApprovals": { "approvals": [{ "approver": { "displayName": "Synthetic pre-approver" } }] },
                      "postDeployApprovals": { "approvals": [{ "approver": { "displayName": "Synthetic post-approver" } }] },
                      "deployPhases": [{ "deploymentInput": { "queueId": 13 } }]
                    }
                  ],
                  "artifacts": [
                    {
                      "sourceId": "synthetic source",
                      "type": "Build",
                      "alias": "synthetic artifact",
                      "isPrimary": true,
                      "definitionReference": { "definition": { "id": "14", "name": "Synthetic build" } }
                    }
                  ]
                }
                """;

            var details = JsonConvert.DeserializeObject<AzDoReleaseDetails>(json);

            Assert.NotNull(details);
            Assert.Equal(42, details.Id);
            Assert.Equal("Synthetic release", details.Name);
            Assert.Equal(3, details.Revision);
            Assert.False(details.IsDisabled);
            Assert.NotNull(details.LastRelease);
            Assert.Equal(10, details.LastRelease.Id);
            Assert.Equal("Synthetic run", details.LastRelease.Name);
            Assert.Equal([11], details.VariableGroups);
            var environment = Assert.Single(details.Environments);
            Assert.Equal(5, environment.Id);
            Assert.Equal("Synthetic environment", environment.Name);
            Assert.Equal(12L, Assert.IsType<long>(Assert.Single(environment.VariableGroups)));
            Assert.Null(environment.PreDeployApprovals);
            Assert.Null(environment.PostDeployApprovals);
            var phase = Assert.Single(environment.DeployPhases);
            Assert.NotNull(phase.DeploymentInput);
            Assert.Equal(13, phase.DeploymentInput.QueueId);
            var artifact = Assert.Single(details.Artifacts);
            Assert.Equal("synthetic source", artifact.SourceId);
            Assert.Equal("Build", artifact.Type);
            Assert.Equal("synthetic artifact", artifact.Alias);
            Assert.True(artifact.IsPrimary);
            Assert.NotNull(artifact.DefinitionReference?.Definition);
            Assert.Equal("14", artifact.DefinitionReference.Definition.Id);
            Assert.Equal("Synthetic build", artifact.DefinitionReference.Definition.Name);
        }
    }
}
