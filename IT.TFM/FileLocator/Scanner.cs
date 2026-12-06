using ProjectScanner;

using RepoScan.DataModels;

using System;
using System.Threading.Tasks;

namespace RepoScan.FileLocator
{
    public class Scanner
    {
        private readonly PipelineScanner pipelineScanner;

        public Scanner(PipelineScanner pipelineScanner)
        {
            ArgumentNullException.ThrowIfNull(pipelineScanner);
            this.pipelineScanner = pipelineScanner;
        }

        #region Private Members

        private readonly Guid scanId = Guid.NewGuid();
        private readonly DateTime scanTime = DateTime.UtcNow;

        #endregion

        #region Public Methods

        public async Task ScanAsync(string projectId, string repositoryId, string[] excludedProjects)
        {
            IWriteRepoList writer = StorageFactory.GetRepoListWriter();

            Settings.Initialize();

            foreach (var name in Settings.Scanners)
            {
                var scanner = ScannerFactory.GetScanner(name);

                var organization = scanner.GetOrganization();

                await foreach (var project in scanner.Projects(projectId, excludedProjects))
                {
                    bool repoOnly = false;

                    var repos = await scanner.Repositories(project, repositoryId);
                    var dbProjectId = 0;

                    foreach (var repo in repos)
                    {
                        var repoItem = new RepositoryItem
                        {
                            ScanID = scanId,
                            ScanTime = scanTime,
                            Source = organization.Source,
                            OrgName = organization.Name,
                            OrgUrl = organization.Url,
                            ProjectName = project.Name,
                            ProjectId = project.Id,
                            ProjectAbbreviation = project.Abbreviation,
                            ProjectDescription = project.Description,
                            ProjectLastUpdate = project.LastUpdate,
                            ProjectRevision = project.Revision,
                            ProjectState = project.State,
                            ProjectUrl = project.Url,
                            ProjectVisibility = project.Visibility,
                            RepositoryId = repo.Id,
                            RepositoryName = repo.Name,
                            RepositoryDefaultBranch = repo.DefaultBranch,
                            RepositoryIsFork = repo.IsFork,
                            RepositorySize = repo.Size,
                            RepositoryUrl = repo.Url,
                            RepositoryRemoteUrl = repo.RemoteUrl,
                            RepositoryWebUrl = repo.WebUrl,
                            RepositoryLastCommitId = repo.LastCommitId,
                            RepositoryCreationDate = repo.CreatedOn,
                            RepositoryLastUpdatedOn = repo.LastUpdatedOn
                        };

                        // Write repo item to queue
                        dbProjectId = await writer.WriteAsync(repoItem, dbProjectId, repoOnly);
                        repoOnly = true;
                    }

                    await PipelineScanner.ScanAsync(scanner, project.Id, repositoryId);

                    await PipelineScanner.ScanReleasesAsync(scanner, project.Id, repositoryId);
                }
            }
        }

        #endregion
    }
}
