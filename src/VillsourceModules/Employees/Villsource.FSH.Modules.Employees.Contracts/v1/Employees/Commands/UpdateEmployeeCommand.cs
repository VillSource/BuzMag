using Mediator;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;

public sealed record UpdateEmployeeCommand(
    string RefId,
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
    DateTimeOffset? ProbationEndDate = null) : ICommand<string>;
