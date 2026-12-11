

IF DB_ID(N'DotTeachLMS') IS NULL
    CREATE DATABASE DotTeachLMS COLLATE Arabic_100_CI_AS_SC;   -- Arabic + English sorting/search (NFR-LOC-03)
GO
USE DotTeachLMS;
GO

/* ---------------------------------------------------------------- MODULE 1 : AUTH & USER IDENTITY ---------------------------------------------------------------- */

CREATE TABLE dbo.Users (
    UserID         INT IDENTITY(1,1) NOT NULL,
    FullName       NVARCHAR(150)  NOT NULL,
    Email          NVARCHAR(256)  NOT NULL,
    PasswordHash   VARCHAR(100)   NOT NULL,               -- BCrypt hash only (BR-16)
    PhoneNumber    VARCHAR(20)    NOT NULL CONSTRAINT DF_Users_Phone    DEFAULT (''),
    ProfileImage   VARCHAR(500)   NOT NULL CONSTRAINT DF_Users_Image    DEFAULT (''),
    Headline       NVARCHAR(200)  NOT NULL CONSTRAINT DF_Users_Headline DEFAULT (N''),   -- e.g. "Student" or the instructor's title
    Bio            NVARCHAR(2000) NOT NULL CONSTRAINT DF_Users_Bio      DEFAULT (N''),
    UserRole       TINYINT        NOT NULL,
    IsBlocked      BIT            NOT NULL CONSTRAINT DF_Users_IsBlocked     DEFAULT (0),
    IsSoftDeleted  BIT            NOT NULL CONSTRAINT DF_Users_IsSoftDeleted DEFAULT (0),
    CreatedAt      DATETIME2(3)   NOT NULL CONSTRAINT DF_Users_CreatedAt     DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserID),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_UserRole CHECK (UserRole IN (1, 2, 3, 4))
);
GO

CREATE TABLE dbo.Students (                               -- TPT subtype: UserID is PK and FK
    UserID       INT      NOT NULL,
    StreakCount  SMALLINT NOT NULL CONSTRAINT DF_Students_Streak DEFAULT (0),
    TotalXP      INT      NOT NULL CONSTRAINT DF_Students_XP     DEFAULT (0),
    CONSTRAINT PK_Students PRIMARY KEY CLUSTERED (UserID),
    CONSTRAINT FK_Students_Users FOREIGN KEY (UserID) REFERENCES dbo.Users (UserID),
    CONSTRAINT CK_Students_Streak CHECK (StreakCount >= 0),
    CONSTRAINT CK_Students_XP CHECK (TotalXP >= 0)
);
GO

CREATE TABLE dbo.Instructors (                            -- TPT subtype
    UserID                    INT           NOT NULL,
    BankDetails               NVARCHAR(500) NOT NULL CONSTRAINT DF_Instructors_Bank DEFAULT (N''),  -- filled later; protect at rest (NFR-SEC-10)
    InstructorSharePercentage DECIMAL(5,2)  NOT NULL,
    CONSTRAINT PK_Instructors PRIMARY KEY CLUSTERED (UserID),
    CONSTRAINT FK_Instructors_Users FOREIGN KEY (UserID) REFERENCES dbo.Users (UserID),
    CONSTRAINT CK_Instructors_Share CHECK (InstructorSharePercentage BETWEEN 0 AND 100)
);
GO

CREATE TABLE dbo.Admins (                                 -- TPT subtype (Admin and SuperAdmin)
    UserID      INT           NOT NULL,
    Department  NVARCHAR(100) NOT NULL,                   -- set when the SuperAdmin creates the account (FR-ADM-03)
    AdminLevel  NVARCHAR(50)  NOT NULL,
    CONSTRAINT PK_Admins PRIMARY KEY CLUSTERED (UserID),
    CONSTRAINT FK_Admins_Users FOREIGN KEY (UserID) REFERENCES dbo.Users (UserID)
);
GO

/* ---------------------------------------------------------------- MODULE 2 : COURSE CONTENT ---------------------------------------------------------------- */

