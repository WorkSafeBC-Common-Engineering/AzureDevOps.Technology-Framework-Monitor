using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IReadPipelines
    {
        Task<IEnumerable<YamlPipeline>> ReadYamlPipelinesAsync();

        Task<IEnumerable<int>> GetPipelineIdsAsync(string projectId);

        Task<IEnumerable<ProjectData.Pipeline>> FindPipelinesAsync(ProjectData.FileItem file);

        Task<IEnumerable<ProjectData.Pipeline>> FindPipelinesAsync(Guid projectId, Guid repositoryId, string portfolio, string product);

        Task<IEnumerable<ProjectData.Pipeline>> GetPipelinesAsync(string repositoryId);
    }
}
