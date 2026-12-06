using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWriteRepoList
    {
        Task<int> WriteAsync(RepositoryItem item, int projectId, bool repoOnly);
    }
}
