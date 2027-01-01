-- Run once against the WMS database. Safe to run again.
IF OBJECT_ID(N'dbo.tbl_AiWorkflows', N'U') IS NULL
BEGIN
CREATE TABLE [dbo].[tbl_AiWorkflows]
(
    [Id] INT IDENTITY(1,1) NOT NULL,
    [UserId] NVARCHAR(128) NOT NULL,
    [Name] NVARCHAR(128) NOT NULL,
    [DefinitionJson] NVARCHAR(MAX) NOT NULL,
    [CreatedDate] DATETIME2 NOT NULL,
    [LastUpdated] DATETIME2 NOT NULL,
    [IsDeleted] BIT NOT NULL DEFAULT 0,
    CONSTRAINT [PK_tbl_AiWorkflows] PRIMARY KEY ([Id])
);
END
GO

IF OBJECT_ID(N'dbo.tbl_AiWorkflowRuns', N'U') IS NULL
BEGIN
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
END
GO


DECLARE @ParentId INT, @Level INT;
SELECT TOP 1 @ParentId = fld_MenuLinkParentId, @Level = fld_MenuLinkLevel
FROM tbl_MenuLink WHERE fld_MenuLinkUrl IN (N'/ai/chat', N'ai/chat', N'/ai/chat/0', N'/ai/chat/1');

IF @ParentId IS NULL
    PRINT N'AI chat menu link not found: add a level 3 menu link for /ai/workflows manually.';
ELSE IF NOT EXISTS (SELECT 1 FROM tbl_MenuLink WHERE fld_MenuLinkUrl = N'/ai/workflows')
    INSERT INTO tbl_MenuLink (fld_MenuLinkTitle, fld_MenuLinkParentId, fld_MenuLinkLevel, fld_MenuLinkUrl, fld_MenuLinkShown, fld_MenuLinkIconName)
    VALUES (N'طراح گردش کار هوشمند', @ParentId, @Level, N'/ai/workflows', 1, NULL);
GO
