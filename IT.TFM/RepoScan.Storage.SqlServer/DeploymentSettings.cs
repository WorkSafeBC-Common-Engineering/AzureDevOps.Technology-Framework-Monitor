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
            using var reader = DataStorage.StorageFactory.GetStorageReader();
            var pipelines = await reader.GetPipelinesByFileReferenceAsync(file.RepositoryId.ToString("D"), file.Path);

            foreach (var pipeline in pipelines)
            {
                if (pipeline == null)
                {
                    continue;
                }

                pipelineId = pipeline.Id;

                using var writer = DataStorage.StorageFactory.GetStorageWriter();

                await writer.DeleteDeploymentSettingsAsync(pipelineId);
                await writer.WriteDeploymentSettingsAsync(pipelineId, file.DeploymentSettings);
            }
        }

        async Task IWriteDeploymentSettings.WriteAsync(Guid projectId, int pipelineId, ProjectData.DeploymentSettings settings)
        {
            ProjectData.Pipeline pipeline;
            using (var reader = DataStorage.StorageFactory.GetStorageReader())
            {
                pipeline = await reader.GetPipelineAsync(projectId.ToString("D"), pipelineId);
            }

            using var writer = DataStorage.StorageFactory.GetStorageWriter();

            await writer.DeleteDeploymentSettingsAsync(pipeline.Id);
            await writer.WriteDeploymentSettingsAsync(pipeline.Id, settings);
        }

        #endregion
    }
}
