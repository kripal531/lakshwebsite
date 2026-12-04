namespace Laksh.Domain.Enums;

public enum ProjectStatus
{
    Draft = 0,
    Ongoing = 1,
    Completed = 2,
    Archived = 3
}

public enum EnquiryStatus
{
    New = 0,
    Contacted = 1,
    SiteVisit = 2,
    EstimateSent = 3,
    Won = 4,
    Lost = 5
}

public enum AdminRole
{
    Admin = 0,
    Editor = 1
}
