namespace AzureDevOps.Models
{
    internal class AzDoReleaseVariables
    {
        public bool IsDisabled { get; set; }

        public Dictionary<string, AzDoReleaseVariable> Variables { get; set; } = [];

        public int[] VariableGroups { get; set; } = [];

        public AzDoReleaseEnvironment[] Environments { get; set; } = [];
    }

    internal class AzDoReleaseVariable
    {
        public string? Value { get; set; }
    }

    internal class AzDoReleaseEnvironment
    {
        public string? Name { get; set; }
        public Dictionary<string, AzDoReleaseVariable> Variables { get; set; } = [];
        public int[] VariableGroups { get; set; } = [];
        public Deployphase[] DeployPhases { get; set; } = [];
    }


    public class AzDoQueue
    {
        public int Id { get; set; }
        public string ProjectId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public AzDoPool Pool { get; set; } = new AzDoPool();
    }

    public class AzDoPool
    {
        public int Id { get; set; }
        public string Scope { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsHosted { get; set; }
        public string PoolType { get; set; } = string.Empty;
        public int Size { get; set; }
        public bool IsLegacy { get; set; }
        public string Options { get; set; } = string.Empty;
    }


}
