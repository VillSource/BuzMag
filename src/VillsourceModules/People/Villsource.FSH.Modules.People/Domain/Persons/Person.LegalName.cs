namespace Villsource.FSH.Modules.People.Domain.Persons;

public sealed partial class Person
{
    public PersonNameHistory ChangeLegalName(
        string title,
        string firstName,
        string? middleName,
        string lastName,
        string internationalTitle,
        string internationalFirstName,
        string? internationalMiddleName,
        string internationalLastName,
        DateTimeOffset effectiveFromUtc,
        string? reason = null,
        DateTimeOffset? currentClockUtc = null)
    {
        EnsureNotDeleted();

        var normTitle = PersonRules.NormalizeRequiredText(title, nameof(title), PersonRules.MaxTitleLength);
        var normFirst = PersonRules.NormalizeRequiredText(firstName, nameof(firstName), PersonRules.MaxNameLength);
        var normMiddle = PersonRules.NormalizeOptionalText(middleName, PersonRules.MaxNameLength, nameof(middleName));
        var normLast = PersonRules.NormalizeRequiredText(lastName, nameof(lastName), PersonRules.MaxNameLength);

        var normIntlTitle = PersonRules.NormalizeRequiredText(internationalTitle, nameof(internationalTitle), PersonRules.MaxTitleLength);
        var normIntlFirst = PersonRules.NormalizeRequiredText(internationalFirstName, nameof(internationalFirstName), PersonRules.MaxNameLength);
        var normIntlMiddle = PersonRules.NormalizeOptionalText(internationalMiddleName, PersonRules.MaxNameLength, nameof(internationalMiddleName));
        var normIntlLast = PersonRules.NormalizeRequiredText(internationalLastName, nameof(internationalLastName), PersonRules.MaxNameLength);

        var utcFrom = effectiveFromUtc.ToUniversalTime();
        var activeSlices = _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.EffectiveFrom)
            .ToList();

        if (activeSlices.Any(s => s.EffectiveFrom == utcFrom))
        {
            throw new InvalidOperationException($"A legal name change already exists at exact effective timestamp '{utcFrom:O}'.");
        }

        var nextSlice = activeSlices.FirstOrDefault(s => s.EffectiveFrom > utcFrom);
        var containingSlice = activeSlices.LastOrDefault(s =>
            s.EffectiveFrom < utcFrom && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > utcFrom));

        containingSlice?.CloseAt(utcFrom);

        var newSlice = PersonNameHistory.Create(
            personId: Id,
            title: normTitle,
            firstName: normFirst,
            middleName: normMiddle,
            lastName: normLast,
            internationalTitle: normIntlTitle,
            internationalFirstName: normIntlFirst,
            internationalMiddleName: normIntlMiddle,
            internationalLastName: normIntlLast,
            effectiveFromUtc: utcFrom,
            effectiveToUtc: nextSlice?.EffectiveFrom,
            changeReason: reason);

        _nameHistory.Add(newSlice);

        var nowUtc = (currentClockUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        SyncCurrentDenormalizedNameAt(nowUtc);

        RaisePersonUpdatedEvent();
        return newSlice;
    }

    public void SyncCurrentDenormalizedNameAt(DateTimeOffset asOfUtc)
    {
        var slice = GetNameSliceAsOf(asOfUtc);
        if (slice is null) return;

        Title = slice.Title;
        FirstName = slice.FirstName;
        MiddleName = slice.MiddleName;
        LastName = slice.LastName;
        InternationalTitle = slice.InternationalTitle;
        InternationalFirstName = slice.InternationalFirstName;
        InternationalMiddleName = slice.InternationalMiddleName;
        InternationalLastName = slice.InternationalLastName;
    }

    public PersonNameHistory? GetNameSliceAsOf(DateTimeOffset asOfUtc)
    {
        var utc = asOfUtc.ToUniversalTime();
        var exact = _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault(s => s.IsEffectiveAt(utc));

        return exact ?? _nameHistory
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.EffectiveFrom)
            .FirstOrDefault();
    }
}
