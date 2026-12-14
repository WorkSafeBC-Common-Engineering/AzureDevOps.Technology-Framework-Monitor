using Microsoft.Extensions.Logging;

using ProjectData;
using ProjectData.Interfaces;

using ProjectScanner;

using RepoScan.DataModels;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RepoScan.FileLocator
{
    public class PipelineScanner
    {
        #region Private Members

        private readonly ILogger<PipelineScanner> Logger;

        private IEnumerable<YamlPipeline> yamlPipelines = null;
        private readonly SemaphoreSlim pipelineReaderLock = new(1, 1);

        public PipelineScanner(ILogger<PipelineScanner> logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            Logger = logger;
        }

        #endregion

        #region Public Methods

        public static async Task ScanAsync(IScanner scanner, Guid projectId, string repositoryId)
        {
            var pipelineReader = StorageFactory.GetPipelineReader();
            var pipelineIds = new List<int>(await pipelineReader.GetPipelineIdsAsync(projectId.ToString()));

            var pipelines = await scanner.Pipelines(projectId, repositoryId);
            var pipelineWriter = StorageFactory.GetPipelineWriter();
            foreach (var pipeline in pipelines)
            {
                // Odd bit here: the file paths always have a leading slash, but not the paths in the YAML pipelines. So if not present, I will add the slash in those cases.
                // Otherwise we won't be able to link the yaml pipeline to a file
                if (pipeline.Type == "yaml" && !pipeline.Path.StartsWith('/'))
                {
                    pipeline.Path = $"/{pipeline.Path}";
                }

                await pipelineWriter.WriteAsync(pipeline);

                pipelineIds.Remove(pipeline.Id);
            }

            // remove any pipelines that are not being returned from the Scanner, must have been deleted.
            foreach (var id in pipelineIds)
            {
                await pipelineWriter.DeleteAsync(id);
            }
        }

        public async Task LinkPipelineToFileAsync(int totalThreads, string repositoryId)
        {
            Settings.Initialize();

            var repoReader = StorageFactory.GetRepoListReader();
            var fileReader = StorageFactory.GetFileItemReader();

            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = totalThreads
            };

            var repoIds = new List<string>();
            if (string.IsNullOrEmpty(repositoryId))
            {
                repoIds.AddRange(await repoReader.GetRepositoryIdsAsync());
            }
            else
            {
                repoIds.Add(repositoryId);
            }

            foreach (var repoId in repoIds)
            {
                var yamlFiles = (await fileReader.YamlReadAsync(repoId)).ToArray();
                if (yamlFiles.Length > 0)
                {
                    await EnsureYamlPipelinesAsync();
                }

                await Parallel.ForEachAsync(yamlFiles, options, async (file, cancellationToken) =>
                {
                    await LinkYamlPipelineAsync(repoId, file.Path);
                });
            }
        }

        public async Task ScanReleasesAsync(IScanner scanner, Guid projectId, string repositoryId)
        {
            var releases = await scanner.Releases(projectId, repositoryId);

            var pipelineWriter = StorageFactory.GetPipelineWriter();
            var deploymentWriter = StorageFactory.GetDeploymentSettingsWriter();

            foreach (var pipeline in releases)
            {
                Logger.LogInformation("Processing pipeline: {PipelineName}", pipeline.Name);
                var release = pipeline as Release;
                await pipelineWriter.WriteReleaseAsync(release);

                var deploymentSettings = await GetReleaseVariablesAsync(scanner, release);
                await deploymentWriter.WriteAsync(projectId, release.Id, deploymentSettings);
            }
        }

        #endregion

        #region Private Methods

        private async Task EnsureYamlPipelinesAsync()
        {
            await pipelineReaderLock.WaitAsync();
            try
            {
                if (yamlPipelines == null)
                {
                    IReadPipelines reader = StorageFactory.GetPipelineReader();
                    yamlPipelines = await reader.ReadYamlPipelinesAsync();
                }
            }
            finally
            {
                pipelineReaderLock.Release();
            }
        }

        private async Task LinkYamlPipelineAsync(string repositoryId, string filePath)
        {
            if (Parameters.Settings.ExtendedLogging)
            {
                Logger.LogInformation("Link Yaml Pipeline: Repository ID: {RepositoryId}, Path: {FilePath}", repositoryId, filePath);
            }

            // It is possible that multiple pipelines can be created from the same YAML file, so need to process each case
            var pipelines = yamlPipelines.Where(p => p.RepositoryId != null
                                                  && p.RepositoryId.Equals(repositoryId, StringComparison.InvariantCultureIgnoreCase)
                                                  && p.Path.Equals(filePath, StringComparison.InvariantCultureIgnoreCase));

            var writer = StorageFactory.GetPipelineWriter();
            foreach (var pipeline in pipelines)
            {
                if (Parameters.Settings.ExtendedLogging)
                {
                    Logger.LogInformation("Pipeline to File match: {Pipeline}", pipeline);
                }

                await writer.LinkToFileAsync(pipeline.PipelineId, pipeline.RepositoryId, filePath);
            }
        }

        private static async Task<DeploymentSettings> GetReleaseVariablesAsync(IScanner scanner, Release release)
        {
            var settings = await scanner.ReleaseVariablesAsync(release);
            return settings;
        }

        #endregion
    }
}
