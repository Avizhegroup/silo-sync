IF OBJECT_ID(N'dbo.tbl_MenuLink', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.tbl_MenuLink', N'fld_MenuLinkOrder') IS NULL
BEGIN
    ALTER TABLE [dbo].[tbl_MenuLink] ADD [fld_MenuLinkOrder] INT NULL;
END;
