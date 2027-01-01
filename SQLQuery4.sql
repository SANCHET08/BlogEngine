USE BlogDB;
GO

SELECT
    ArticleID,
    Title,
    Content,
    Category,
    Views,
    CreatedDate
FROM dbo.Articles;
