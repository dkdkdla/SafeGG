/*
    SafeGG 상품 이미지 컬럼과 카테고리 기본 이미지 설정
    SSMS에서 SafeGG 데이터베이스를 선택한 뒤 한 번 실행하세요.
*/

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Items', 'ImagePath') IS NULL
BEGIN
    ALTER TABLE dbo.Items ADD ImagePath NVARCHAR(500) NULL;
END;

IF COL_LENGTH('dbo.Categories', 'DefaultImagePath') IS NULL
BEGIN
    ALTER TABLE dbo.Categories ADD DefaultImagePath NVARCHAR(500) NULL;
END;

UPDATE dbo.Categories
SET DefaultImagePath =
    CASE
        WHEN CategoryName LIKE N'%게임머니%' OR CategoryName LIKE N'%재화%' THEN N'/images/categories/currency.png'
        WHEN CategoryName LIKE N'%무기%' THEN N'/images/categories/weapon.png'
        WHEN CategoryName LIKE N'%방어구%' THEN N'/images/categories/armor.png'
        WHEN CategoryName LIKE N'%장신구%' OR CategoryName LIKE N'%악세%' THEN N'/images/categories/accessory.png'
        WHEN CategoryName LIKE N'%소모품%' THEN N'/images/categories/consumable.png'
        WHEN CategoryName LIKE N'%재료%' THEN N'/images/categories/material.png'
        WHEN CategoryName LIKE N'%스킨%' OR CategoryName LIKE N'%의상%' THEN N'/images/categories/skin.png'
        WHEN CategoryName LIKE N'%펫%' THEN N'/images/categories/pet.png'
        WHEN CategoryName LIKE N'%계정%' OR CategoryName LIKE N'%캐릭터%' THEN N'/images/categories/account.png'
        WHEN CategoryName LIKE N'%기타%' THEN N'/images/categories/other.png'
        ELSE N'/images/categories/default.png'
    END;

UPDATE i
SET i.ImagePath = c.DefaultImagePath
FROM dbo.Items AS i
INNER JOIN dbo.Categories AS c
    ON c.CategoryId = i.CategoryId
WHERE i.ImagePath IS NULL OR LTRIM(RTRIM(i.ImagePath)) = N'';

IF EXISTS
(
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Categories')
      AND name = N'DefaultImagePath'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.Categories
        ALTER COLUMN DefaultImagePath NVARCHAR(500) NOT NULL;
END;

DECLARE @DefaultConstraintName SYSNAME;

SELECT @DefaultConstraintName = dc.name
FROM sys.default_constraints dc
INNER JOIN sys.columns c
    ON c.object_id = dc.parent_object_id
   AND c.column_id = dc.parent_column_id
WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Categories')
  AND c.name = N'DefaultImagePath';

IF @DefaultConstraintName IS NOT NULL
BEGIN
    EXEC
    (
        N'ALTER TABLE dbo.Categories DROP CONSTRAINT '
        + QUOTENAME(@DefaultConstraintName)
    );
END;

ALTER TABLE dbo.Categories
    ADD CONSTRAINT DF_Categories_DefaultImagePath
    DEFAULT N'/images/categories/default.png' FOR DefaultImagePath;

COMMIT TRANSACTION;
