namespace Gateway.Test;

internal sealed record ReceivedRequest(
  string Method, string PathAndQuery, string AcceptLanguage, string Pagination, string Body, string Authorization,
  string ForwardedFor);
