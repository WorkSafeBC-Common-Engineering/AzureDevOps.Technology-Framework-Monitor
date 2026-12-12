CREATE TABLE [dbo].[PipelineDeploymentSettings](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[PipelineId] [int] NOT NULL,
	[Environment] [nvarchar](MAX) NULL,
	[Active] [bit] NOT NULL,
	[EnvironmentName] [nvarchar](50) NULL,
	[Pool] [nvarchar](100) NULL,
	[VmImage] [nvarchar](50) NULL,
    [ServiceNowTag] NVARCHAR(50) NULL, 
    CONSTRAINT [PK_PipelineDeploymentSettings] PRIMARY KEY CLUSTERED
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[PipelineDeploymentSettings] ADD  CONSTRAINT [DF_PipelineDeploymentSettings_Active]  DEFAULT ((0)) FOR [Active]
GO

ALTER TABLE [dbo].[PipelineDeploymentSettings] ADD  CONSTRAINT [FK_PipelineDeploymentSettings_Pipelines] FOREIGN KEY([PipelineId])
REFERENCES [dbo].[Pipelines] ([Id])
GO

ALTER TABLE [dbo].[PipelineDeploymentSettings] CHECK CONSTRAINT [FK_PipelineDeploymentSettings_Pipelines]
GO

