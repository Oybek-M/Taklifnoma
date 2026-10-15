namespace Taklifnoma.Domain.Entities;

/// <summary>A slug that users may not claim (routes, system names).</summary>
public class ReservedSlug
{
    public string Slug { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}
