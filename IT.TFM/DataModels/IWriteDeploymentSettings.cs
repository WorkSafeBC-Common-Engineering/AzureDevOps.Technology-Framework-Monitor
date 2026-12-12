using ProjectData;

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace RepoScan.DataModels
{
    public interface IWriteDeploymentSettings
    {
        Task WriteAsync(ProjectData.FileItem file);

        Task WriteAsync(Guid projectId, int pipelineId, DeploymentSettings settings);
    }
}
