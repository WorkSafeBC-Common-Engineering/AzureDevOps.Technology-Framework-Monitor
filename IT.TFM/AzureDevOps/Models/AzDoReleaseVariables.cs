namespace AzureDevOps.Models
{
    internal class AzDoReleaseVariables
    {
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
    }
}
