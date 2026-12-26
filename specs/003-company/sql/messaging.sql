-- Tablas genéricas de mensajería y sagas, en el esquema [messaging]. Las usan todas las specs que se comuniquen por mensajes.
-- Se ejecuta en la base de cada spec que use mensajes: hoy, ConnectionStrings:Company, :Addresses e :Identity
-- (una sola vez si las tres apuntan a la misma base). Puede ejecutarse más de una vez.
-- Secciones 1 y 2: DDL generado por MassTransit 8.5.13 y WolverineFx 7.4.3; no se edita a mano.
-- Al cambiar la versión de una de las dos librerías hay que volver a generarlo.
-- Requiere SSMS o sqlcmd: usa GO como separador de lotes.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF SCHEMA_ID(N'messaging') IS NULL
  EXEC (N'CREATE SCHEMA [messaging]');
GO

-- ============================================================================
-- 1. MassTransit: inbox y outbox transaccional
-- ============================================================================
IF OBJECT_ID(N'[messaging].[InboxState]', N'U') IS NULL
CREATE TABLE [messaging].[InboxState] (
    [Id] bigint NOT NULL IDENTITY,
    [MessageId] uniqueidentifier NOT NULL,
    [ConsumerId] uniqueidentifier NOT NULL,
    [LockId] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NULL,
    [Received] datetime2 NOT NULL,
    [ReceiveCount] int NOT NULL,
    [ExpirationTime] datetime2 NULL,
    [Consumed] datetime2 NULL,
    [Delivered] datetime2 NULL,
    [LastSequenceNumber] bigint NULL,
    CONSTRAINT [PK_InboxState] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_InboxState_MessageId_ConsumerId] UNIQUE ([MessageId], [ConsumerId])
);
GO

IF OBJECT_ID(N'[messaging].[OutboxState]', N'U') IS NULL
CREATE TABLE [messaging].[OutboxState] (
    [OutboxId] uniqueidentifier NOT NULL,
    [LockId] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NULL,
    [Created] datetime2 NOT NULL,
    [Delivered] datetime2 NULL,
    [LastSequenceNumber] bigint NULL,
    CONSTRAINT [PK_OutboxState] PRIMARY KEY ([OutboxId])
);
GO

