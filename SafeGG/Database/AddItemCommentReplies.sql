USE [SafeGG];
GO

IF COL_LENGTH(N'dbo.ItemComments', N'ParentCommentId') IS NULL
BEGIN
    ALTER TABLE dbo.ItemComments
        ADD ParentCommentId BIGINT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_ItemComments_ParentComment'
      AND parent_object_id = OBJECT_ID(N'dbo.ItemComments')
)
BEGIN
    ALTER TABLE dbo.ItemComments
        ADD CONSTRAINT FK_ItemComments_ParentComment
        FOREIGN KEY (ParentCommentId)
        REFERENCES dbo.ItemComments (CommentId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_ItemComments_ParentCommentId_CreatedAt'
      AND object_id = OBJECT_ID(N'dbo.ItemComments')
)
BEGIN
    CREATE INDEX IX_ItemComments_ParentCommentId_CreatedAt
        ON dbo.ItemComments (ParentCommentId, CreatedAt);
END;
GO

PRINT N'ItemComments 대댓글 구조 적용이 완료되었습니다.';
GO
