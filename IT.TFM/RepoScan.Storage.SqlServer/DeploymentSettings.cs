using ProjectData;

using RepoScan.DataModels;

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

using DataStorage = Storage;

namespace RepoScan.Storage.SqlServer
{
    internal class DeploymentSettings : IWriteDeploymentSettings
    {
        #region IWriteDeploymentSettings implementation

        async Task IWriteDeploymentSettings.WriteAsync(ProjectData.FileItem file)
        {
            int pipelineId;
            using var readOperation = DataStorage.StorageFactory.GetStorageReader();
            var pipelines = await readOperation.Service.GetPipelinesByFileReferenceAsync(file.RepositoryId.ToString("D"), file.Path);

            foreach (var pipeline in pipelines)
            {
                if (pipeline == null)
                {
                    continue;
                }

                pipelineId = pipeline.Id;

                using var writeOperation = DataStorage.StorageFactory.GetStorageWriter();
                var writer = writeOperation.Service;

                await writer.DeleteDeploymentSettingsAsync(pipelineId);
                await writer.WriteDeploymentSettingsAsync(pipelineId, file.DeploymentSettings);
            }
        }

        async Task IWriteDeploymentSettings.WriteAsync(Guid projectId, int pipelineId, ProjectData.DeploymentSettings settings)
        {
            ProjectData.Pipeline pipeline;
            using (var readOperation = DataStorage.StorageFactory.GetStorageReader())
            {
                pipeline = await readOperation.Service.GetPipelineAsync(projectId.ToString("D"), pipelineId);
            }

            using var writeOperation = DataStorage.StorageFactory.GetStorageWriter();
            var writer = writeOperation.Service;

            await writer.DeleteDeploymentSettingsAsync(pipeline.Id);
            await writer.WriteDeploymentSettingsAsync(pipeline.Id, settings);
        }

        #endregion
    }
}