IF OBJECT_ID(N'[messaging].[OutboxMessage]', N'U') IS NULL
CREATE TABLE [messaging].[OutboxMessage] (
    [SequenceNumber] bigint NOT NULL IDENTITY,
    [EnqueueTime] datetime2 NULL,
    [SentTime] datetime2 NOT NULL,
    [Headers] nvarchar(max) NULL,
    [Properties] nvarchar(max) NULL,
    [InboxMessageId] uniqueidentifier NULL,
    [InboxConsumerId] uniqueidentifier NULL,
    [OutboxId] uniqueidentifier NULL,
    [MessageId] uniqueidentifier NOT NULL,
    [ContentType] nvarchar(256) NOT NULL,
    [MessageType] nvarchar(max) NOT NULL,
    [Body] nvarchar(max) NOT NULL,
    [ConversationId] uniqueidentifier NULL,
    [CorrelationId] uniqueidentifier NULL,
    [InitiatorId] uniqueidentifier NULL,
    [RequestId] uniqueidentifier NULL,
    [SourceAddress] nvarchar(256) NULL,
    [DestinationAddress] nvarchar(256) NULL,
    [ResponseAddress] nvarchar(256) NULL,
    [FaultAddress] nvarchar(256) NULL,
    [ExpirationTime] datetime2 NULL,
    CONSTRAINT [PK_OutboxMessage] PRIMARY KEY ([SequenceNumber]),
    CONSTRAINT [FK_OutboxMessage_InboxState_InboxMessageId_InboxConsumerId] FOREIGN KEY ([InboxMessageId], [InboxConsumerId]) REFERENCES [messaging].[InboxState] ([MessageId], [ConsumerId]),
    CONSTRAINT [FK_OutboxMessage_OutboxState_OutboxId] FOREIGN KEY ([OutboxId]) REFERENCES [messaging].[OutboxState] ([OutboxId])
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InboxState_Delivered' AND object_id = OBJECT_ID(N'[messaging].[InboxState]'))
  CREATE INDEX [IX_InboxState_Delivered] ON [messaging].[InboxState] ([Delivered]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessage_EnqueueTime' AND object_id = OBJECT_ID(N'[messaging].[OutboxMessage]'))
  CREATE INDEX [IX_OutboxMessage_EnqueueTime] ON [messaging].[OutboxMessage] ([EnqueueTime]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessage_ExpirationTime' AND object_id = OBJECT_ID(N'[messaging].[OutboxMessage]'))
  CREATE INDEX [IX_OutboxMessage_ExpirationTime] ON [messaging].[OutboxMessage] ([ExpirationTime]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessage_InboxMessageId_InboxConsumerId_SequenceNumber' AND object_id = OBJECT_ID(N'[messaging].[OutboxMessage]'))
  CREATE UNIQUE INDEX [IX_OutboxMessage_InboxMessageId_InboxConsumerId_SequenceNumber] ON [messaging].[OutboxMessage] ([InboxMessageId], [InboxConsumerId], [SequenceNumber]) WHERE [InboxMessageId] IS NOT NULL AND [InboxConsumerId] IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessage_OutboxId_SequenceNumber' AND object_id = OBJECT_ID(N'[messaging].[OutboxMessage]'))
  CREATE UNIQUE INDEX [IX_OutboxMessage_OutboxId_SequenceNumber] ON [messaging].[OutboxMessage] ([OutboxId], [SequenceNumber]) WHERE [OutboxId] IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxState_Created' AND object_id = OBJECT_ID(N'[messaging].[OutboxState]'))
  CREATE INDEX [IX_OutboxState_Created] ON [messaging].[OutboxState] ([Created]);
GO

-- ============================================================================
-- 2. Wolverine: inbox, outbox, nodos y procedimientos
-- ============================================================================

IF OBJECT_ID(N'messaging.wolverine_outgoing_envelopes', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_outgoing_envelopes (
    id              uniqueidentifier    NOT NULL,
    owner_id        int                 NOT NULL,
    destination     varchar(250)        NOT NULL,
    deliver_by      datetimeoffset      NULL,
    body            varbinary(max)      NOT NULL,
    attempts        int                 NULL DEFAULT 0,
    message_type    varchar(250)        NOT NULL,
    timestamp       datetimeoffset      NULL DEFAULT GETUTCDATE(),
CONSTRAINT pkey_wolverine_outgoing_envelopes_id PRIMARY KEY (id)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_outgoing_envelopes_stale' AND object_id = OBJECT_ID(N'messaging.wolverine_outgoing_envelopes'))
    CREATE INDEX idx_wolverine_outgoing_envelopes_stale ON messaging.wolverine_outgoing_envelopes (timestamp) WHERE ([owner_id]=0);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_outgoing_envelopes_owner' AND object_id = OBJECT_ID(N'messaging.wolverine_outgoing_envelopes'))
    CREATE INDEX idx_wolverine_outgoing_envelopes_owner ON messaging.wolverine_outgoing_envelopes (owner_id) WHERE ([owner_id]<>0);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_outgoing_envelopes_recover' AND object_id = OBJECT_ID(N'messaging.wolverine_outgoing_envelopes'))
    CREATE INDEX idx_wolverine_outgoing_envelopes_recover ON messaging.wolverine_outgoing_envelopes (destination) WHERE ([owner_id]=0);
IF OBJECT_ID(N'messaging.wolverine_incoming_envelopes', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_incoming_envelopes (
    id                uniqueidentifier    NOT NULL,
    status            varchar(25)         NOT NULL,
    owner_id          int                 NOT NULL,
    execution_time    datetimeoffset      NULL DEFAULT NULL,
    attempts          int                 NULL DEFAULT 0,
    body              varbinary(max)      NOT NULL,
    message_type      varchar(250)        NOT NULL,
    received_at       varchar(250)        NOT NULL,
    keep_until        datetimeoffset      NULL,
    group_id          varchar(500)        NULL,
    timestamp         datetimeoffset      NULL DEFAULT GETUTCDATE(),
CONSTRAINT pkey_wolverine_incoming_envelopes_id PRIMARY KEY (id)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_incoming_envelopes_owner' AND object_id = OBJECT_ID(N'messaging.wolverine_incoming_envelopes'))
    CREATE INDEX idx_wolverine_incoming_envelopes_owner ON messaging.wolverine_incoming_envelopes (owner_id, received_at) WHERE ([owner_id]<>0);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_incoming_envelopes_recover' AND object_id = OBJECT_ID(N'messaging.wolverine_incoming_envelopes'))
    CREATE INDEX idx_wolverine_incoming_envelopes_recover ON messaging.wolverine_incoming_envelopes (received_at) WHERE ([status]='Incoming' AND [owner_id]=0);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_incoming_envelopes_keep_until' AND object_id = OBJECT_ID(N'messaging.wolverine_incoming_envelopes'))
    CREATE INDEX idx_wolverine_incoming_envelopes_keep_until ON messaging.wolverine_incoming_envelopes (keep_until) WHERE ([status]='Handled');

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_incoming_envelopes_scheduled' AND object_id = OBJECT_ID(N'messaging.wolverine_incoming_envelopes'))
    CREATE INDEX idx_wolverine_incoming_envelopes_scheduled ON messaging.wolverine_incoming_envelopes (execution_time) WHERE ([status]='Scheduled');

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_incoming_envelopes_group_id' AND object_id = OBJECT_ID(N'messaging.wolverine_incoming_envelopes'))
    CREATE INDEX idx_wolverine_incoming_envelopes_group_id ON messaging.wolverine_incoming_envelopes (group_id) WHERE ([status]='Scheduled');
IF OBJECT_ID(N'messaging.wolverine_dead_letters', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_dead_letters (
    id                   uniqueidentifier    NOT NULL,
    execution_time       datetimeoffset      NULL DEFAULT NULL,
    body                 varbinary(max)      NOT NULL,
    message_type         varchar(250)        NOT NULL,
    received_at          varchar(250)        NOT NULL,
    source               varchar(250)        NULL,
    exception_type       varchar(max)        NULL,
    exception_message    varchar(max)        NULL,
    sent_at              datetimeoffset      NULL,
    replayable           bit                 NULL,
    failure_group        varchar(100)        NULL,
    failure_title        nvarchar(500)       NULL,
    failed_at            datetimeoffset      NULL,
    first_failed_at      datetimeoffset      NULL,
    replay_count         int                 NULL,
    last_replayed_at     datetimeoffset      NULL,
    archived_at          datetimeoffset      NULL,
    saga_id              varchar(500)        NULL,
    tag                  varchar(100)        NULL,
    expires              datetimeoffset      NULL,
CONSTRAINT pkey_wolverine_dead_letters_id PRIMARY KEY (id)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letters_replayable' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letters'))
    CREATE INDEX idx_wolverine_dead_letters_replayable ON messaging.wolverine_dead_letters (replayable) WHERE ([replayable]=1);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letters_failure_group' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letters'))
    CREATE INDEX idx_wolverine_dead_letters_failure_group ON messaging.wolverine_dead_letters (failure_group);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letters_saga_id' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letters'))
    CREATE INDEX idx_wolverine_dead_letters_saga_id ON messaging.wolverine_dead_letters (saga_id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letters_tag' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letters'))
    CREATE INDEX idx_wolverine_dead_letters_tag ON messaging.wolverine_dead_letters (tag);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letters_expires' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letters'))
    CREATE INDEX idx_wolverine_dead_letters_expires ON messaging.wolverine_dead_letters (expires) WHERE ([expires] IS NOT NULL);
IF OBJECT_ID(N'messaging.wolverine_dead_letter_history', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_dead_letter_history (
    id                  uniqueidentifier    NOT NULL,
    replay_count        int                 NULL,
    last_replayed_at    datetimeoffset      NULL,
    first_failed_at     datetimeoffset      NULL,
CONSTRAINT pkey_wolverine_dead_letter_history_id PRIMARY KEY (id)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_dead_letter_history_last_replayed_at' AND object_id = OBJECT_ID(N'messaging.wolverine_dead_letter_history'))
    CREATE INDEX idx_wolverine_dead_letter_history_last_replayed_at ON messaging.wolverine_dead_letter_history (last_replayed_at);
IF TYPE_ID(N'messaging.EnvelopeIdList') IS NULL
  CREATE TYPE messaging.EnvelopeIdList AS TABLE (id UNIQUEIDENTIFIER NOT NULL);
GO
CREATE OR ALTER PROCEDURE messaging.uspDeleteIncomingEnvelopes
    @IDLIST messaging.EnvelopeIdList READONLY
AS

DELETE
FROM messaging.wolverine_incoming_envelopes
WHERE id IN (SELECT id FROM @IDLIST);

GO
GO
CREATE OR ALTER PROCEDURE messaging.uspDeleteOutgoingEnvelopes
    @IDLIST messaging.EnvelopeIdList READONLY
AS

DELETE
FROM messaging.wolverine_outgoing_envelopes
WHERE id IN (SELECT id FROM @IDLIST);

GO
GO
CREATE OR ALTER PROCEDURE messaging.uspDiscardAndReassignOutgoing
    @discards messaging.EnvelopeIdList READONLY,
    @reassigned messaging.EnvelopeIdList READONLY,
    @ownerId INT

AS

DELETE
FROM messaging.wolverine_outgoing_envelopes
WHERE id IN (SELECT id FROM @discards);

-- GH-6215: a node claims only the rows that are still unowned. Releasing rows back to any node (0) is unconditional
UPDATE messaging.wolverine_outgoing_envelopes
SET owner_id = @ownerId
WHERE id IN (SELECT id FROM @reassigned)
  AND (@ownerId = 0 OR owner_id = 0);

GO
GO
CREATE OR ALTER PROCEDURE messaging.uspMarkIncomingOwnership
    @IDLIST messaging.EnvelopeIdList READONLY,
    @owner INT
AS

-- GH-4216: without the status predicate this also rewrites rows that are already Incoming or Handled.
-- The load side of the poll selects only Scheduled rows, so constraining the update to match costs nothing
-- and keeps the promotion from touching a row it never selected.
UPDATE messaging.wolverine_incoming_envelopes
SET owner_id = @owner, status = 'Incoming'
WHERE status = 'Scheduled' AND id IN (SELECT id FROM @IDLIST);

GO
GO
CREATE OR ALTER PROCEDURE messaging.uspMarkOutgoingOwnership
    @IDLIST messaging.EnvelopeIdList READONLY,
    @owner INT
AS

UPDATE messaging.wolverine_outgoing_envelopes
SET owner_id = @owner
WHERE id IN (SELECT id FROM @IDLIST);

GO
IF OBJECT_ID(N'messaging.wolverine_deduplication_hashed', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_deduplication_hashed (
    deduplication_hash    binary(32)          NOT NULL,
    deduplication_id      varchar(250)        NOT NULL,
    expires               datetimeoffset      NOT NULL,
    envelope_id           uniqueidentifier    NULL,
CONSTRAINT pkey_wolverine_deduplication_hashed_deduplication_hash PRIMARY KEY (deduplication_hash)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_deduplication_hashed_expires' AND object_id = OBJECT_ID(N'messaging.wolverine_deduplication_hashed'))
    CREATE INDEX idx_wolverine_deduplication_hashed_expires ON messaging.wolverine_deduplication_hashed (expires);
IF OBJECT_ID(N'messaging.wolverine_deduplicated_responses', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_deduplicated_responses (
    deduplication_id    varchar(250)      NOT NULL,
    expires             datetimeoffset    NOT NULL,
    fingerprint         varchar(64)       NOT NULL,
    claim_token         varchar(36)       NOT NULL,
    status_code         int               NULL,
    body                nvarchar(max)     NULL,
    location            nvarchar(max)     NULL,
CONSTRAINT pkey_wolverine_deduplicated_responses_deduplication_id PRIMARY KEY (deduplication_id)
);
END

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'idx_wolverine_deduplicated_responses_expires' AND object_id = OBJECT_ID(N'messaging.wolverine_deduplicated_responses'))
    CREATE INDEX idx_wolverine_deduplicated_responses_expires ON messaging.wolverine_deduplicated_responses (expires);
IF OBJECT_ID(N'messaging.wolverine_nodes', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_nodes (
    id              uniqueidentifier    NOT NULL,
    node_number     int                 NOT NULL IDENTITY,
    description     varchar(max)        NOT NULL,
    uri             varchar(500)        NOT NULL,
    started         datetimeoffset      NOT NULL DEFAULT GETUTCDATE(),
    health_check    datetimeoffset      NOT NULL DEFAULT GETUTCDATE(),
    version         varchar(500)        NULL,
    capabilities    nvarchar(max)       NULL,
    load_factor     float               NULL,
CONSTRAINT pkey_wolverine_nodes_id PRIMARY KEY (id)
);
END
IF OBJECT_ID(N'messaging.wolverine_node_assignments', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_node_assignments (
    id         varchar(500)        NOT NULL,
    node_id    uniqueidentifier    NULL,
    started    datetimeoffset      NOT NULL DEFAULT GETUTCDATE(),
CONSTRAINT pkey_wolverine_node_assignments_id PRIMARY KEY (id)
);
END

IF OBJECT_ID(N'messaging.fkey_wolverine_node_assignments_node_id', N'F') IS NULL
ALTER TABLE messaging.wolverine_node_assignments
ADD CONSTRAINT fkey_wolverine_node_assignments_node_id FOREIGN KEY(node_id)
 REFERENCES messaging.wolverine_nodes(id)ON DELETE CASCADE
;

IF OBJECT_ID(N'messaging.wolverine_control_queue', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_control_queue (
    id              uniqueidentifier    NOT NULL,
    message_type    varchar(500)        NOT NULL,
    node_id         uniqueidentifier    NOT NULL,
    body            varbinary(max)      NOT NULL,
    posted          datetimeoffset      NOT NULL DEFAULT GETUTCDATE(),
    expires         datetimeoffset      NULL,
CONSTRAINT pkey_wolverine_control_queue_id PRIMARY KEY (id)
);
END
IF OBJECT_ID(N'messaging.wolverine_agent_restrictions', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_agent_restrictions (
    id      uniqueidentifier    NOT NULL,
    uri     varchar(500)        NOT NULL,
    type    varchar(500)        NOT NULL,
    node    int                 NOT NULL DEFAULT 0,
CONSTRAINT pkey_wolverine_agent_restrictions_id PRIMARY KEY (id)
);
END
IF OBJECT_ID(N'messaging.wolverine_node_records', N'U') IS NULL
BEGIN
CREATE TABLE messaging.wolverine_node_records (
    id             int               NOT NULL IDENTITY,
    node_number    int               NOT NULL,
    event_name     varchar(500)      NOT NULL,
    timestamp      datetimeoffset    NOT NULL DEFAULT GETUTCDATE(),
    description    varchar(1000)     NULL,
CONSTRAINT pkey_wolverine_node_records_id PRIMARY KEY (id)
);
END
GO

-- ============================================================================
-- 3. Sagas: tablas genéricas, comunes a todas las specs
--    [SagaType] y [Operation] distinguen a qué saga y a qué operación pertenece cada fila;
--    los datos propios de cada una van en JSON o como texto, sin columnas por spec.
-- ============================================================================
IF OBJECT_ID(N'[messaging].[SagaInstances]', N'U') IS NULL
CREATE TABLE [messaging].[SagaInstances] (
    [Id] uniqueidentifier NOT NULL,
    [SagaType] varchar(100) NOT NULL,
    [Status] varchar(20) NOT NULL,
    [Step] varchar(100) NOT NULL,
    [Data] nvarchar(max) NULL,
    [Failure] nvarchar(max) NULL,
    [Language] varchar(10) NOT NULL,
    [Attempts] int NOT NULL CONSTRAINT [DF_SagaInstances_Attempts] DEFAULT ((0)),
    [CreatedAt] datetime2(7) NOT NULL,
    [StepStartedAt] datetime2(7) NOT NULL,
    [NextAttemptAt] datetime2(7) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_SagaInstances] PRIMARY KEY CLUSTERED ([Id]),
    CONSTRAINT [CK_SagaInstances_Status] CHECK ([Status] IN ('Running', 'Compensating', 'Completed', 'Failed')),
    CONSTRAINT [CK_SagaInstances_Data] CHECK ([Data] IS NULL OR ISJSON([Data]) = 1),
    CONSTRAINT [CK_SagaInstances_Failure] CHECK ([Failure] IS NULL OR ISJSON([Failure]) = 1)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SagaInstances_Pending' AND object_id = OBJECT_ID(N'[messaging].[SagaInstances]'))
  CREATE INDEX [IX_SagaInstances_Pending] ON [messaging].[SagaInstances] ([SagaType], [NextAttemptAt])
    WHERE [NextAttemptAt] IS NOT NULL;
GO

IF OBJECT_ID(N'[messaging].[SagaOperations]', N'U') IS NULL
CREATE TABLE [messaging].[SagaOperations] (
    [SagaId] uniqueidentifier NOT NULL,
    [Operation] varchar(100) NOT NULL,
    [ResourceId] varchar(64) NULL,
    [IsNew] bit NOT NULL,
    [CreatedAt] datetime2(7) NOT NULL,
    [ReleasedAt] datetime2(7) NULL,
    CONSTRAINT [PK_SagaOperations] PRIMARY KEY CLUSTERED ([SagaId], [Operation])
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SagaOperations_Resource' AND object_id = OBJECT_ID(N'[messaging].[SagaOperations]'))
  CREATE INDEX [IX_SagaOperations_Resource] ON [messaging].[SagaOperations] ([Operation], [ResourceId])
    WHERE [ReleasedAt] IS NULL;
GO
