namespace Commons.Messaging;

public sealed record MessageRoute(Type MessageType, bool UsesOutbox, TimeSpan? TimeToLive);
