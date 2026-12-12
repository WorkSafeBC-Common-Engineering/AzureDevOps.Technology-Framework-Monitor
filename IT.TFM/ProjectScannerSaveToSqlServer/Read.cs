using ProjectData;
using ProjectData.Interfaces;

using DbContext = ProjectScannerSaveToSqlServer.DataModels.ProjectScannerDB;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace ProjectScannerSaveToSqlServer
{
    public class Read : DbCore, IStorageReader
    {
        private readonly ILogger<FileItem> fileLogger;

        public Read(ILogger<Read> logger, ILogger<FileItem> fileLogger)
            : base(logger)
        {
            ArgumentNullException.ThrowIfNull(fileLogger);
            this.fileLogger = fileLogger;
        }

        #region Private Members

        private Organization organization = null;
        private const int yamlFileType = 10;

        #endregion

        #region IStorageReader Implementation

        void IStorageReader.Initialize(string configuration)
        {
            Initialize(configuration);
        }

        bool IStorageReader.IsDatabase
        {
            get { return true; }
        }

        async Task<Organization> IStorageReader.GetOrganizationAsync(string projectId, string repositoryId)
        {
            var dbOrganization = await GetOrganizationAsync();

            if (dbOrganization == null)
            {
                return null;
            }

            await context.Entry(dbOrganization).Reference(o => o.ScannerType).LoadAsync();
            ProjectSource source = Enum.Parse<ProjectSource>(dbOrganization.ScannerType.Value);
            organization = new Organization(source, dbOrganization.Name, dbOrganization.Uri);

            Project project;

            if (projectId == string.Empty)
            {
                await context.Entry(dbOrganization).Collection(o => o.Projects).LoadAsync();
                foreach (var dataProject in dbOrganization.Projects)
                {
                    project = new Project
                    {
                        Id = new Guid(dataProject.ProjectId),
                        Name = dataProject.Name,
                        Abbreviation = dataProject.Abbreviation,
                        Description = dataProject.Description,
                        LastUpdate = dataProject.LastUpdate ?? DateTime.MinValue,
                        Revision = dataProject.Revision,
                        State = dataProject.State,
                        Url = dataProject.Url,
                        Visibility = dataProject.Visibility,
                        Deleted = dataProject.Deleted,
                        NoScan = dataProject.NoScan
                    };

                    await GetRepositoriesForProjectAsync(dataProject, project);

                    organization.AddProject(project);
                }
            }

            else
            {
                var dbProject = await _compiledProjectQueryByProjectId(context, projectId)
                    ?? throw new InvalidOperationException($"Project '{projectId}' was not found.");

                project = new Project
                {
                    Name = dbProject.Name,
                    Id = new Guid(dbProject.ProjectId),
                    Abbreviation = dbProject.Abbreviation,
                    Description = dbProject.Description,
                    LastUpdate = dbProject.LastUpdate ?? DateTime.MinValue,
                    Revision = dbProject.Revision,
                    State = dbProject.State,
                    Url = dbProject.Url,
                    Visibility = dbProject.Visibility,
                    Deleted = dbProject.Deleted,
                    NoScan = dbProject.NoScan
                };

                if (repositoryId != string.Empty)
                {
                    var repository = await _compiledRepositoryQueryByRepositoryId(context, repositoryId);

                    if (repository != null)
                    {
                        await context.Entry(repository).Collection(r => r.Files).LoadAsync();
                        await context.Entry(repository).Collection(r => r.Pipelines).LoadAsync();
                        var repo = new Repository
                        {
                            Id = new Guid(repository.RepositoryId),
                            DefaultBranch = repository.DefaultBranch,
                            IsFork = repository.IsFork,
                            Name = repository.Name,
                            RemoteUrl = repository.RemoteUrl,
                            Size = repository.Size,
                            FileCount = repository.Files.Count,
                            PipelineCount = repository.Pipelines.Count,
                            Url = repository.Url,
                            WebUrl = repository.WebUrl,
                            Deleted = repository.Deleted,
                            LastCommitId = repository.LastCommitId,
                            NoScan = repository.NoScan
                        };

                        project.AddRepository(repo);
                    }
                }

                else
                {
                    await GetRepositoriesForProjectAsync(dbProject, project);
                }

                organization.AddProject(project);
            }

            return organization;
        }

        Repository IStorageReader.GetRepository()
        {
            throw new NotImplementedException();
        }

        async Task<Repository> IStorageReader.GetRepositoryAsync(Guid id)
        {
            Repository repository = null;
            var repoId = id.ToString("D");

            context.Database.SetCommandTimeout(3600);
            var repo = await _compiledRepositoryQueryByRepositoryIdNotDeleted(context, repoId);

            if (repo != null)
            {
                repository = new Repository
                {
                    DefaultBranch = repo.DefaultBranch,
                    Id = id,
                    IsFork = repo.IsFork,
                    Name = repo.Name,
                    RemoteUrl = repo.RemoteUrl,
                    Size = repo.Size,
                    Url = repo.Url,
                    WebUrl = repo.WebUrl,
                    OrgName = repo.Project.Organization.Name,
                    Deleted = repo.Deleted,
                    LastCommitId = repo.LastCommitId,
                    NoScan = repo.NoScan,
                    CreatedOn = repo.CreatedOn,
                    LastUpdatedOn = repo.LastUpdatedOn
                };
            }

            return repository;
        }

        async Task<IEnumerable<string>> IStorageReader.GetRepositoryIdsAsync()
        {
            var ids = new List<string>();
            await foreach (var id in _compiledRepositoryIds(context))
            {
                ids.Add(id);
            }

            return ids;
        }

        async Task<IEnumerable<FileItem>> IStorageReader.GetFilesAsync()
        {
            context.Database.SetCommandTimeout(300);
            var mainFiles = new List<DataModels.File>();
            await foreach (var mainFile in _compiledFiles(context))
            {
                mainFiles.Add(mainFile);
            }

            var files = new List<FileItem>();
            foreach (var mainFile in mainFiles)
            {
                FileItem fileItem;

                using (var localContext = GetConnection())
                {
                    localContext.Database.SetCommandTimeout(300);
                    var file = await _compiledFilesById(localContext, mainFile.Id);

                    var fileType = Enum.Parse<FileItemType>(file.FileType.Value);

                    fileItem = new FileItem(fileLogger)
                    {
                        Id = file.FileId,
                        FileType = fileType,
                        Path = file.Path,
                        Url = file.Url,
                        StorageId = file.Id,
                        RepositoryId = new Guid(file.Repository.RepositoryId)
                    };

                    var pkgRefs = file.FileReferences
                                      .Where(pr => pr.FileReferenceTypeId == RefTypePkg)
                                      .Select(pr => new PackageReference
                                      {
                                          Id = pr.Name,
                                          PackageType = pr.PackageType,
                                          Version = pr.Version,
                                          VersionComparator = pr.VersionComparator,
                                          FrameworkVersion = pr.FrameworkVersion
                                      });

                    fileItem.PackageReferences.AddRange(pkgRefs);

                    var refs = file.FileReferences
                                   .Where(r => r.FileReferenceTypeId == RefTypeFile)
                                   .Select(r => r.Name);

                    fileItem.References.AddRange(refs);

                    var urlRefs = file.FileReferences
                                      .Where(ur => ur.FileReferenceTypeId == RefTypeUrl)
                                      .Select(ur => new UrlReference
                                      {
                                          Url = ur.Name,
                                          Path = ur.Path
                                      });

                    fileItem.UrlReferences.AddRange(urlRefs);

                    var properties = file.FileProperties
                         .Where(p => p.FilePropertyType.Id == PropertyTypeProperty)
                         .Select(p => new { Key = p.Name, p.Value });

                    foreach (var property in properties)
                    {
                        fileItem.Properties.Add(property.Key, property.Value);
                    }

                    var filterItems = file.FileProperties
                                          .Where(fi => fi.PropertyTypeId == PropertyTypeFilteredItem)
                                          .Select(fi => new { Key = fi.Name, fi.Value });

                    foreach (var filterItem in filterItems)
                    {
                        fileItem.FilteredItems.Add(filterItem.Key, filterItem.Value);
                    }
                }

                files.Add(fileItem);
            }

            return files;
        }

        async Task<IEnumerable<FileItem>> IStorageReader.GetFilesAsync(string id)
        {
            var files = new List<FileItem>();
            context.Database.SetCommandTimeout(3600);
            var fileList = await context.Files
                .Include(f => f.FileType)
                .Include(f => f.Repository)
                .Where(f => f.Repository.RepositoryId == id)
                .ToArrayAsync();

            foreach (var mainFile in fileList)
            {
                FileItem fileItem;

                var fileType = Enum.Parse<FileItemType>(mainFile.FileType.Value);

                fileItem = new FileItem(fileLogger)
                {
                    Id = mainFile.FileId,
                    FileType = fileType,
                    Path = mainFile.Path,
                    Url = mainFile.Url,
                    StorageId = mainFile.Id,
                    RepositoryId = new Guid(mainFile.Repository.RepositoryId),
                    CommitId = mainFile.CommitId
                };

                context.Database.SetCommandTimeout(3600);
                await foreach (var reference in _compiledFileReferencesByFileId(context, mainFile.Id, RefTypePkg))
                {
                    fileItem.PackageReferences.Add(new PackageReference
                    {
                        Id = reference.Name,
                        PackageType = reference.PackageType,
                        Version = reference.Version,
                        VersionComparator = reference.VersionComparator,
                        FrameworkVersion = reference.FrameworkVersion
                    });
                }

                context.Database.SetCommandTimeout(3600);
                await foreach (var reference in _compiledFileReferencesByFileId(context, mainFile.Id, RefTypeFile))
                {
                    fileItem.References.Add(reference.Name);
                }

                context.Database.SetCommandTimeout(3600);
                await foreach (var reference in _compiledFileReferencesByFileId(context, mainFile.Id, RefTypeUrl))
                {
                    fileItem.UrlReferences.Add(new UrlReference
                    {
                        Url = reference.Name,
                        Path = reference.Path
                    });
                }

                context.Database.SetCommandTimeout(3600);
                await foreach (var property in _compiledFilePropertiesByFileId(context, mainFile.Id, PropertyTypeProperty))
                {
                    fileItem.Properties.Add(property.Name, property.Value);
                }

                context.Database.SetCommandTimeout(3600);
                await foreach (var filterItem in _compiledFilePropertiesByFileId(context, mainFile.Id, PropertyTypeFilteredItem))
                {
                    fileItem.FilteredItems.Add(filterItem.Name, filterItem.Value);
                }

                files.Add(fileItem);
            }
            return files.AsEnumerable();
        }

        async Task<IEnumerable<FileItem>> IStorageReader.GetYamlFilesAsync(string id)
        {
            context.Database.SetCommandTimeout(3600);
            var files = new List<FileItem>();

            await foreach (var mainFile in _compiledGetYamlFilesByRepositoryId(context, id))
            {
                var fileItem = new FileItem(fileLogger)
                {
                    Id = mainFile.FileId,
                    FileType = FileItemType.YamlPipeline,
                    Path = mainFile.Path,
                    Url = mainFile.Url,
                    StorageId = mainFile.Id,
                    RepositoryId = new Guid(mainFile.Repository.RepositoryId),
                    CommitId = mainFile.CommitId
                };

                files.Add(fileItem);
            }

            return files;
        }

        async Task<IEnumerable<Pipeline>> IStorageReader.GetPipelinesByTypeAsync(string pipelineType)
        {
            if (pipelineType != Pipeline.pipelineTypeYaml && pipelineType != Pipeline.pipelineTypeClassic)
            {
                throw new ArgumentOutOfRangeException(nameof(pipelineType), $"Invalid pipeline type specified ({pipelineType}). Must be one of ({Pipeline.pipelineTypeYaml}, {Pipeline.pipelineTypeClassic}).");
            }

            var pipelineList = new List<Pipeline>();

            context.Database.SetCommandTimeout(300);
            var pipelines = new List<DataModels.Pipeline>();
            await foreach (var dbPipeline in _compiledGetPipelinesByType(context, pipelineType))
            {
                pipelines.Add(dbPipeline);
            }

            foreach (var dbPipeline in pipelines)
            {
                var file = await context.Files.SingleOrDefaultAsync(f => f.Id == dbPipeline.FileId);

                Pipeline pipeline = new()
                {
                    Id = dbPipeline.Id,
                    ProjectId = dbPipeline?.Project?.ProjectId,
                    RepositoryId = dbPipeline?.Repository?.RepositoryId,
                    Name = dbPipeline.Name,
                    Folder = dbPipeline.Folder,
                    Revision = dbPipeline.Revision,
                    Url = dbPipeline.Url,
                    Type = dbPipeline.Type,
                    PipelineType = dbPipeline.Type,
                    Path = dbPipeline.Path,
                    FileId = file?.FileId,
                    RunId = dbPipeline.RunId,
                    State = dbPipeline.State,
                    Result = dbPipeline.Result,
                    LastRunStart = dbPipeline.LastRunStart,
                    LastRunEnd = dbPipeline.LastRunEnd,
                    LastRunUrl = dbPipeline.LastRunUrl
                };

                pipelineList.Add(pipeline);
            }

            return pipelineList.AsEnumerable();
        }

        async Task<IEnumerable<Pipeline>> IStorageReader.GetPipelinesAsync(string repositoryId)
        {
            var pipelines = await context.Pipelines.Where(p => p.Repository.RepositoryId == repositoryId)
                                             .Select(p => new Pipeline
                                             {
                                                 Id = p.PipelineId,
                                                 ProjectId = p.Project.ProjectId,
                                                 RepositoryId = p.Repository.RepositoryId,
                                                 Name = p.Name,
                                                 Folder = p.Folder,
                                                 Revision = p.Revision,
                                                 Url = p.Url,
                                                 Type = p.Type,
                                                 PipelineType = p.PipelineType,
                                                 Path = p.Path,
                                                 YamlType = p.YamlType,
                                                 BlueprintApplicationType = string.Empty,
                                                 SuppressCD = p.SuppressCD,
                                                 Portfolio = p.Portfolio,
                                                 Product = p.Product,
                                                 RunId = p.RunId,
                                                 State = p.State,
                                                 Result = p.Result,
                                                 LastRunStart = p.LastRunStart,
                                                 LastRunEnd = p.LastRunEnd,
                                                 LastRunUrl = p.LastRunUrl
                                             }).ToArrayAsync();

            return pipelines;
        }

        async Task<IEnumerable<Pipeline>> IStorageReader.GetPipelinesAsync(string repositoryId, string filePath)
        {
            var repository = await context.Repositories.Include(r => r.Project)
                .SingleOrDefaultAsync(r => !r.Deleted && r.RepositoryId == repositoryId)
                ?? throw new InvalidOperationException($"Repository '{repositoryId}' was not found or is deleted.");
            var projectId = repository.Project.ProjectId;

            var file = await _compiledFileByRepositoryAndPath(context, repositoryId, filePath)
                ?? throw new InvalidOperationException($"File '{filePath}' was not found in repository '{repositoryId}'.");

            var pipelines = new List<DataModels.Pipeline>();
            await foreach (var pipeline in _compiledGetPipelinesByRepositoryAndFile(context, repositoryId, file.Id))
            {
                pipelines.Add(pipeline);
            }

            return [.. pipelines.Select(p => new Pipeline
            {
                Id = p.PipelineId,
                ProjectId = projectId,
                RepositoryId = p.Repository.RepositoryId,
                FileId = file.FileId,
                Name = p.Name,
                Folder = p.Folder,
                Revision = p.Revision,
                Url = p.Url,
                Type = p.Type,
                PipelineType = p.PipelineType,
                Path = p.Path,
                YamlType = p.YamlType,
                BlueprintApplicationType = p.BlueprintType?.Value ?? string.Empty,
                SuppressCD = p.SuppressCD,
                Portfolio = p.Portfolio,
                Product = p.Product,
                RunId = p.RunId,
                State = p.State,
                Result = p.Result,
                LastRunStart = p.LastRunStart,
                LastRunEnd = p.LastRunEnd,
                LastRunUrl = p.LastRunUrl
            })];
        }

        async Task<IEnumerable<int>> IStorageReader.GetPipelineIdsForProjectAsync(string projectId)
        {
            var project = await _compiledProjectQueryByProjectId(context, projectId)
                ?? throw new InvalidOperationException($"Project '{projectId}' was not found.");

            var pipelineIds = new List<int>();
            await foreach (var pipelineId in _compiledGetPipelineIdsByProject(context, project.Id))
            {
                pipelineIds.Add(pipelineId);
            }

            return pipelineIds;
        }

        async Task<IEnumerable<NuGetFeed>> IStorageReader.GetNuGetFeedsAsync()
        {
            var feeds = new List<NuGetFeed>();
            await foreach (var feed in _compiledGetNuGetFeeds(context))
            {
                feeds.Add(new NuGetFeed
                {
                    Name = feed.Name,
                    FeedUrl = feed.FeedUrl,
                    ProjectId = feed.Project?.ProjectId
                });
            }

            return feeds;
        }

        async Task<IEnumerable<FileItem>> IStorageReader.GetFilesWithPropertiesAsync(FileItemType fileType, string propertyId, string propertyValue)
        {
            var properties = context.FileProperties
                                    .Where(p => p.File.FileType.Value == fileType.ToString());

            if (!string.IsNullOrEmpty(propertyValue))
            {
                properties = properties.Where(p => p.Name == propertyId);

                if (!string.IsNullOrEmpty(propertyValue))
                { 
                    properties = properties.Where(p => p.Value == propertyValue);
                }
            }

            var fileData = await properties.Select(p => p.File)
                                           .Distinct()
                                           .Select(f => new
                                           {
                                               f.FileId,
                                               f.Path,
                                               f.Url,
                                               f.Id,
                                               f.Repository.RepositoryId,
                                               f.CommitId
                                           })
                                           .ToArrayAsync();

            var files = fileData.Select(f => new FileItem(fileLogger)
                                  {
                                      Id = f.FileId,
                                      FileType = fileType,
                                      Path = f.Path,
                                      Url = f.Url,
                                      StorageId = f.Id,
                                      RepositoryId = new Guid(f.RepositoryId),
                                      CommitId = f.CommitId
                                  })
                                  .ToArray();

            return files.AsEnumerable();            
        }

        async Task<Pipeline[]> IStorageReader.GetPipelinesByFileReferenceAsync(string repositoryId, string path)
        {
            var files = context.Files.Where(f => f.Repository.RepositoryId == repositoryId && f.Path.ToLower().Equals(path.ToLower()));
            if (files == null)
            {
                return null;
            }

            DataModels.File file;
            if (files.Count() > 1)
            {
                Logger.LogDebug("GetPipelineByFileReferenceAsync: returning multiple files");
            }

            file = await files.FirstAsync();
            var pipelines = context.Pipelines.Where(p => p.FileId == file.Id);

            var pipelineList = new List<Pipeline>();

            foreach (var pipeline in pipelines)
            {
                if (pipeline == null)
                {
                    return null;
                }

                pipelineList.Add(new Pipeline
                {
                    Id = pipeline.Id,
                    ProjectId = pipeline.Project.ProjectId,
                    RepositoryId = pipeline.Repository.RepositoryId,
                    Name = pipeline.Name,
                    Folder = pipeline.Folder,
                    Revision = pipeline.Revision,
                    Url = pipeline.Url,
                    Type = pipeline.Type,
                    PipelineType = pipeline.PipelineType,
                    Path = pipeline.Path,
                    YamlType = pipeline.YamlType,
                    BlueprintApplicationType = pipeline.BlueprintType?.Value ?? string.Empty,
                    Portfolio = pipeline.Portfolio,
                    Product = pipeline.Product,
                });
            }

            return [.. pipelineList];
        }

        async Task<Pipeline> IStorageReader.GetPipelineAsync(string projectId, int pipelineId)
        {
            var pipeline = context.Projects.Single(p => p.ProjectId == projectId)
                                  .Pipelines.Single(p => p.PipelineId == pipelineId && p.Type.Equals("release", StringComparison.OrdinalIgnoreCase));

            return new Pipeline
            {
                Id = pipeline.Id,
                ProjectId = pipeline.Project.ProjectId,
                Name = pipeline.Name,
                Folder = pipeline.Folder,
                Revision = pipeline.Revision,
                Url = pipeline.Url,
                Type = pipeline.Type,
                PipelineType = pipeline.PipelineType,
                Path = pipeline.Path,
                YamlType = pipeline.YamlType,
                BlueprintApplicationType = pipeline.BlueprintType?.Value ?? string.Empty,
                Portfolio = pipeline.Portfolio,
                Product = pipeline.Product,
            };
        }

        IEnumerable<EolVersion> IStorageReader.GetEolVersions()
        {
            var versions = context.EolVersions.AsNoTracking().ToArray();

            var eolVersions = versions.Select(v => new EolVersion { Version = v.Version, EolDate = v.EolDate });

            return eolVersions.AsEnumerable();
        }

        async Task<IEnumerable<EolVersion>> IStorageReader.GetEolVersionsAsync()
        {
            var versions = await context.EolVersions.AsNoTracking().ToArrayAsync();

            return [.. versions.Select(v => new EolVersion { Version = v.Version, EolDate = v.EolDate })];
        }

        Task<IEnumerable<Pipeline>> IStorageReader.FindPipelinesAsync(string projectId, string repositoryId, string portfolio, string product)
        {
            return FindPipelinesAsync(projectId, repositoryId, portfolio, product);
        }

        #endregion

        #region Private Methods and Properties

        private async Task<DataModels.Organization> GetOrganizationAsync()
        {
            context.Database.SetCommandTimeout(300);

            var dbOrganization = await _compiledOrganizationQuery(context, organizationId);

            organizationId = dbOrganization == null ? 0 : dbOrganization.Id;

            return dbOrganization;
        }

        private async Task GetRepositoriesForProjectAsync(DataModels.Project dataProject, Project project)
        {
            await context.Entry(dataProject).Collection(p => p.Repositories).LoadAsync();
            foreach (var repo in dataProject.Repositories)
            {
                await context.Entry(repo).Collection(r => r.Files).LoadAsync();
                var repository = new Repository
                {
                    Id = new Guid(repo.RepositoryId),
                    DefaultBranch = repo.DefaultBranch,
                    IsFork = repo.IsFork,
                    Name = repo.Name,
                    RemoteUrl = repo.RemoteUrl,
                    Size = repo.Size,
                    FileCount = repo.Files.Count,
                    Url = repo.Url,
                    WebUrl = repo.WebUrl,
                    Deleted = repo.Deleted,
                    LastCommitId = repo.LastCommitId,
                    NoScan = repo.NoScan
                };

                project.AddRepository(repository);
            }
        }

        private async Task<IEnumerable<Pipeline>> FindPipelinesAsync(string projectId, string repositoryId, string portfolio, string product)
        {
            List<Pipeline> pipelines = [];

            var project = await _compiledProjectQueryByProjectId(context, projectId)
                ?? throw new InvalidOperationException($"Project '{projectId}' was not found.");

            var repository = await _compiledRepositoryQueryByRepositoryId(context, repositoryId)
                ?? throw new InvalidOperationException($"Repository '{repositoryId}' was not found or is deleted.");

            var pipelinesData = await context.Pipelines
                                             .Include(p => p.BlueprintType)
                                             .Where(p => p.ProjectId == project.Id
                                                      && p.RepositoryId == repository.Id
                                                      && p.Portfolio == portfolio
                                                      && p.Product == product)
                                             .ToArrayAsync();

            foreach (var item in pipelinesData)
            {
                var file = await context.Files.SingleOrDefaultAsync(f => f.Id == item.FileId)
                    ?? throw new InvalidOperationException($"File for pipeline '{item.PipelineId}' was not found.");

                pipelines.Add(new Pipeline
                {
                    Id = item.PipelineId,
                    ProjectId = projectId,
                    RepositoryId = repositoryId,
                    FileId = file.FileId,
                    Name = item.Name,
                    Folder = item.Folder,
                    Revision = item.Revision,
                    Url = item.Url,
                    Type = item.Type,
                    PipelineType = item.PipelineType,
                    Path = item.Path,
                    YamlType = item.YamlType,
                    BlueprintApplicationType = item.BlueprintType?.Value ?? string.Empty,
                    SuppressCD = item.SuppressCD,
                    Portfolio = item.Portfolio,
                    Product = item.Product
                });
            }

            return pipelines.AsEnumerable();
        }

        #endregion

        #region Compiled Link Queries

        private static readonly Func<DbContext, int, Task<DataModels.Organization>> _compiledOrganizationQuery
            = EF.CompileAsyncQuery((DbContext context, int orgId) => context.Organizations
                                                                            .OrderBy(o => o.Id)
                                                                            .Where(o => o.Id > orgId)
                                                                            .FirstOrDefault());

        private static readonly Func<DbContext, string, Task<DataModels.Project>> _compiledProjectQueryByProjectId
            = EF.CompileAsyncQuery((DbContext context, string projectId) => context.Projects
                                                                                   .SingleOrDefault(p => p.ProjectId == projectId));

        private static readonly Func<DbContext, string, Task<DataModels.Repository>> _compiledRepositoryQueryByRepositoryId
            = EF.CompileAsyncQuery((DbContext context, string repositoryId) => context.Repositories
                                                                                      .SingleOrDefault(r => !r.Deleted && r.RepositoryId == repositoryId));

        private static readonly Func<DbContext, string, Task<DataModels.Repository>> _compiledRepositoryQueryByRepositoryIdNotDeleted
            = EF.CompileAsyncQuery((DbContext context, string repositoryId) => context.Repositories
                                                                                      .SingleOrDefault(r => r.RepositoryId == repositoryId
                                                                                                         && !r.Deleted && !r.Project.Deleted));

        private static readonly Func<DbContext, IAsyncEnumerable<string>> _compiledRepositoryIds
            = EF.CompileAsyncQuery((DbContext context) => context.Repositories
                                                                 .Select(r => r.RepositoryId));

        private static readonly Func<DbContext, IAsyncEnumerable<DataModels.File>> _compiledFiles
            = EF.CompileAsyncQuery((DbContext context) => context.Files);

        private static readonly Func<DbContext, int, Task<DataModels.File>> _compiledFilesById
            = EF.CompileAsyncQuery((DbContext context, int fileId) => context.Files
                                                                             .SingleOrDefault(f => f.Id == fileId));

        private static readonly Func<DbContext, string, IAsyncEnumerable<DataModels.File>> _compiledFilesByRepositoryId
            = EF.CompileAsyncQuery((DbContext context, string repositoryId) => context.Files
                                                                                      .Where(f => f.Repository.RepositoryId == repositoryId));

        private static readonly Func<DbContext, string, string, Task<DataModels.File>> _compiledFileByRepositoryAndPath
            = EF.CompileAsyncQuery((DbContext context, string repositoryId, string filePath) => context.Files
                                                                                                       .SingleOrDefault(f => f.Repository.RepositoryId == repositoryId
                                                                                                                          && f.Path == filePath));

        private static readonly Func<DbContext, int, int, IAsyncEnumerable<DataModels.FileReference>> _compiledFileReferencesByFileId
            = EF.CompileAsyncQuery((DbContext context, int fileId, int fileRefType) => context.FileReferences
                                                                                              .Where(fr => fr.FileId == fileId
                                                                                                        && fr.FileReferenceTypeId == fileRefType));

        private static readonly Func<DbContext, int, int, IAsyncEnumerable<DataModels.FileProperty>> _compiledFilePropertiesByFileId
            = EF.CompileAsyncQuery((DbContext context, int fileId, int filePropertyType) => context.FileProperties
                                                                                                   .Where(fp => fp.FileId == fileId
                                                                                                             && fp.PropertyTypeId == filePropertyType));

        private static readonly Func<DbContext, string, IAsyncEnumerable<DataModels.File>> _compiledGetYamlFilesByRepositoryId
            = EF.CompileAsyncQuery((DbContext context, string repositoryId) => context.Files
                                                                                      .Include(f => f.Repository)
                                                                                      .Where(f => f.Repository.RepositoryId == repositoryId
                                                                                               && f.FileTypeId == yamlFileType));

        private static readonly Func<DbContext, string, IAsyncEnumerable<DataModels.Pipeline>> _compiledGetPipelinesByType
            = EF.CompileAsyncQuery((DbContext context, string pipelineType) => context.Pipelines
                                                                                      .Include(p => p.Project)
                                                                                      .Include(p => p.Repository)
                                                                                      .Where(p => p.Type == pipelineType));

        private static readonly Func<DbContext, string, int, IAsyncEnumerable<DataModels.Pipeline>> _compiledGetPipelinesByRepositoryAndFile
            = EF.CompileAsyncQuery((DbContext context, string repositoryId, int fileId) => context.Pipelines
                                                                                                       .Include(p => p.Repository)
                                                                                                       .Include(p => p.BlueprintType)
                                                                                                       .Where(p => p.Repository.RepositoryId == repositoryId
                                                                                                                && p.FileId == fileId
                                                                                                                && p.Type != Pipeline.pipelineTypeRelease));

        private static readonly Func<DbContext, int, IAsyncEnumerable<int>> _compiledGetPipelineIdsByProject
            = EF.CompileAsyncQuery((DbContext context, int projectId) => context.Pipelines
                                                                                   .Where(p => p.ProjectId == projectId
                                                                                            && p.Type != Pipeline.pipelineTypeRelease)
                                                                                   .Select(p => p.PipelineId));

        private static readonly Func<DbContext, IAsyncEnumerable<DataModels.NuGetFeed>> _compiledGetNuGetFeeds
            = EF.CompileAsyncQuery((DbContext context) => context.NuGetFeeds.Include(f => f.Project));

        #endregion
    }
}
