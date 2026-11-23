using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Exceptions;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Domain.Employees;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Commands;

public sealed class UpdateEmployeeCommandHandler(EmployeesDbContext dbContext)
    : ICommandHandler<UpdateEmployeeCommand, string>
{
    public async ValueTask<string> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedCode = EmployeeRules.NormalizeAndValidateEmployeeCode(request.EmployeeCode);
        var normalizedWorkEmail = EmployeeRules.NormalizeAndValidateEmail(request.WorkEmail, nameof(request.WorkEmail));

        var target = await dbContext.Employees
                         .Where(e => e.ReferenceId == request.RefId)
                         .Select(e => new
                         {
                             Entity = e,
                             CodeExists = e.EmployeeCode != normalizedCode &&
                                          dbContext.Employees.Any(other =>
                                              other.LegalEntityRefId == e.LegalEntityRefId &&
                                              other.EmployeeCode == normalizedCode &&
                                              other.Id != e.Id),
                             EmailExists = e.WorkEmail != normalizedWorkEmail &&
                                           dbContext.Employees.Any(other =>
                                               other.LegalEntityRefId == e.LegalEntityRefId &&
                                               other.WorkEmail == normalizedWorkEmail &&
                                               other.Id != e.Id)
                         })
                         .FirstOrDefaultAsync(cancellationToken)
                         .ConfigureAwait(false)
                     ?? throw new NotFoundException($"Employee '{request.RefId}' was not found.");

        if (target.CodeExists)
        {
            throw new ConflictException($"Employee code '{normalizedCode}' already exists in this legal entity.");
        }

        if (target.EmailExists)
        {
            throw new ConflictException($"Work email '{normalizedWorkEmail}' already exists in this legal entity.");
        }

        var changed = target.Entity.Update(
            employeeCode: normalizedCode,
            title: request.Title,
            firstName: request.FirstName,
            lastName: request.LastName,
            internationalTitle: request.InternationalTitle,
            internationalFirstName: request.InternationalFirstName,
            internationalLastName: request.InternationalLastName,
            workEmail: normalizedWorkEmail,
            employmentType: request.EmploymentType,
            hireDate: request.HireDate,
            middleName: request.MiddleName,
            internationalMiddleName: request.InternationalMiddleName,
            nickname: request.Nickname,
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
            probationEndDate: request.ProbationEndDate);

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return target.Entity.ReferenceId;
    }
}
