using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ProjectScannerSaveToSqlServer.DataModels
{
    public class PipelineDeploymentSetting
    {
        public PipelineDeploymentSetting()
        {
            PipelineDeploymentVariables = [];
        }

        public int Id { get; set; }

        public int PipelineId { get; set; }

        [StringLength(50)]
        public string Environment { get; set; }

        public bool Active { get; set; }

        [StringLength(50)]
        public string EnvironmentName { get; set; }

        [StringLength(100)]
        public string Pool { get; set; }

        [StringLength(50)]
        public string VmImage { get; set; }

        public virtual Pipeline Pipeline { get; set; }

        public virtual ICollection<PipelineDeploymentVariable> PipelineDeploymentVariables { get; set; }
    }
}
