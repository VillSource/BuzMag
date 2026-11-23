using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.FSH.Modules.Organization.Contracts.v1.LegalEntities.Queries;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Commands;

public sealed class CreateEmployeeCommandHandler(
    EmployeesDbContext dbContext,
    ISender sender,
    IUserService userService)
    : ICommandHandler<CreateEmployeeCommand, string>
{
    public async ValueTask<string> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var leRefId = request.LegalEntityRefId.Trim();
        _ = await sender.Send(new GetLegalEntityByRefIdQuery(leRefId), cancellationToken).ConfigureAwait(false);

        var normalizedCode = EmployeeRules.NormalizeAndValidateEmployeeCode(request.EmployeeCode);
        var normalizedWorkEmail = EmployeeRules.NormalizeAndValidateEmail(request.WorkEmail, nameof(request.WorkEmail));
        var normalizedUserId = EmployeeRules.NormalizeOptional(request.UserId);

        if (normalizedUserId is not null)
        {
            _ = await userService.GetAsync(normalizedUserId, cancellationToken).ConfigureAwait(false);
        }

        var conflicts = await dbContext.Employees
            .AsNoTracking()
            .Where(e =>
                (e.LegalEntityRefId == leRefId && (e.EmployeeCode == normalizedCode || e.WorkEmail == normalizedWorkEmail)) ||
                (normalizedUserId != null && e.UserId == normalizedUserId))
            .Select(e => new { e.EmployeeCode, e.WorkEmail, e.UserId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (conflicts is not null)
        {
            if (normalizedUserId is not null && string.Equals(conflicts.UserId, normalizedUserId, StringComparison.Ordinal))
            {
                throw new ConflictException($"User '{normalizedUserId}' is already bound to another employee.");
            }

            if (string.Equals(conflicts.EmployeeCode, normalizedCode, StringComparison.Ordinal))
            {
                throw new ConflictException($"Employee code '{normalizedCode}' already exists in legal entity '{leRefId}'.");
            }

            throw new ConflictException($"Work email '{normalizedWorkEmail}' already exists in legal entity '{leRefId}'.");
        }

        var employee = Employee.Create(
            legalEntityRefId: leRefId,
            employeeCode: normalizedCode,
            title: request.Title,
            firstName: request.FirstName,
            lastName: request.LastName,
            internationalTitle: request.InternationalTitle,
            internationalFirstName: request.InternationalFirstName,
            internationalLastName: request.InternationalLastName,
            workEmail: normalizedWorkEmail,
            employmentType: request.EmploymentType,
            status: request.Status,
            hireDate: request.HireDate,
            middleName: request.MiddleName,
            internationalMiddleName: request.InternationalMiddleName,
            nickname: request.Nickname,
            userId: normalizedUserId,
            personalEmail: request.PersonalEmail,
            workPhone: request.WorkPhone,
            mobilePhone: request.MobilePhone,
            avatarUrl: request.AvatarUrl,
            address: request.Address,
            dateOfBirth: request.DateOfBirth,
            gender: request.Gender,
            nationality: request.Nationality,
            nationalId: request.NationalId,
            passportNumber: request.PassportNumber,
            emergencyContactName: request.EmergencyContactName,
            emergencyContactRelationship: request.EmergencyContactRelationship,
            emergencyContactPhone: request.EmergencyContactPhone,
            probationEndDate: request.ProbationEndDate,
            isActive: request.IsActive);

        await dbContext.Employees.AddAsync(employee, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return employee.ReferenceId;
    }
}
