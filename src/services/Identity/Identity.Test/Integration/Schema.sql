CREATE TABLE [sec].[Users] (
  [Id] int IDENTITY(1,1) NOT NULL,
  [CompanyId] bigint NOT NULL,
  [Email] nvarchar(256) NOT NULL,
  [PasswordHash] nvarchar(max) NOT NULL,
  [IsActive] bit NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT ((1)),
  [CreatedAt] datetime2(7) NOT NULL CONSTRAINT [DF_Users_CreatedAt] DEFAULT (sysutcdatetime()),
  [UpdatedAt] datetime2(7) NULL,
  [LoggedOutAt] datetime2(7) NULL,
  CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([Id]),
  CONSTRAINT [UQ_Users_Email_CompanyId] UNIQUE NONCLUSTERED ([Email], [CompanyId])
);

CREATE TABLE [sec].[Roles] (
  [Id] int IDENTITY(1,1) NOT NULL,
  [Name] nvarchar(100) NOT NULL,
  [NormalizedName] nvarchar(100) NULL,
  CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([Id]),
  CONSTRAINT [UQ_Roles_Name] UNIQUE NONCLUSTERED ([Name])
);

CREATE TABLE [sec].[UserRoles] (
  [UserId] int NOT NULL,
  [RoleId] int NOT NULL,
  CONSTRAINT [PK_UserRoles] PRIMARY KEY CLUSTERED ([UserId], [RoleId]),
  CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [sec].[Users] ([Id]) ON DELETE CASCADE,
  CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [sec].[Roles] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [sec].[LoginAttempts] (
  [Id] int IDENTITY(1,1) NOT NULL,
  [UserId] int NULL,
  [Email] nvarchar(256) NOT NULL,
  [Success] bit NOT NULL,
  [AttemptedAt] datetime2(7) NOT NULL CONSTRAINT [DF_LoginAttempts_AttemptedAt] DEFAULT (sysutcdatetime()),
  [IpAddress] nvarchar(64) NULL,
  CONSTRAINT [PK_LoginAttempts] PRIMARY KEY CLUSTERED ([Id]),
  CONSTRAINT [FK_LoginAttempts_Users] FOREIGN KEY ([UserId]) REFERENCES [sec].[Users] ([Id]) ON DELETE SET NULL
);

CREATE TABLE [sec].[RefreshTokens] (
  [Id] int IDENTITY(1,1) NOT NULL,
  [UserId] int NOT NULL,
  [TokenHash] nvarchar(256) NOT NULL,
  [ExpiresAt] datetime2(7) NOT NULL,
  [RevokedAt] datetime2(7) NULL,
  [CreatedByIp] nvarchar(64) NULL,
  [CreatedAt] datetime2(7) NOT NULL CONSTRAINT [DF_RefreshTokens_CreatedAt] DEFAULT (sysutcdatetime()),
  CONSTRAINT [PK_RefreshTokens] PRIMARY KEY CLUSTERED ([Id]),
  CONSTRAINT [UQ_RefreshTokens_TokenHash] UNIQUE NONCLUSTERED ([TokenHash]),
  CONSTRAINT [FK_RefreshTokens_Users] FOREIGN KEY ([UserId]) REFERENCES [sec].[Users] ([Id]) ON DELETE CASCADE
);
