CREATE TABLE [dbo].[tbl_MenuLink]
(
    [fld_MenuLinkId] INT IDENTITY(1,1) NOT NULL,
    [fld_MenuLinkTitle] NVARCHAR(256) NULL,
    [fld_MenuLinkParentId] INT NULL,
    [fld_MenuLinkLevel] INT NULL,
    [fld_MenuLinkUrl] NVARCHAR(256) NULL,
    [fld_MenuLinkShown] BIT NULL,
    [fld_MenuLinkIconName] NVARCHAR(256) NULL,
    [fld_MenuLinkIsUserDedicated] BIT NULL DEFAULT 0,
    [fld_MenuLinkOrder] INT NULL,

    CONSTRAINT [PK_tbl_MenuLink]
        PRIMARY KEY ([fld_MenuLinkId])
);