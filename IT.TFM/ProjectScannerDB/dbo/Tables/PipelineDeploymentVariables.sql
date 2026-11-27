CREATE TABLE [dbo].[PipelineDeploymentVariables](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[DeploymentSettingsId] [int] NOT NULL,
	[Name] [nvarchar](max) NOT NULL,
	[Value] [nvarchar](max) NOT NULL,
 CONSTRAINT [PK_PipelineDeploymentVariables] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

ALTER TABLE [dbo].[PipelineDeploymentVariables]  ADD  CONSTRAINT [FK_PipelineDeploymentVariables_PipelineDeploymentSettings] FOREIGN KEY([DeploymentSettingsId])
REFERENCES [dbo].[PipelineDeploymentSettings] ([Id])
GO

ALTER TABLE [dbo].[PipelineDeploymentVariables] CHECK CONSTRAINT [FK_PipelineDeploymentVariables_PipelineDeploymentSettings]
GO
