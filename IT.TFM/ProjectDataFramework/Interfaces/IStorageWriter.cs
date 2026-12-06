using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectData.Interfaces
{
    public interface IStorageWriter : IDisposable
    {
        void Initialize(string configuration);

        Task<int> SaveOrganizationAsync(Organization organization);

        Task<int> SaveProjectAsync(Project project, int organizationId);

        Task<int> SaveRepositoryAsync(Repository repository, int projectId);

        Task SavePipelineAsync(Pipeline pipeline);

        Task SaveReleaseAsync(Release release);

        Task LinkPipelineToFileAsync(int pipelineId, string repositoryId, string path);

        Task SaveFileAsync(FileItem file, Guid repoId, bool saveDetails, bool forceDetails);

        Task DeleteFileAsync(FileItem file, Guid repoId);

        Task DeletePipelineAsync(int pipelineId);

        Task<int> SaveNuGetPackageAsync(NuGetPackage package);

        Task CleanupNuGetPackagesAsync(IEnumerable<int> packageIds);

        Task SaveMetricsAsync(FileItem file, Metrics metrics = null, ProjectRuntimeMetrics runtimeMetrics = null);

        Task DeleteDeploymentSettingsAsync(int pipelineId);

        Task WriteDeploymentSettingsAsync(int pipelineId, DeploymentSettings settings);
    }
}