CREATE TABLE dbo.Categories (
    CategoryID        SMALLINT IDENTITY(1,1) NOT NULL,
    CategoryName      NVARCHAR(150) NOT NULL,
    Slug              NVARCHAR(200) NOT NULL,
    ParentCategoryID  SMALLINT      NULL,                 -- NULL = top-level category
    CONSTRAINT PK_Categories PRIMARY KEY CLUSTERED (CategoryID),
    CONSTRAINT UQ_Categories_Slug UNIQUE (Slug),
    CONSTRAINT FK_Categories_Parent FOREIGN KEY (ParentCategoryID) REFERENCES dbo.Categories (CategoryID)
);
GO

CREATE TABLE dbo.Courses (
    CourseID         INT IDENTITY(1,1) NOT NULL,
    Title            NVARCHAR(200)  NOT NULL,
    Description      NVARCHAR(MAX)  NOT NULL,
    Price            DECIMAL(10,2)  NOT NULL,
    DifficultyLevel  TINYINT        NOT NULL,
    [Language]       CHAR(2)        NOT NULL,             -- 'ar' or 'en'
    ThumbnailUrl     VARCHAR(500)   NOT NULL,
    Status           TINYINT        NOT NULL CONSTRAINT DF_Courses_Status    DEFAULT (1),
    CreatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_Courses_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    PublishedAt      DATETIME2(3)   NULL,                 -- NULL until approved
    ReviewedBy       INT            NULL,                 -- NULL until an admin reviews (Admins.UserID)
    RejectionReason  NVARCHAR(1000) NULL,                 -- only when rejected
    CategoryID       SMALLINT       NOT NULL,
    InstructorID     INT            NOT NULL,             -- Instructors.UserID
    CONSTRAINT PK_Courses PRIMARY KEY CLUSTERED (CourseID),
    CONSTRAINT FK_Courses_Categories  FOREIGN KEY (CategoryID)   REFERENCES dbo.Categories  (CategoryID),
    CONSTRAINT FK_Courses_Instructors FOREIGN KEY (InstructorID) REFERENCES dbo.Instructors (UserID),
    CONSTRAINT FK_Courses_ReviewedBy  FOREIGN KEY (ReviewedBy)   REFERENCES dbo.Admins      (UserID),
    CONSTRAINT CK_Courses_Price      CHECK (Price > 0),   -- pay-per-course; adjust the range if the team defines one
    CONSTRAINT CK_Courses_Difficulty CHECK (DifficultyLevel IN (1, 2, 3)),
    CONSTRAINT CK_Courses_Language   CHECK ([Language] IN ('ar', 'en')),
    CONSTRAINT CK_Courses_Status     CHECK (Status IN (1, 2, 3, 4)),
    CONSTRAINT CK_Courses_Approved   CHECK (Status <> 3 OR (PublishedAt IS NOT NULL AND ReviewedBy IS NOT NULL)),    -- FR-APR-02
    CONSTRAINT CK_Courses_Rejected   CHECK (Status <> 4 OR (RejectionReason IS NOT NULL AND ReviewedBy IS NOT NULL)) -- FR-APR-03
);
GO

CREATE TABLE dbo.Sections (
    SectionID  INT IDENTITY(1,1) NOT NULL,
    Title      NVARCHAR(200) NOT NULL,
    OrderIndex SMALLINT      NOT NULL,
    CourseID   INT           NOT NULL,
    CONSTRAINT PK_Sections PRIMARY KEY CLUSTERED (SectionID),
    CONSTRAINT UQ_Sections_Section_Course UNIQUE (SectionID, CourseID),   -- lets Quizzes check same-course
    CONSTRAINT FK_Sections_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID) ON DELETE CASCADE,
    CONSTRAINT CK_Sections_Order CHECK (OrderIndex >= 0)
);
GO

