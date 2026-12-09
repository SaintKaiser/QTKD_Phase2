namespace QTKD.Api.Domain.Enums;

public enum CustomerStatus
{
    Active = 1,
    Suspended = 2
}

public enum ContractStatus
{
    Draft = 1,
    PendingApproval = 2,
    UnderReview = 3,
    Approved = 4,
    Active = 5,
    Rejected = 6,
    RevisionRequested = 7,
    Cancelled = 8,
    Expired = 9
}

public enum PriceListStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Effective = 4,
    Rejected = 5,
    Superseded = 6,
    Expired = 7
}
