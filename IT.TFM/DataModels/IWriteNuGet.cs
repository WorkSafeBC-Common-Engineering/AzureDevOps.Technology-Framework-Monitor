using ProjectData;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWriteNuGet
    {
        Task<int> SavePackageAsync(NuGetPackage package);

        Task CleanupAsync(IEnumerable<int> packageIds);
    }
}
