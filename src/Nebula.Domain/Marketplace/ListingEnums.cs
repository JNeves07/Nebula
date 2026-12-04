namespace Nebula.Domain.Marketplace;

public enum ListingKind
{
    Sale = 1,
    Trade = 2,
    Donation = 3
}

public enum ListingCondition
{
    New = 1,
    LikeNew = 2,
    Good = 3,
    Fair = 4
}

public enum ListingStatus
{
    Available = 1,
    Reserved = 2,
    Completed = 3,
    Cancelled = 4
}
