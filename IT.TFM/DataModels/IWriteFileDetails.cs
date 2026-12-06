using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWriteFileDetails
    {
        Task WriteAsync(FileDetails item, bool forceDetails);

        Task DeleteAsync(FileDetails item);
    }
}
