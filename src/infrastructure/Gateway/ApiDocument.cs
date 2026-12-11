namespace Gateway;

internal sealed record ApiDocument(string Name, string Title, string Url)
{
  public const string SectionName = "ApiDocuments";
}
