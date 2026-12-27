IF SCHEMA_ID(N'business') IS NULL
  EXEC (N'CREATE SCHEMA [business]');
IF SCHEMA_ID(N'sat') IS NULL
  EXEC (N'CREATE SCHEMA [sat]');
GO

CREATE TABLE [sat].[TaxRegimes] (
  [Code] nvarchar(3) NOT NULL,
  [Description] nvarchar(200) NOT NULL,
  [AppliesToIndividuals] bit NOT NULL,
  [AppliesToLegalEntities] bit NOT NULL,
  CONSTRAINT [PK_TaxRegimes] PRIMARY KEY CLUSTERED ([Code]),
  CONSTRAINT [CK_TaxRegimes_Code] CHECK ([Code] LIKE N'[0-9][0-9][0-9]'),
  CONSTRAINT [CK_TaxRegimes_PersonType] CHECK ([AppliesToIndividuals] = 1 OR [AppliesToLegalEntities] = 1)
);

CREATE TABLE [business].[Company] (
  [AddressId] bigint NULL,
  [Id] bigint IDENTITY(1,1) NOT NULL,
  [Rfc] varchar(13) NOT NULL,
  [Curp] nvarchar(18) NULL,
  [LegalName] nvarchar(max) NOT NULL,
  [CommercialName] nvarchar(max) NULL,
  [TaxRegime] nvarchar(3) NULL,
  [Status] int NOT NULL CONSTRAINT [DF__Company__Status__540C7B00] DEFAULT ((1)),
  CONSTRAINT [pk_Company] PRIMARY KEY CLUSTERED ([Id]),
  CONSTRAINT [UQ_Company_Rfc] UNIQUE NONCLUSTERED ([Rfc]),
  CONSTRAINT [FK_Company_TaxRegimes] FOREIGN KEY ([TaxRegime]) REFERENCES [sat].[TaxRegimes] ([Code])
);

INSERT INTO [sat].[TaxRegimes] ([Code], [Description], [AppliesToIndividuals], [AppliesToLegalEntities]) VALUES
  (N'601', N'General de Ley Personas Morales', 0, 1),
  (N'603', N'Personas Morales con Fines no Lucrativos', 0, 1),
  (N'605', N'Sueldos y Salarios e Ingresos Asimilados a Salarios', 1, 0),
  (N'606', N'Arrendamiento', 1, 0),
  (N'607', N'Régimen de Enajenación o Adquisición de Bienes', 1, 0),
  (N'608', N'Demás ingresos', 1, 0),
  (N'610', N'Residentes en el Extranjero sin Establecimiento Permanente en México', 1, 1),
  (N'611', N'Ingresos por Dividendos (socios y accionistas)', 1, 0),
  (N'612', N'Personas Físicas con Actividades Empresariales y Profesionales', 1, 0),
  (N'614', N'Ingresos por intereses', 1, 0),
  (N'615', N'Régimen de los ingresos por obtención de premios', 1, 0),
  (N'616', N'Sin obligaciones fiscales', 1, 0),
  (N'620', N'Sociedades Cooperativas de Producción que optan por diferir sus ingresos', 0, 1),
  (N'621', N'Incorporación Fiscal', 1, 0),
  (N'622', N'Actividades Agrícolas, Ganaderas, Silvícolas y Pesqueras', 0, 1),
  (N'623', N'Opcional para Grupos de Sociedades', 0, 1),
  (N'624', N'Coordinados', 0, 1),
  (N'625', N'Régimen de las Actividades Empresariales con ingresos a través de Plataformas Tecnológicas', 1, 0),
  (N'626', N'Régimen Simplificado de Confianza', 1, 1);