CREATE TABLE dbo.Lessons (
    LessonID          INT IDENTITY(1,1) NOT NULL,
    Title             NVARCHAR(200) NOT NULL,
    VideoUrl          VARCHAR(500)  NOT NULL,
    DurationInSeconds INT           NOT NULL,
    IsFreePreview     BIT           NOT NULL CONSTRAINT DF_Lessons_Free DEFAULT (0),
    OrderIndex        SMALLINT      NOT NULL,
    SectionID         INT           NOT NULL,
    CONSTRAINT PK_Lessons PRIMARY KEY CLUSTERED (LessonID),
    CONSTRAINT FK_Lessons_Sections FOREIGN KEY (SectionID) REFERENCES dbo.Sections (SectionID) ON DELETE CASCADE,
    CONSTRAINT CK_Lessons_Duration CHECK (DurationInSeconds >= 0),
    CONSTRAINT CK_Lessons_Order CHECK (OrderIndex >= 0)
);
GO

/* ---------------------------------------------------------------- MODULE 3 : COMMERCE ---------------------------------------------------------------- */

CREATE TABLE dbo.Coupons (
    CouponID           INT IDENTITY(1,1) NOT NULL,
    Code               NVARCHAR(50)  NOT NULL,
    DiscountPercentage DECIMAL(5,2)  NOT NULL CONSTRAINT DF_Coupons_Pct DEFAULT (0),   -- 0 when the coupon is a fixed amount
    DiscountAmount     DECIMAL(10,2) NOT NULL CONSTRAINT DF_Coupons_Amt DEFAULT (0),   -- 0 when the coupon is a percentage
    ExpiryDate         DATETIME2(3)  NOT NULL,
    MaxUses            INT           NOT NULL,
    UsedCount          INT           NOT NULL CONSTRAINT DF_Coupons_Used DEFAULT (0),
    CourseID           INT           NULL,                -- NULL = coupon not tied to one course
    CONSTRAINT PK_Coupons PRIMARY KEY CLUSTERED (CouponID),
    CONSTRAINT UQ_Coupons_Code UNIQUE (Code),
    CONSTRAINT FK_Coupons_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID),
    CONSTRAINT CK_Coupons_Kind CHECK ((DiscountPercentage > 0 AND DiscountPercentage <= 100 AND DiscountAmount = 0)
                                   OR (DiscountPercentage = 0 AND DiscountAmount > 0)),   -- percentage OR fixed amount
    CONSTRAINT CK_Coupons_Uses CHECK (MaxUses > 0 AND UsedCount >= 0 AND UsedCount <= MaxUses)  -- BR-13
);
GO

CREATE TABLE dbo.Orders (
    OrderID               INT IDENTITY(1,1) NOT NULL,
    UserID                INT           NOT NULL,         -- the buyer (Student or Instructor)
    TotalAmount           DECIMAL(10,2) NOT NULL,
    DiscountAmount        DECIMAL(10,2) NOT NULL CONSTRAINT DF_Orders_Discount DEFAULT (0),
    FinalAmount           AS (TotalAmount - DiscountAmount) PERSISTED,   -- derived, never stored independently
    PaymentStatus         TINYINT       NOT NULL CONSTRAINT DF_Orders_Status    DEFAULT (1),
    StripePaymentIntentId VARCHAR(100)  NULL,             -- NULL until Stripe returns the PaymentIntent
    CreatedAt             DATETIME2(3)  NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSUTCDATETIME()),
    PaidAt                DATETIME2(3)  NULL,             -- NULL until paid
    CouponID              INT           NULL,             -- NULL = no coupon used
    CONSTRAINT PK_Orders PRIMARY KEY CLUSTERED (OrderID),
    CONSTRAINT FK_Orders_Users   FOREIGN KEY (UserID)   REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_Orders_Coupons FOREIGN KEY (CouponID) REFERENCES dbo.Coupons (CouponID),
    CONSTRAINT CK_Orders_Amounts CHECK (TotalAmount >= 0 AND DiscountAmount >= 0 AND DiscountAmount <= TotalAmount),  -- FR-COM-03
    CONSTRAINT CK_Orders_Status  CHECK (PaymentStatus IN (1, 2, 3, 4)),
    CONSTRAINT CK_Orders_PaidAt  CHECK (PaymentStatus NOT IN (2, 4) OR PaidAt IS NOT NULL)
);
GO

