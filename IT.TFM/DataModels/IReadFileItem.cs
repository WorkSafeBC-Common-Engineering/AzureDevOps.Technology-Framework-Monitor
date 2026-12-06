using ProjectData;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IReadFileItem
    {
        Task<IEnumerable<FileItem>> ReadAsync();

        Task<IEnumerable<FileItem>> ReadAsync(string repoId);

        Task<IEnumerable<FileItem>> YamlReadAsync(string repoId);

        Task<IEnumerable<FileItem>> ReadDetailsAsync();

        Task<IEnumerable<FileItem>> ReadPropertiesForFileTypeAsync(FileItemType fileType, string property = null, string value = null);
    }
}
