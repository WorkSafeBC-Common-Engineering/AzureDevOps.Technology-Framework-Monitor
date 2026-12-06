using ProjectData;

using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWritePipeline
    {
        void Write(Pipeline pipeline);

        void WriteRelease(Release release);

        void LinkToFile(int pipelineId, string repositoryId, string filePath);

        Task AddPropertiesAsync(ProjectData.FileItem file);

        Task DeleteAsync(int id);
    }
}
