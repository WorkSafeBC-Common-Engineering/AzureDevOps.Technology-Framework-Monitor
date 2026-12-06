using ProjectData;

using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWritePipeline
    {
        Task WriteAsync(Pipeline pipeline);

        Task WriteReleaseAsync(Release release);

        Task LinkToFileAsync(int pipelineId, string repositoryId, string filePath);

        Task AddPropertiesAsync(ProjectData.FileItem file);

        Task DeleteAsync(int id);
    }
}
