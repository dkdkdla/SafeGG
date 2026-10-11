/* ============================================================
   SafeGG - 1:1 고객 문의 테이블
   SSMS에서 SafeGG가 사용하는 DB를 선택한 뒤 1회 실행하세요.
   ============================================================ */

IF OBJECT_ID(N'dbo.SupportInquiries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportInquiries
    (
        InquiryId BIGINT IDENTITY(1,1) NOT NULL,
        UserId BIGINT NOT NULL,
        Category NVARCHAR(50) NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        Status NVARCHAR(20) NOT NULL
            CONSTRAINT DF_SupportInquiries_Status DEFAULT N'Received',
        CreatedAt DATETIME2(0) NOT NULL
            CONSTRAINT DF_SupportInquiries_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt DATETIME2(0) NULL,
        Answer NVARCHAR(MAX) NULL,
        AnsweredByUserId BIGINT NULL,
        AnsweredAt DATETIME2(0) NULL,

        CONSTRAINT PK_SupportInquiries
            PRIMARY KEY (InquiryId),

        CONSTRAINT FK_SupportInquiries_Users
            FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId),

        CONSTRAINT FK_SupportInquiries_AnsweredByUser
            FOREIGN KEY (AnsweredByUserId)
            REFERENCES dbo.Users(UserId),

        CONSTRAINT CK_SupportInquiries_Status
            CHECK (Status IN (N'Received', N'Reviewing', N'Completed')),

        CONSTRAINT CK_SupportInquiries_Category
            CHECK (Category IN (N'거래', N'경매', N'포인트', N'계정', N'신고/제재', N'기타'))
    );

    CREATE INDEX IX_SupportInquiries_UserId_CreatedAt
        ON dbo.SupportInquiries(UserId, CreatedAt DESC);

    CREATE INDEX IX_SupportInquiries_Status_CreatedAt
        ON dbo.SupportInquiries(Status, CreatedAt DESC);
END;
