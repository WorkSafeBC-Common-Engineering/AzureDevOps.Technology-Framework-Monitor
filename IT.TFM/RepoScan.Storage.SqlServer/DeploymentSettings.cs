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

        #endregion
    }
}
