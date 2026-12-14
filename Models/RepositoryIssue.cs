namespace AliceToolkit.Models;

public sealed record RepositoryIssue(int Number, string Title, bool Closed, DateTimeOffset Updated, int Comments);
