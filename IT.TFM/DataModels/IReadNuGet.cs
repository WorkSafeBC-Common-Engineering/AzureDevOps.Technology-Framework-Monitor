using ProjectData;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IReadNuGet
    {
        Task<IEnumerable<NuGetFeed>> ListFeedsAsync();
    }
}