CREATE TABLE dbo.OrderItems (
    OrderItemID     INT IDENTITY(1,1) NOT NULL,
    OrderID         INT           NOT NULL,
    CourseID        INT           NOT NULL,
    UnitPrice       DECIMAL(10,2) NOT NULL,               -- price snapshot at purchase time
    InstructorShare DECIMAL(10,2) NOT NULL,
    PlatformFee     DECIMAL(10,2) NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY CLUSTERED (OrderItemID),
    CONSTRAINT UQ_OrderItems_Item_Course UNIQUE (OrderItemID, CourseID),   -- lets Enrollments check same-course
    CONSTRAINT FK_OrderItems_Orders  FOREIGN KEY (OrderID)  REFERENCES dbo.Orders  (OrderID),
    CONSTRAINT FK_OrderItems_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID),
    CONSTRAINT CK_OrderItems_Amounts CHECK (UnitPrice >= 0 AND InstructorShare >= 0 AND PlatformFee >= 0),
    CONSTRAINT CK_OrderItems_RevenueSplit CHECK (InstructorShare + PlatformFee = UnitPrice) -- BR-12
);
GO

CREATE TABLE dbo.Wishlists (
    UserID   INT          NOT NULL,
    CourseID INT          NOT NULL,
    AddedAt  DATETIME2(3) NOT NULL CONSTRAINT DF_Wishlists_AddedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Wishlists PRIMARY KEY CLUSTERED (UserID, CourseID),   -- one entry per user and course
    CONSTRAINT FK_Wishlists_Users   FOREIGN KEY (UserID)   REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_Wishlists_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID)
);
GO

CREATE TABLE dbo.Enrollments (
    EnrollmentID        INT IDENTITY(1,1) NOT NULL,
    UserID              INT            NOT NULL,
    CourseID            INT            NOT NULL,
    OrderItemID         INT            NOT NULL,
    EnrolledAt          DATETIME2(3)   NOT NULL CONSTRAINT DF_Enrollments_EnrolledAt DEFAULT (SYSUTCDATETIME()),
    Status              TINYINT        NOT NULL CONSTRAINT DF_Enrollments_Status     DEFAULT (1),
    CompletedAt         DATETIME2(3)   NULL,               -- NULL until completed
    Rating              TINYINT        NULL,               -- review is part of the enrollment; NULL until reviewed
    ReviewComment       NVARCHAR(2000) NULL,
    ReviewedAt          DATETIME2(3)   NULL,
    CertificateCode     VARCHAR(40)    NULL,               -- certificate is part of the enrollment; NULL until issued
    CertificateIssuedAt DATETIME2(3)   NULL,
    CONSTRAINT PK_Enrollments PRIMARY KEY CLUSTERED (EnrollmentID),
    CONSTRAINT UQ_Enrollments_User_Course UNIQUE (UserID, CourseID),     -- BR-07
    CONSTRAINT UQ_Enrollments_OrderItem   UNIQUE (OrderItemID),          -- one enrollment per paid item
    CONSTRAINT FK_Enrollments_Users   FOREIGN KEY (UserID)   REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID),
    CONSTRAINT FK_Enrollments_OrderItems FOREIGN KEY (OrderItemID, CourseID)   -- the order item must be for the same course
        REFERENCES dbo.OrderItems (OrderItemID, CourseID),
    CONSTRAINT CK_Enrollments_Status    CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_Enrollments_Completed CHECK (Status <> 3 OR CompletedAt IS NOT NULL),
    CONSTRAINT CK_Enrollments_Rating    CHECK (Rating IS NULL OR Rating BETWEEN 1 AND 5),                       -- BR-08
    CONSTRAINT CK_Enrollments_Review    CHECK ((Rating IS NULL AND ReviewedAt IS NULL) OR (Rating IS NOT NULL AND ReviewedAt IS NOT NULL)),
    CONSTRAINT CK_Enrollments_Cert      CHECK ((CertificateCode IS NULL AND CertificateIssuedAt IS NULL)
                                            OR (CertificateCode IS NOT NULL AND CertificateIssuedAt IS NOT NULL
                                                AND Status = 3 AND CompletedAt IS NOT NULL)) -- BR-09
);
GO

/* ---------------------------------------------------------------- MODULE 4 : LEARNING ---------------------------------------------------------------- */

