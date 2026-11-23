using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Endpoints;

internal sealed record CreateEmployeeRequest(
    string LegalEntityRefId,
    string EmployeeCode,
    string Title,
    string FirstName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string InternationalLastName,
    string WorkEmail,
    string EmploymentType,
    string Status,
    DateTimeOffset HireDate,
    string? MiddleName = null,
    string? InternationalMiddleName = null,
    string? Nickname = null,
    string? UserId = null,
    string? PersonalEmail = null,
    string? WorkPhone = null,
    string? MobilePhone = null,
    string? AvatarUrl = null,
    Address? Address = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? Nationality = null,
    string? NationalId = null,
    string? PassportNumber = null,
    string? EmergencyContactName = null,
    string? EmergencyContactRelationship = null,
    string? EmergencyContactPhone = null,
    DateTimeOffset? ProbationEndDate = null,
    bool IsActive = true);

internal sealed record UpdateEmployeeRequest(
    string EmployeeCode,
    string Title,
    string FirstName,
    string LastName,
    string InternationalTitle,
    string InternationalFirstName,
    string InternationalLastName,
    string WorkEmail,
    string EmploymentType,
    DateTimeOffset HireDate,
    string? MiddleName = null,
    string? InternationalMiddleName = null,
    string? Nickname = null,
    string? PersonalEmail = null,
    string? WorkPhone = null,
    string? MobilePhone = null,
    string? AvatarUrl = null,
    Address? Address = null,
    DateOnly? DateOfBirth = null,
    string? Gender = null,
    string? Nationality = null,
    string? NationalId = null,
    string? PassportNumber = null,
    string? EmergencyContactName = null,
    string? EmergencyContactRelationship = null,
    string? EmergencyContactPhone = null,
    DateTimeOffset? ProbationEndDate = null);

internal sealed record UpdateEmployeeStatusRequest(string Status);

internal sealed record BindEmployeeUserRequest(string UserId);

internal sealed record TerminateEmployeeRequest(DateTimeOffset TerminationDate, string? Reason = null);

internal sealed record SearchEmployeesRequest
{
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    public string? Sort { get; set; }
    public string? Keyword { get; set; }
    public string? LegalEntityRefId { get; set; }
    public string? OrgUnitRefId { get; set; }
    public string? PositionRefId { get; set; }
    public string? Status { get; set; }
    public string? EmploymentType { get; set; }
    public bool? HasUserAccount { get; set; }
    public bool? IsActive { get; set; }
}

internal sealed record GetEmployeeLookupsRequest(
    string? LegalEntityRefId = null,
    string? OrgUnitRefId = null,
    string? Keyword = null,
    bool ActiveOnly = true);
