using System.ComponentModel.DataAnnotations;

namespace ProjectScannerSaveToSqlServer.DataModels
{
    public class PipelineDeploymentVariable
    {
        public int Id { get; set; }

        public int DeploymentSettingsId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Value { get; set; } = string.Empty;

        public virtual PipelineDeploymentSetting DeploymentSettings { get; set; }
    }
}
