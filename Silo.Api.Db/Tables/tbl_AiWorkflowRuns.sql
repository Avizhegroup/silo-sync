CREATE TABLE [dbo].[tbl_AiWorkflowRuns]
(
    [Id] INT IDENTITY(1,1) NOT NULL,
    [WorkflowId] INT NOT NULL,
    [UserId] NVARCHAR(128) NOT NULL,
    [Input] NVARCHAR(MAX) NOT NULL,
    [Output] NVARCHAR(MAX) NULL,
    [StepsJson] NVARCHAR(MAX) NULL,
    [IsSuccess] BIT NOT NULL,
    [TotalTokenCount] BIGINT NOT NULL DEFAULT 0,
    [PriceUsage] DECIMAL(18, 8) NOT NULL DEFAULT 0,
    [CreatedDate] DATETIME2 NOT NULL,
    CONSTRAINT [PK_tbl_AiWorkflowRuns] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_tbl_AiWorkflowRuns_tbl_AiWorkflows] FOREIGN KEY ([WorkflowId]) REFERENCES [dbo].[tbl_AiWorkflows] ([Id])
);
