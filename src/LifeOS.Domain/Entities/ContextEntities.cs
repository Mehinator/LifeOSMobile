using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class DailyCheckIn : Entity
{
    private DailyCheckIn(Guid id) : base(id) { }

    public DailyCheckIn(DateOnly date, DateTimeOffset now, Guid? id = null) : base(id)
    {
        Date = date;
        SetAudit(now, now, null);
    }

    public DateOnly Date { get; private set; }
    public string MorningFocus { get; private set; } = string.Empty;
    public DailyEnergyLevel MorningEnergy { get; private set; } = DailyEnergyLevel.Medium;
    public DateTimeOffset? MorningCompletedAtUtc { get; private set; }
    public string EveningReflection { get; private set; } = string.Empty;
    public DateTimeOffset? EveningCompletedAtUtc { get; private set; }

    public bool HasMorningCheckIn => MorningCompletedAtUtc.HasValue;
    public bool HasEveningCheckIn => EveningCompletedAtUtc.HasValue;

    public void SetMorning(string focus, DailyEnergyLevel energy, DateTimeOffset now)
    {
        MorningFocus = focus?.Trim() ?? string.Empty;
        MorningEnergy = energy;
        MorningCompletedAtUtc = now;
        Touch(now);
    }

    public void SetEvening(string reflection, DateTimeOffset now)
    {
        EveningReflection = reflection?.Trim() ?? string.Empty;
        EveningCompletedAtUtc = now;
        Touch(now);
    }

    public static DailyCheckIn Rehydrate(
        Guid id,
        DateOnly date,
        string morningFocus,
        DailyEnergyLevel morningEnergy,
        DateTimeOffset? morningCompletedAtUtc,
        string eveningReflection,
        DateTimeOffset? eveningCompletedAtUtc,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var checkIn = new DailyCheckIn(id)
        {
            Date = date,
            MorningFocus = morningFocus,
            MorningEnergy = morningEnergy,
            MorningCompletedAtUtc = morningCompletedAtUtc,
            EveningReflection = eveningReflection,
            EveningCompletedAtUtc = eveningCompletedAtUtc
        };
        checkIn.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return checkIn;
    }
}