CREATE TABLE dbo.LessonProgress (
    UserID                   INT          NOT NULL,
    LessonID                 INT          NOT NULL,
    IsCompleted              BIT          NOT NULL CONSTRAINT DF_LessonProgress_Done DEFAULT (0),
    LastVideoPositionSeconds INT          NOT NULL CONSTRAINT DF_LessonProgress_Pos  DEFAULT (0),
    LastAccessedAt           DATETIME2(3) NOT NULL CONSTRAINT DF_LessonProgress_Last DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_LessonProgress PRIMARY KEY CLUSTERED (UserID, LessonID),
    CONSTRAINT FK_LessonProgress_Users   FOREIGN KEY (UserID)   REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_LessonProgress_Lessons FOREIGN KEY (LessonID) REFERENCES dbo.Lessons (LessonID),
    CONSTRAINT CK_LessonProgress_Pos CHECK (LastVideoPositionSeconds >= 0)
);
GO

CREATE TABLE dbo.Quizzes (
    QuizID       INT IDENTITY(1,1) NOT NULL,
    Title        NVARCHAR(200) NOT NULL,
    PassingScore DECIMAL(6,2)  NOT NULL,
    MaxAttempts  TINYINT       NOT NULL CONSTRAINT DF_Quizzes_MaxAttempts DEFAULT (3),
    CourseID     INT           NOT NULL,
    SectionID    INT           NULL,                      -- NULL = course-level quiz
    CONSTRAINT PK_Quizzes PRIMARY KEY CLUSTERED (QuizID),
    CONSTRAINT FK_Quizzes_Courses FOREIGN KEY (CourseID) REFERENCES dbo.Courses (CourseID) ON DELETE CASCADE,
    CONSTRAINT FK_Quizzes_Sections FOREIGN KEY (SectionID, CourseID)                         -- section must belong to the same course
        REFERENCES dbo.Sections (SectionID, CourseID),
    CONSTRAINT CK_Quizzes_Passing  CHECK (PassingScore >= 0),
    CONSTRAINT CK_Quizzes_Attempts CHECK (MaxAttempts BETWEEN 1 AND 3)                       -- BR-10
);
GO

CREATE TABLE dbo.Questions (
    QuestionID    INT IDENTITY(1,1) NOT NULL,
    QuizID        INT            NOT NULL,
    QuestionText  NVARCHAR(1000) NOT NULL,
    OptionA       NVARCHAR(500)  NOT NULL,
    OptionB       NVARCHAR(500)  NOT NULL,
    OptionC       NVARCHAR(500)  NOT NULL,
    OptionD       NVARCHAR(500)  NOT NULL,
    CorrectOption CHAR(1)        NOT NULL,                -- MCQ only
    Points        SMALLINT       NOT NULL CONSTRAINT DF_Questions_Points DEFAULT (1),
    CONSTRAINT PK_Questions PRIMARY KEY CLUSTERED (QuestionID),
    CONSTRAINT FK_Questions_Quizzes FOREIGN KEY (QuizID) REFERENCES dbo.Quizzes (QuizID) ON DELETE CASCADE,
    CONSTRAINT CK_Questions_Correct CHECK (CorrectOption IN ('A', 'B', 'C', 'D')),
    CONSTRAINT CK_Questions_Points  CHECK (Points > 0)
);
GO

CREATE TABLE dbo.QuizAttempts (
    AttemptID     INT IDENTITY(1,1) NOT NULL,
    UserID        INT          NOT NULL,
    QuizID        INT          NOT NULL,
    AttemptNumber TINYINT      NOT NULL,
    Score         DECIMAL(6,2) NOT NULL CONSTRAINT DF_QuizAttempts_Score  DEFAULT (0),   -- 0 until graded
    IsPassed      BIT          NOT NULL CONSTRAINT DF_QuizAttempts_Passed DEFAULT (0),
    StartedAt     DATETIME2(3) NOT NULL CONSTRAINT DF_QuizAttempts_Start  DEFAULT (SYSUTCDATETIME()),
    SubmittedAt   DATETIME2(3) NULL,                      -- NULL while the attempt is in progress
    CONSTRAINT PK_QuizAttempts PRIMARY KEY CLUSTERED (AttemptID),
    CONSTRAINT UQ_QuizAttempts_User_Quiz_No UNIQUE (UserID, QuizID, AttemptNumber),
    CONSTRAINT FK_QuizAttempts_Users   FOREIGN KEY (UserID) REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_QuizAttempts_Quizzes FOREIGN KEY (QuizID) REFERENCES dbo.Quizzes (QuizID),
    CONSTRAINT CK_QuizAttempts_No     CHECK (AttemptNumber BETWEEN 1 AND 3),                 -- BR-10
    CONSTRAINT CK_QuizAttempts_Score  CHECK (Score >= 0),
    CONSTRAINT CK_QuizAttempts_Passed CHECK (IsPassed = 0 OR SubmittedAt IS NOT NULL)
);
GO

