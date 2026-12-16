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
            using var operation = GetWriter();

            await operation.Service.SavePipelineAsync(pipeline);
        }

        async Task IWritePipeline.WriteReleaseAsync(Release release)
        {
            using var operation = GetWriter();

            await operation.Service.SaveReleaseAsync(release);
        }

        async Task IWritePipeline.LinkToFileAsync(int pipelineId, string repositoryId, string filePath)
        {
            using var operation = GetWriter();
            await operation.Service.LinkPipelineToFileAsync(pipelineId, repositoryId, filePath);
        }

        async Task IWritePipeline.AddPropertiesAsync(ProjectData.FileItem file)
        {
            using var readOperation = GetReader();
            using var writeOperation = GetWriter();
            var reader = readOperation.Service;
            var writer = writeOperation.Service;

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
            using var operation = GetWriter();
            await operation.Service.DeletePipelineAsync(id);
        }

        #endregion

        #region IReadPipelines Implementation

        async Task<IEnumerable<YamlPipeline>> IReadPipelines.ReadYamlPipelinesAsync()
        {
            using var operation = GetReader();
            var pipelines = await operation.Service.GetPipelinesByTypeAsync(ProjectData.Pipeline.pipelineTypeYaml);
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
            using var operation = GetReader();
            return (await operation.Service.GetPipelineIdsForProjectAsync(projectId)).ToArray();
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.FindPipelinesAsync(ProjectData.FileItem file)
        {
            using var operation = GetReader();
            return (await operation.Service.GetPipelinesAsync(file.RepositoryId.ToString("D"), file.Path)).ToArray();
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.GetPipelinesAsync(string repositoryId)
        {
            using var operation = GetReader();
            return (await operation.Service.GetPipelinesAsync(repositoryId)).ToArray();
        }

        async Task<IEnumerable<ProjectData.Pipeline>> IReadPipelines.FindPipelinesAsync(Guid projectId, Guid repositoryId, string portfolio, string product)
        {
            using var operation = GetReader();

            var project = projectId.ToString("D");
            var repository = repositoryId.ToString("D");

            return (await operation.Service.FindPipelinesAsync(project, repository, portfolio, product)).ToArray();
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
