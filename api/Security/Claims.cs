namespace Hms.Api.Security;

public static class HmsClaims
{
    public const string Kind = "hms_kind";
    public const string Patient = "patient";
    public const string Staff = "staff";
}

public static class Policies
{
    public const string Patient = "patient";
    public const string Staff = "staff";
    public const string Admin = "admin";
    public const string IssueAccessCodes = "issue-access-codes";
}
