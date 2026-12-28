namespace Saga.Messaging;

public sealed record MessageRoute(Type MessageType, bool UsesOutbox, TimeSpan? TimeToLive);
