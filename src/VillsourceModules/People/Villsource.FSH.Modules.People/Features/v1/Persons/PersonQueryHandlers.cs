using System.Linq.Expressions;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Persons;

namespace Villsource.FSH.Modules.People.Features.v1.Persons;

public sealed class SearchPersonsQueryValidator : AbstractValidator<SearchPersonsQuery>
{
    public SearchPersonsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
    }
}

public sealed class SearchPersonsSpec : Specification<Person, PersonSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<Person, object>>> SortMappings =
        new Dictionary<string, Expression<Func<Person, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["firstName"] = p => p.FirstName,
            ["lastName"] = p => p.LastName,
            ["internationalFirstName"] = p => p.InternationalFirstName,
            ["internationalLastName"] = p => p.InternationalLastName,
            ["email"] = p => p.PrimaryWorkEmail,
            ["isActive"] = p => p.IsActive,
            ["createdOnUtc"] = p => p.CreatedOnUtc
        };

    public SearchPersonsSpec(SearchPersonsQuery request, PeopleDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(dbContext);

        if (request.IsActive.HasValue)
        {
            Where(p => p.IsActive == request.IsActive.Value);
        }

        if (request.HasBoundUser.HasValue)
        {
            if (request.HasBoundUser.Value)
            {
                Where(p => p.UserId != null);
            }
            else
            {
                Where(p => p.UserId == null);
            }
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(p => dbContext.WorkRelationships.Any(w => w.PersonId == p.Id && w.LegalEntityRefId == leRef));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            Where(p =>
                EF.Functions.ILike(p.FirstName, $"%{kw}%") ||
                EF.Functions.ILike(p.LastName, $"%{kw}%") ||
                EF.Functions.ILike(p.InternationalFirstName, $"%{kw}%") ||
                EF.Functions.ILike(p.InternationalLastName, $"%{kw}%") ||
                EF.Functions.ILike(p.PrimaryWorkEmail, $"%{kw}%") ||
                (p.Nickname != null && EF.Functions.ILike(p.Nickname, $"%{kw}%")));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(p => p.InternationalLastName),
            sortMappings: SortMappings);

        Select(p => new PersonSummaryDto(
            p.ReferenceId,
            p.UserId,
            p.Title,
            p.FirstName,
            p.MiddleName,
            p.LastName,
            p.MiddleName == null ? p.Title + " " + p.FirstName + " " + p.LastName : p.Title + " " + p.FirstName + " " + p.MiddleName + " " + p.LastName,
            p.InternationalTitle,
            p.InternationalFirstName,
            p.InternationalMiddleName,
            p.InternationalLastName,
            p.InternationalMiddleName == null
                ? p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalLastName
                : p.InternationalTitle + " " + p.InternationalFirstName + " " + p.InternationalMiddleName + " " + p.InternationalLastName,
            p.Nickname,
            p.PrimaryWorkEmail,
            p.WorkPhone,
            p.AvatarFileRefId,
            p.IsActive,
            dbContext.WorkRelationships.Count(w => w.PersonId == p.Id && w.IsActive),
            p.CreatedOnUtc));
    }
}

