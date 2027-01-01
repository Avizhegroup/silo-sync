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
