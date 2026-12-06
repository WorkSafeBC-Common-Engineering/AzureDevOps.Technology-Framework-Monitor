using ProjectData.Interfaces;

using RepoScan.DataModels;
using DataStorage = Storage;
using System.Collections.Generic;
using System.Linq;
using ProjectData;
using System;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    internal class Pipeline : IReadPipelines, IWritePipeline
    {
        #region IWritePipeline Members

        async Task IWritePipeline.WriteAsync(ProjectData.Pipeline pipeline)
        {
            using var writer = GetWriter();

            await writer.SavePipelineAsync(pipeline);
        }

        async Task IWritePipeline.WriteReleaseAsync(Release release)
        {
            using var writer = GetWriter();

            await writer.SaveReleaseAsync(release);
        }

        async Task IWritePipeline.LinkToFileAsync(int pipelineId, string repositoryId, string filePath)
        {
            using var writer = GetWriter();
            await writer.LinkPipelineToFileAsync(pipelineId, repositoryId, filePath);
        }

        async Task IWritePipeline.AddPropertiesAsync(ProjectData.FileItem file)
        {
            using var reader = GetReader();
            using var writer = GetWriter();

            var pipelines = await reader.GetPipelinesAsync(file.RepositoryId.ToString("D"), file.Path);
            foreach (var pipeline in pipelines)
            {
                foreach (var key in file.PipelineProperties.Keys)
                {
                    var value = file.PipelineProperties[key];
                    switch (key)
                    {
                        case "template":
                            pipeline.YamlType = value;
                            break;

                        case "portfolio":
                            pipeline.Portfolio = value;
                            break;

                        case "product":
                            pipeline.Product = value;
                            break;

                        case "blueprintType":
                            pipeline.BlueprintApplicationType = value;
                            break;

                        case "suppressCD":
                            pipeline.SuppressCD = !value.Equals("false", StringComparison.CurrentCultureIgnoreCase);
                            break;
                    }
                }

                await writer.SavePipelineAsync(pipeline);
            }
        }

        async Task IWritePipeline.DeleteAsync(int id)
        {
            using var writer = GetWriter();
            await writer.DeletePipelineAsync(id);
        }

        #endregion

        #region IReadPipelines Implementation

        async Task<IEnumerable<YamlPipeline>> IReadPipelines.ReadYamlPipelinesAsync()
        {
            using var reader = GetReader();
            var pipelines = await reader.GetPipelinesByTypeAsync(ProjectData.Pipeline.pipelineTypeYaml);
            return pipelines.Select(p => new YamlPipeline
                                   {
                                       PipelineId = p.Id,
                                       RepositoryId = p.RepositoryId,
                                       Name = p.Name,
                                       Path = p.Path,
                                       FileId = p.FileId
                                   })
                            .ToArray()
                            .AsEnumerable();
        }

        async Task<IEnumerable<int>> IReadPipelines.GetPipelineIdsAsync(string projectId)
        {
            using var reader = GetReader();
            return await reader.GetPipelineIdsForProjectAsync(projectId);
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.FindPipelinesAsync(ProjectData.FileItem file)
        {
            using var reader = GetReader();
            return await reader.GetPipelinesAsync(file.RepositoryId.ToString("D"), file.Path);
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.GetPipelinesAsync(string repositoryId)
        {
            using var reader = GetReader();
            return await reader.GetPipelinesAsync(repositoryId);
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.FindPipelinesAsync(Guid projectId, Guid repositoryId, string portfolio, string product)
        {
            using var reader = GetReader();

            var project = projectId.ToString("D");
            var repository = repositoryId.ToString("D");

            return await reader.FindPipelinesAsync(project, repository, portfolio, product);
        }

        #endregion

        #region Private Methods

        private static IStorageWriter GetWriter()
        {
            return DataStorage.StorageFactory.GetStorageWriter();
        }

        private static IStorageReader GetReader()
        {
            return DataStorage.StorageFactory.GetStorageReader();
        }

        #endregion
    }
}
