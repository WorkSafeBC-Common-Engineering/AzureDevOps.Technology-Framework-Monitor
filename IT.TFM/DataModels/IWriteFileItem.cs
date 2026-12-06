using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWriteFileItem
    {
        Task WriteAsync(FileItem item, bool saveDetails, bool forceDetails);

        Task DeleteAsync(FileItem item);
    }
}
