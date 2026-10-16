namespace Taklifnoma.Application.Media;

public class MediaOptions
{
    public const string SectionName = "Media";

    public string Root { get; set; } = ".data/media";
    public string Quarantine { get; set; } = ".data/quarantine";
    public string PublicBaseUrl { get; set; } = "/media";
}
