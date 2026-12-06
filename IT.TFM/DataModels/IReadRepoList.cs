using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IReadRepoList
    {
        Task<IEnumerable<RepositoryItem>> ReadAsync(string projectId, string repositoryId);

        Task<IEnumerable<string>> GetRepositoryIdsAsync();
    }
}
