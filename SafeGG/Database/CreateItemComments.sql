IF OBJECT_ID(N'dbo.ItemComments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ItemComments
    (
        CommentId BIGINT IDENTITY(1, 1) NOT NULL,
        ItemId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        ParentCommentId BIGINT NULL,
        Content NVARCHAR(500) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_ItemComments_CreatedAt DEFAULT SYSDATETIME(),

        CONSTRAINT PK_ItemComments
            PRIMARY KEY (CommentId),

        CONSTRAINT FK_ItemComments_Items
            FOREIGN KEY (ItemId)
            REFERENCES dbo.Items (ItemId),

        CONSTRAINT FK_ItemComments_Users
            FOREIGN KEY (UserId)
            REFERENCES dbo.Users (UserId),

        CONSTRAINT FK_ItemComments_ParentComment
            FOREIGN KEY (ParentCommentId)
            REFERENCES dbo.ItemComments (CommentId)
    );

    CREATE INDEX IX_ItemComments_ItemId_CreatedAt
        ON dbo.ItemComments (ItemId, CreatedAt DESC);

    CREATE INDEX IX_ItemComments_ParentCommentId_CreatedAt
        ON dbo.ItemComments (ParentCommentId, CreatedAt);
END;

IF COL_LENGTH(N'dbo.ItemComments', N'ParentCommentId') IS NULL
BEGIN
    ALTER TABLE dbo.ItemComments
        ADD ParentCommentId BIGINT NULL;
END;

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
