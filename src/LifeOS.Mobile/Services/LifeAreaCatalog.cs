using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

public static class LifeAreaCatalog
{
    private static readonly IReadOnlyList<(LifeArea Area, string[] Terms)> InferenceRules =
    [
        (LifeArea.Business,
        [
            "شرکت", "کار", "شغل", "کسب", "برنامه نویس", "برنامه‌نویس",
            "business", "career", "job", "work", "company", "developer"
        ]),
        (LifeArea.Financial,
        [
            "پول", "مالی", "پس انداز", "پس‌انداز", "درآمد", "هزینه", "بدهی",
            "financial", "money", "income", "saving", "expense", "debt"
        ]),
        (LifeArea.Health,
        [
            "سلامت", "ورزش", "خواب", "انرژی", "خسته", "غذا", "درمان", "استرس", "اضطراب",
            "health", "sleep", "exercise", "energy", "tired", "food", "care", "stress", "anxious", "worried"
        ]),
        (LifeArea.FamilyFriends,
        [
            "خانواده", "دوست", "والد", "مادر", "پدر", "خواهر", "برادر",
            "family", "friend", "parent", "mother", "father", "sister", "brother"
        ]),
        (LifeArea.LoveRomance,
        [
            "عشق", "همسر", "رابطه عاطفی", "پارتنر", "نامزد",
            "love", "romance", "partner", "spouse", "relationship"
        ]),
        (LifeArea.PersonalDevelopmentSpirituality,
        [
            "یادگیری", "مطالعه", "رشد", "معنویت", "مدیتیشن", "کتاب", "خودشناسی",
            "learn", "study", "growth", "spiritual", "meditation", "book", "self-awareness"
        ]),
        (LifeArea.RecreationEntertainment,
        [
            "بازی", "تفریح", "سرگرمی", "فیلم", "سفر", "گیم", "استراحت",
            "game", "gaming", "play", "entertainment", "movie", "travel", "hobby", "rest"
        ]),
        (LifeArea.LivingEnvironment,
        [
            "خانه", "خونه", "اتاق", "محله", "محیط", "مرتب", "نظم",
            "home", "room", "neighborhood", "environment", "house", "space"
        ])
    ];

    public static IReadOnlyList<LifeArea> All { get; } = Enum.GetValues<LifeArea>();

    public static string Title(LocalizationService text, LifeArea area) => area switch
    {
        LifeArea.Business => text["AreaBusiness"],
        LifeArea.Financial => text["AreaFinancial"],
        LifeArea.Health => text["AreaHealth"],
        LifeArea.FamilyFriends => text["AreaFamilyFriends"],
        LifeArea.LoveRomance => text["AreaLoveRomance"],
        LifeArea.PersonalDevelopmentSpirituality => text["AreaPersonalDevelopmentSpirituality"],
        LifeArea.RecreationEntertainment => text["AreaRecreationEntertainment"],
        LifeArea.LivingEnvironment => text["AreaLivingEnvironment"],
        _ => area.ToString()
    };

    public static string Description(LocalizationService text, LifeArea area) => area switch
    {
        LifeArea.Business => text["AreaBusinessDescription"],
        LifeArea.Financial => text["AreaFinancialDescription"],
        LifeArea.Health => text["AreaHealthDescription"],
        LifeArea.FamilyFriends => text["AreaFamilyFriendsDescription"],
        LifeArea.LoveRomance => text["AreaLoveRomanceDescription"],
        LifeArea.PersonalDevelopmentSpirituality => text["AreaPersonalDevelopmentSpiritualityDescription"],
        LifeArea.RecreationEntertainment => text["AreaRecreationEntertainmentDescription"],
        LifeArea.LivingEnvironment => text["AreaLivingEnvironmentDescription"],
        _ => string.Empty
    };

    public static LifeArea? InferFromText(string? value)
    {
        var matches = InferAllFromText(value);
        return matches.Count == 0 ? null : matches[0];
    }

    public static IReadOnlyList<LifeArea> InferAllFromText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<LifeArea>();
        }

        var normalized = value.Trim().ToLowerInvariant();
        return InferenceRules
            .Where(rule => rule.Terms.Any(term => normalized.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Select(rule => rule.Area)
            .Distinct()
            .ToArray();
    }
}
