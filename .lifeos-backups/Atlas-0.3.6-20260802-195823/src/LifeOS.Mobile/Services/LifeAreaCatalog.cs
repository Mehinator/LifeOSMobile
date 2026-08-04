using LifeOS.Domain.Enums;

namespace LifeOS.Mobile.Services;

public static class LifeAreaCatalog
{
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
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim().ToLowerInvariant();
        if (ContainsAny(text, "شرکت", "کار", "شغل", "کسب", "برنامه نویس", "برنامه‌نویس", "business", "career", "job", "work", "company"))
            return LifeArea.Business;
        if (ContainsAny(text, "پول", "مالی", "پس انداز", "پس‌انداز", "درآمد", "هزینه", "financial", "money", "income", "saving"))
            return LifeArea.Financial;
        if (ContainsAny(text, "سلامت", "ورزش", "خواب", "انرژی", "خسته", "غذا", "health", "sleep", "exercise", "energy", "tired"))
            return LifeArea.Health;
        if (ContainsAny(text, "خانواده", "دوست", "والد", "مادر", "پدر", "family", "friend"))
            return LifeArea.FamilyFriends;
        if (ContainsAny(text, "عشق", "همسر", "رابطه عاطفی", "پارتنر", "love", "romance", "partner", "spouse"))
            return LifeArea.LoveRomance;
        if (ContainsAny(text, "یادگیری", "مطالعه", "رشد", "معنویت", "مدیتیشن", "کتاب", "learn", "study", "growth", "spiritual", "meditation"))
            return LifeArea.PersonalDevelopmentSpirituality;
        if (ContainsAny(text, "بازی", "تفریح", "سرگرمی", "فیلم", "سفر", "game", "play", "entertainment", "movie", "travel"))
            return LifeArea.RecreationEntertainment;
        if (ContainsAny(text, "خانه", "خونه", "اتاق", "محله", "محیط", "مرتب", "home", "room", "neighborhood", "environment"))
            return LifeArea.LivingEnvironment;
        return null;
    }

    private static bool ContainsAny(string text, params string[] values) => values.Any(text.Contains);
}
