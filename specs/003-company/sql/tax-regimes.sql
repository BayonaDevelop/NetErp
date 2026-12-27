-- Catálogo de regímenes fiscales del SAT (c_RegimenFiscal, CFDI 4.0) para la spec 003-company.
-- Datos: archivo oficial catCFDI_V_4_20261218.xls.
-- Se ejecuta en la base de ConnectionStrings:Company. Puede ejecutarse más de una vez.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF SCHEMA_ID(N'sat') IS NULL
  EXEC (N'CREATE SCHEMA [sat]');

IF OBJECT_ID(N'[sat].[TaxRegimes]', N'U') IS NULL
  CREATE TABLE [sat].[TaxRegimes]
  (
    [Code] nvarchar(3) NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [AppliesToIndividuals] bit NOT NULL,
    [AppliesToLegalEntities] bit NOT NULL,
    CONSTRAINT [PK_TaxRegimes] PRIMARY KEY CLUSTERED ([Code]),
    CONSTRAINT [CK_TaxRegimes_Code] CHECK ([Code] LIKE N'[0-9][0-9][0-9]'),
    CONSTRAINT [CK_TaxRegimes_PersonType]
      CHECK ([AppliesToIndividuals] = 1 OR [AppliesToLegalEntities] = 1)
  );

INSERT INTO [sat].[TaxRegimes] ([Code], [Description], [AppliesToIndividuals], [AppliesToLegalEntities])
SELECT [source].[Code], [source].[Description], [source].[AppliesToIndividuals], [source].[AppliesToLegalEntities]
FROM (VALUES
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
  (N'626', N'Régimen Simplificado de Confianza', 1, 1)
) AS [source] ([Code], [Description], [AppliesToIndividuals], [AppliesToLegalEntities])
WHERE NOT EXISTS (SELECT 1 FROM [sat].[TaxRegimes] AS [target] WHERE [target].[Code] = [source].[Code]);

-- Falla, y no se guarda nada, si alguna empresa tiene un régimen que no está en el catálogo.
IF OBJECT_ID(N'[business].[FK_Company_TaxRegimes]', N'F') IS NULL
  ALTER TABLE [business].[Company] WITH CHECK
    ADD CONSTRAINT [FK_Company_TaxRegimes]
    FOREIGN KEY ([TaxRegime]) REFERENCES [sat].[TaxRegimes] ([Code]);

COMMIT TRANSACTION;

-- Debe devolver 19.
SELECT COUNT(*) AS [Total] FROM [sat].[TaxRegimes];
