CREATE TABLE [addresses].[Country] (
  [Id] int NOT NULL,
  [Code] int NOT NULL,
  [Iso2] nvarchar(5) NULL,
  [Iso3] nvarchar(5) NULL,
  [Name] nvarchar(max) NOT NULL,
  [ZipCodeRegex] nvarchar(max) NULL,
  [SatRegistrationRegex] nvarchar(max) NULL,
  [Region] nvarchar(120) NULL,
  [CoatOfArms] nvarchar(max) NULL,
  [Flag] nvarchar(max) NULL,
  CONSTRAINT [pk_country] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[City] (
  [CountryId] int NOT NULL,
  [Id] bigint NOT NULL,
  [Code] int NOT NULL,
  [Iso] nvarchar(10) NULL,
  [Name] nvarchar(max) NOT NULL,
  [CoatOfArms] nvarchar(max) NULL,
  CONSTRAINT [fk_cicy_country] FOREIGN KEY ([CountryId]) REFERENCES [addresses].[Country] ([Id])
);

CREATE TABLE [addresses].[Municipality] (
  [CityId] bigint NOT NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [Code] int NOT NULL,
  [Iso] nvarchar(10) NULL,
  [Name] nvarchar(max) NOT NULL,
  CONSTRAINT [PK_Municipality] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[Locality] (
  [MunicipalityId] bigint NOT NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [Code] int NOT NULL,
  [Name] nvarchar(max) NOT NULL,
  [IsUrban] bit NOT NULL,
  [Latitude] decimal(16, 8) NULL,
  [Longitude] decimal(16, 8) NULL,
  CONSTRAINT [PK_Locality] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[SettlementType] (
  [Id] int IDENTITY(1,1) NOT NULL,
  [Name] nvarchar(max) NOT NULL,
  CONSTRAINT [PK_SettlementType] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[Settlement] (
  [SettlementTypeId] int NOT NULL,
  [LocalityId] bigint NOT NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [Code] int NULL,
  [Name] nvarchar(max) NOT NULL,
  [ZipCode] nvarchar(20) NULL,
  CONSTRAINT [PK_Settlement] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[Street] (
  [SettlementId] bigint NOT NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [Name] nvarchar(max) NOT NULL,
  CONSTRAINT [PK_Street] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [addresses].[Addresses] (
  [StreetId] bigint NOT NULL,
  [StreetAId] bigint NULL,
  [StreetBId] bigint NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [ZipCode] nvarchar(15) NULL,
  [InternalNumber] nvarchar(10) NULL,
  [ExternalNumber] nvarchar(10) NULL,
  [Indications] nvarchar(max) NULL,
  CONSTRAINT [PK_Addresses] PRIMARY KEY CLUSTERED ([Id])
);

CREATE TABLE [messaging].[SagaOperations] (
  [SagaId] uniqueidentifier NOT NULL,
  [Operation] varchar(100) NOT NULL,
  [ResourceId] varchar(64) NULL,
  [IsNew] bit NOT NULL,
  [CreatedAt] datetime2(7) NOT NULL,
  [ReleasedAt] datetime2(7) NULL,
  CONSTRAINT [PK_SagaOperations] PRIMARY KEY CLUSTERED ([SagaId], [Operation])
);
