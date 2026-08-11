/*
  Server-side persistence for Advanced Search saved criteria (and, later, Pipeline
  filter profiles / Day File views — see specs/001-saved-searches-profiles/spec.md).
  Safe to re-run.
*/
IF OBJECT_ID(N'dbo.SavedViews', N'U') IS NULL
BEGIN
  CREATE TABLE dbo.SavedViews (
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    ViewType NVARCHAR(30) NOT NULL,        -- 'AdvancedSearch' | 'PipelineProfile' | 'DayFile'
    Name NVARCHAR(200) NOT NULL,
    CriteriaJson NVARCHAR(MAX) NOT NULL,   -- serialized criteria rows / filter+column state
    IsShared BIT NOT NULL CONSTRAINT DF_SavedViews_Shared DEFAULT(0),
    IsDefault BIT NOT NULL CONSTRAINT DF_SavedViews_Default DEFAULT(0),
    CreatedDate DATETIME2 NOT NULL CONSTRAINT DF_SavedViews_Created DEFAULT(SYSUTCDATETIME()),
    LastUsedDate DATETIME2 NULL,
    RowVersion ROWVERSION,
    CONSTRAINT UQ_SavedViews_User_Type_Name UNIQUE (UserId, ViewType, Name),
    CONSTRAINT FK_SavedViews_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
  );
END
GO
