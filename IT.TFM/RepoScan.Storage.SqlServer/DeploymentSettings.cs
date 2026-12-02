using DataStorage = Storage;

using RepoScan.DataModels;

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace RepoScan.Storage.SqlServer
{
    internal class DeploymentSettings : IWriteDeploymentSettings
    {
        #region IWriteDeploymentSettings implementation

        async Task IWriteDeploymentSettings.WriteAsync(ProjectData.FileItem file)
        {
            int pipelineId;
            using (var reader = DataStorage.StorageFactory.GetStorageReader())
            {
                var pipeline = await reader.GetPipelineByFileReferenceAsync(file.RepositoryId.ToString("D"), file.Path);
                if (pipeline == null)
                {
                    return;
                }

                pipelineId = pipeline.Id;
            }

            using var writer = DataStorage.StorageFactory.GetStorageWriter();

            await writer.DeleteDeploymentSettingsAsync(pipelineId);
            await writer.WriteDeploymentSettingsAsync(pipelineId, file.DeploymentSettings);
        }

        #endregion
    }
}