public sealed class SearchPersonsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchPersonsQuery, PagedResponse<PersonSummaryDto>>
{
    public async ValueTask<PagedResponse<PersonSummaryDto>> Handle(
        SearchPersonsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.Persons
            .ApplySpecification(new SearchPersonsSpec(request, dbContext))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetPersonByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonByRefIdQuery, PersonDetailDto>
{
    public async ValueTask<PersonDetailDto> Handle(GetPersonByRefIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await LoadPersonAsync(dbContext, p => p.ReferenceId == request.PersonRefId.Trim(), request.IncludeSensitive, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        return MapPersonDetail(person, request.AsOfUtc, request.IncludeSensitive);
    }

    internal static async Task<Person?> LoadPersonAsync(
        PeopleDbContext dbContext,
        Expression<Func<Person, bool>> predicate,
        bool includeSensitive,
        CancellationToken cancellationToken)
    {
        IQueryable<Person> query = dbContext.Persons
            .AsNoTracking()
            .Include(p => p.NameHistory);

        if (includeSensitive)
        {
            query = query
                .Include(p => p.Identifications)
                .Include(p => p.EmergencyContacts);
        }

        return await query.FirstOrDefaultAsync(predicate, cancellationToken).ConfigureAwait(false);
    }

    internal static PersonDetailDto MapPersonDetail(Person person, DateTimeOffset? asOfUtc, bool includeSensitive)
    {
        var evaluatedUtc = asOfUtc?.ToUniversalTime();
        var slice = evaluatedUtc.HasValue ? person.GetNameSliceAsOf(evaluatedUtc.Value) : null;

        var title = slice?.Title ?? person.Title;
        var first = slice?.FirstName ?? person.FirstName;
        var middle = slice is not null ? slice.MiddleName : person.MiddleName;
        var last = slice?.LastName ?? person.LastName;
        var intlTitle = slice?.InternationalTitle ?? person.InternationalTitle;
        var intlFirst = slice?.InternationalFirstName ?? person.InternationalFirstName;
        var intlMiddle = slice is not null ? slice.InternationalMiddleName : person.InternationalMiddleName;
        var intlLast = slice?.InternationalLastName ?? person.InternationalLastName;

        PersonSensitiveProfileDto? sensitive = null;
        if (includeSensitive)
        {
            sensitive = new PersonSensitiveProfileDto(
                DateOfBirth: person.DateOfBirth,
                Gender: person.Gender,
                NationalityCode: person.NationalityCode,
                PersonalEmail: person.PersonalEmail,
                MobilePhone: person.MobilePhone,
                CurrentAddress: person.CurrentAddress,
                Identifications: person.Identifications
                    .Where(i => !i.IsDeleted)
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.IdentificationType, StringComparer.Ordinal)
                    .Select(i => new PersonIdentificationDto(
                        i.ReferenceId,
                        i.IdentificationType,
                        i.IssuingCountryCode,
                        i.DocumentNumber,
                        i.IssuedDate,
                        i.ExpiryDate,
                        i.IsPrimary,
                        i.AttachmentFileRefId))
                    .ToList(),
                EmergencyContacts: person.EmergencyContacts
                    .Where(e => !e.IsDeleted)
                    .OrderBy(e => e.PriorityOrder)
                    .Select(e => new EmergencyContactDto(
                        e.ReferenceId,
                        e.ContactName,
                        e.Relationship,
                        e.PrimaryPhone,
                        e.SecondaryPhone,
                        e.PriorityOrder))
                    .ToList());
        }

        var nameHistory = person.NameHistory
            .Where(n => !n.IsDeleted)
            .OrderByDescending(n => n.EffectiveFrom)
            .Select(n => new PersonNameSliceDto(
                n.ReferenceId,
                n.Title,
                n.FirstName,
                n.MiddleName,
                n.LastName,
                n.FullName,
                n.InternationalTitle,
                n.InternationalFirstName,
                n.InternationalMiddleName,
                n.InternationalLastName,
                n.InternationalFullName,
                n.EffectiveFrom,
                n.EffectiveTo,
                n.ChangeReason,
                n.SourceTransactionId))
            .ToList();

        return new PersonDetailDto(
            ReferenceId: person.ReferenceId,
            UserId: person.UserId,
            Title: title,
            FirstName: first,
            MiddleName: middle,
            LastName: last,
            FullName: PersonRules.FormatFullName(title, first, middle, last),
            InternationalTitle: intlTitle,
            InternationalFirstName: intlFirst,
            InternationalMiddleName: intlMiddle,
            InternationalLastName: intlLast,
            InternationalFullName: PersonRules.FormatFullName(intlTitle, intlFirst, intlMiddle, intlLast),
            Nickname: person.Nickname,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            WorkPhone: person.WorkPhone,
            AvatarFileRefId: person.AvatarFileRefId,
            IsActive: person.IsActive,
            EvaluatedAsOfUtc: evaluatedUtc,
            SensitiveProfile: sensitive,
            NameHistory: nameHistory,
            CreatedOnUtc: person.CreatedOnUtc,
            LastModifiedOnUtc: person.LastModifiedOnUtc);
    }
}

public sealed class GetPersonByUserIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonByUserIdQuery, PersonDetailDto>
{
    public async ValueTask<PersonDetailDto> Handle(GetPersonByUserIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await GetPersonByRefIdQueryHandler
            .LoadPersonAsync(dbContext, p => p.UserId == request.UserId.Trim(), request.IncludeSensitive, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"No person bound to user '{request.UserId}' was found.");

        return GetPersonByRefIdQueryHandler.MapPersonDetail(person, request.AsOfUtc, request.IncludeSensitive);
    }
}

public sealed class GetPersonNameHistoryQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonNameHistoryQuery, IReadOnlyList<PersonNameSliceDto>>
{
    public async ValueTask<IReadOnlyList<PersonNameSliceDto>> Handle(
        GetPersonNameHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .AsNoTracking()
            .Include(p => p.NameHistory)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        return person.NameHistory
            .Where(n => !n.IsDeleted)
            .OrderByDescending(n => n.EffectiveFrom)
            .Select(n => new PersonNameSliceDto(
                n.ReferenceId,
                n.Title,
                n.FirstName,
                n.MiddleName,
                n.LastName,
                n.FullName,
                n.InternationalTitle,
                n.InternationalFirstName,
                n.InternationalMiddleName,
                n.InternationalLastName,
                n.InternationalFullName,
                n.EffectiveFrom,
                n.EffectiveTo,
                n.ChangeReason,
                n.SourceTransactionId))
            .ToList();
    }
}