CREATE TABLE dbo.LessonComments (
    CommentID        INT IDENTITY(1,1) NOT NULL,
    LessonID         INT            NOT NULL,
    UserID           INT            NOT NULL,
    ParentCommentID  INT            NULL,                 -- NULL = top-level question; otherwise a reply
    CommentText      NVARCHAR(2000) NOT NULL,
    IsResolved       BIT            NOT NULL CONSTRAINT DF_LessonComments_Resolved DEFAULT (0),
    CreatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_LessonComments_Created  DEFAULT (SYSUTCDATETIME()),
    UpdatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_LessonComments_Updated  DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_LessonComments PRIMARY KEY CLUSTERED (CommentID),
    CONSTRAINT UQ_LessonComments_Comment_Lesson UNIQUE (CommentID, LessonID),
    CONSTRAINT FK_LessonComments_Lessons FOREIGN KEY (LessonID) REFERENCES dbo.Lessons (LessonID),
    CONSTRAINT FK_LessonComments_Users   FOREIGN KEY (UserID)   REFERENCES dbo.Users   (UserID),
    CONSTRAINT FK_LessonComments_Parent  FOREIGN KEY (ParentCommentID, LessonID)
        REFERENCES dbo.LessonComments (CommentID, LessonID)
);
GO

/* ---------------------------------------------------------------- MODULE 5 : GAMIFICATION & AUDITING ---------------------------------------------------------------- */

CREATE TABLE dbo.Badges (
    BadgeID      SMALLINT IDENTITY(1,1) NOT NULL,
    Title        NVARCHAR(100) NOT NULL,
    Description  NVARCHAR(500) NOT NULL,
    IconUrl      VARCHAR(500)  NOT NULL,
    CriteriaType NVARCHAR(50)  NOT NULL,
    CONSTRAINT PK_Badges PRIMARY KEY CLUSTERED (BadgeID)
);
GO

CREATE TABLE dbo.UserBadges (
    UserID    INT          NOT NULL,
    BadgeID   SMALLINT     NOT NULL,
    AwardedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserBadges_AwardedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_UserBadges PRIMARY KEY CLUSTERED (UserID, BadgeID),   -- each badge awarded once (FR-GAM-03)
    CONSTRAINT FK_UserBadges_Users  FOREIGN KEY (UserID)  REFERENCES dbo.Users  (UserID),
    CONSTRAINT FK_UserBadges_Badges FOREIGN KEY (BadgeID) REFERENCES dbo.Badges (BadgeID)
);
GO

CREATE TABLE dbo.AuditLogs (
    AuditLogID        INT IDENTITY(1,1) NOT NULL,
    UserID            INT           NOT NULL,             -- the administrator (Admin or SuperAdmin)
    ActionDescription NVARCHAR(500) NOT NULL,
    TargetEntityType  NVARCHAR(100) NOT NULL,
    TargetEntityId    INT           NOT NULL,             -- polymorphic reference, intentionally no FK
    IPAddress         VARCHAR(45)   NOT NULL,
    CreatedAt         DATETIME2(3)  NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (AuditLogID),
    CONSTRAINT FK_AuditLogs_Admins FOREIGN KEY (UserID) REFERENCES dbo.Admins (UserID)
);
GO

