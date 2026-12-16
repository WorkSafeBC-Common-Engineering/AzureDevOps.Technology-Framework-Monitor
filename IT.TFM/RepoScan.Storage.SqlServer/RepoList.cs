using ProjectData.Interfaces;
using RepoScan.DataModels;
using DataStorage = Storage;
using System.Collections.Generic;
using System.Linq;
using ProjectData;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    public class RepoList : IReadRepoList, IWriteRepoList
    {
        #region IReadRepoList Implementation

        async Task<IEnumerable<RepositoryItem>> IReadRepoList.ReadAsync(string projectId, string repositoryId)
        {
            var list = new List<RepositoryItem>();

            using var operation = GetReader();
            var reader = operation.Service;
            var org = await reader.GetOrganizationAsync(projectId, repositoryId);

            if (org == null)
            {
                return list.AsEnumerable();
            }

            while (org != null && org.Projects != null && org.Projects.Any())
            {
                foreach (var project in org.Projects)
                {
                    if (!project.Repositories.Any())
                    {
                        continue;
                    }

                    foreach (var repo in project.Repositories)
                    {
                        var item = new RepositoryItem
                        {
                            Source = org.Source,
                            OrgName = org.Name,
                            OrgUrl = org.Url,

                            ProjectId = project.Id,
                            ProjectName = project.Name,
                            ProjectAbbreviation = project.Abbreviation,
                            ProjectDescription = project.Description,
                            ProjectLastUpdate = project.LastUpdate,
                            ProjectRevision = project.Revision,
                            ProjectState = project.State,
                            ProjectUrl = project.Url,
                            ProjectVisibility = project.Visibility,
                            ProjectIsDeleted = project.Deleted,
                            ProjectNoScan = project.NoScan,

                            RepositoryDefaultBranch = repo.DefaultBranch,
                            RepositoryId = repo.Id,
                            RepositoryIsFork = repo.IsFork,
                            RepositoryName = repo.Name,
                            RepositoryRemoteUrl = repo.RemoteUrl,
                            RepositorySize = repo.Size,
                            RepositoryTotalFiles = repo.FileCount,
                            RepositoryTotalPipelines = repo.PipelineCount,
                            RepositoryUrl = repo.Url,
                            RepositoryWebUrl = repo.WebUrl,
                            IsDeleted = repo.Deleted,
                            RepositoryLastCommitId = repo.LastCommitId,
                            RepositoryNoScan = repo.NoScan
                        };

                        list.Add(item);
                    }
                }

                org = await reader.GetOrganizationAsync(projectId, repositoryId);
            }

            return list.AsEnumerable();
        }

        async Task<IEnumerable<string>> IReadRepoList.GetRepositoryIdsAsync()
        {
            using var operation = GetReader();
            return (await operation.Service.GetRepositoryIdsAsync()).ToArray();
        }

        #endregion

        #region IWriteRepoList Implementation

        async Task<int> IWriteRepoList.WriteAsync(RepositoryItem item, int projectId, bool repoOnly)
        {
            using var operation = GetWriter();
            var writer = operation.Service;
            int organizationId = 0;

            if (!repoOnly)
            {
                var organization = new Organization(item.Source, item.OrgName, item.OrgUrl);
                organizationId = await writer.SaveOrganizationAsync(organization);

                var project = new Project()
                {
                    Id = item.ProjectId,
                    Url = item.ProjectUrl,
                    Abbreviation = item.ProjectAbbreviation,
                    Description = item.ProjectDescription,
                    LastUpdate = item.ProjectLastUpdate,
                    Name = item.ProjectName,
                    Revision = item.ProjectRevision,
                    State = item.ProjectState,
                    Visibility = item.ProjectVisibility,
                    Deleted = item.ProjectIsDeleted
                };

                projectId = await writer.SaveProjectAsync(project, organizationId);
            }

            var repository = new Repository
            {
                Id = item.RepositoryId,
                DefaultBranch = item.RepositoryDefaultBranch,
                IsFork = item.RepositoryIsFork,
                Name = item.RepositoryName,
                RemoteUrl = item.RepositoryRemoteUrl,
                Size = item.RepositorySize,
                Url = item.RepositoryUrl,
                WebUrl = item.RepositoryWebUrl,
                Deleted = item.IsDeleted,
                LastCommitId = item.RepositoryLastCommitId,
                CreatedOn = item.RepositoryCreationDate,
                LastUpdatedOn = item.RepositoryLastUpdatedOn
            };

            await writer.SaveRepositoryAsync(repository, projectId);

            return projectId;
        }

        #endregion

        #region Private Methods

        private static DataStorage.StorageOperation<IStorageWriter> GetWriter()
        {
            return DataStorage.StorageFactory.GetStorageWriter();
        }

        private static DataStorage.StorageOperation<IStorageReader> GetReader()
        {
            return DataStorage.StorageFactory.GetStorageReader();
        }

        #endregion
    }
}
