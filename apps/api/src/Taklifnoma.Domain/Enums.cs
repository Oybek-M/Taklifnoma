namespace Taklifnoma.Domain;

public enum UserStatus
{
    Active,
    Banned,
}

public enum InvitationStatus
{
    Draft,
    Published,
    Unpublished,
    Blocked,
}

public enum SlugKind
{
    Random,
    Vanity,
}

public enum VersionKind
{
    Autosave,
    Publish,
}

public enum RsvpAnswer
{
    Yes,
    No,
    Maybe,
}

public enum WishStatus
{
    Pending,
    Approved,
    Hidden,
}

public enum MediaKind
{
    Image,
    Audio,
}