/* AuditLogs can never be edited or deleted (BR-14, NFR-SEC-11) */
CREATE TRIGGER dbo.trg_AuditLogs_Immutable ON dbo.AuditLogs
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, 'AuditLogs rows cannot be updated or deleted.', 1;
END;
GO

/* ---------------------------------------------------------------- INDEXES (foreign keys and frequent searches, NFR-PER-04) ---------------------------------------------------------------- */

CREATE UNIQUE NONCLUSTERED INDEX UX_Enrollments_CertificateCode
    ON dbo.Enrollments (CertificateCode) WHERE CertificateCode IS NOT NULL;     -- unique once issued
CREATE UNIQUE NONCLUSTERED INDEX UX_Orders_StripePaymentIntentId
    ON dbo.Orders (StripePaymentIntentId) WHERE StripePaymentIntentId IS NOT NULL;

CREATE NONCLUSTERED INDEX IX_Categories_Parent       ON dbo.Categories (ParentCategoryID);
CREATE NONCLUSTERED INDEX IX_Courses_Instructor      ON dbo.Courses (InstructorID);
CREATE NONCLUSTERED INDEX IX_Courses_Category        ON dbo.Courses (CategoryID);
CREATE NONCLUSTERED INDEX IX_Courses_ReviewedBy      ON dbo.Courses (ReviewedBy);
CREATE NONCLUSTERED INDEX IX_Courses_Status          ON dbo.Courses (Status, PublishedAt) INCLUDE (Title, Price, [Language], DifficultyLevel);
CREATE NONCLUSTERED INDEX IX_Courses_Title           ON dbo.Courses (Title);
CREATE NONCLUSTERED INDEX IX_Sections_Course         ON dbo.Sections (CourseID, OrderIndex);
CREATE NONCLUSTERED INDEX IX_Lessons_Section         ON dbo.Lessons (SectionID, OrderIndex);
CREATE NONCLUSTERED INDEX IX_Coupons_Course          ON dbo.Coupons (CourseID);
CREATE NONCLUSTERED INDEX IX_Orders_User             ON dbo.Orders (UserID, CreatedAt);
CREATE NONCLUSTERED INDEX IX_Orders_Coupon           ON dbo.Orders (CouponID);
CREATE NONCLUSTERED INDEX IX_OrderItems_Order        ON dbo.OrderItems (OrderID);
CREATE NONCLUSTERED INDEX IX_OrderItems_Course       ON dbo.OrderItems (CourseID);
CREATE NONCLUSTERED INDEX IX_Wishlists_Course        ON dbo.Wishlists (CourseID);
CREATE NONCLUSTERED INDEX IX_Enrollments_Course      ON dbo.Enrollments (CourseID, Status);
CREATE NONCLUSTERED INDEX IX_LessonProgress_Lesson   ON dbo.LessonProgress (LessonID);
CREATE NONCLUSTERED INDEX IX_Quizzes_Course          ON dbo.Quizzes (CourseID);
CREATE NONCLUSTERED INDEX IX_Quizzes_Section         ON dbo.Quizzes (SectionID);
CREATE NONCLUSTERED INDEX IX_Questions_Quiz          ON dbo.Questions (QuizID);
CREATE NONCLUSTERED INDEX IX_QuizAttempts_Quiz       ON dbo.QuizAttempts (QuizID);
CREATE NONCLUSTERED INDEX IX_QuizAttempts_User       ON dbo.QuizAttempts (UserID, StartedAt);
CREATE NONCLUSTERED INDEX IX_LessonComments_Lesson   ON dbo.LessonComments (LessonID, CreatedAt);
CREATE NONCLUSTERED INDEX IX_LessonComments_User     ON dbo.LessonComments (UserID);
CREATE NONCLUSTERED INDEX IX_LessonComments_Parent   ON dbo.LessonComments (ParentCommentID);
CREATE NONCLUSTERED INDEX IX_UserBadges_Badge        ON dbo.UserBadges (BadgeID);
CREATE NONCLUSTERED INDEX IX_AuditLogs_User          ON dbo.AuditLogs (UserID, CreatedAt);
CREATE NONCLUSTERED INDEX IX_AuditLogs_Target        ON dbo.AuditLogs (TargetEntityType, TargetEntityId);
GO

