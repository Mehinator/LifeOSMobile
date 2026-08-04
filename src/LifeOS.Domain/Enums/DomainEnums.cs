namespace LifeOS.Domain.Enums;

public enum WorkItemStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Blocked = 3,
    Deferred = 4,
    Canceled = 5
}
public enum TaskPriority { Low = 0, Medium = 1, High = 2, Critical = 3 }
public enum GoalStatus { Active = 0, Paused = 1, Completed = 2 }
public enum BrainDumpClassification
{
    Task = 0,
    Goal = 1,
    Habit = 2,
    Note = 3,
    Memory = 4,
    Concern = 5
}
public enum BrainDumpProcessingStatus
{
    Pending = 0,
    Processed = 1,
    Failed = 2,
    Suggested = 3,
    Ignored = 4
}

/// <summary>
/// The one canonical life-area taxonomy used by the Life Wheel, tasks, goals,
/// habits, memories, reports, and graph nodes. These values are fixed product
/// concepts and are not user-editable.
/// </summary>
public enum LifeArea
{
    Business = 0,
    Financial = 1,
    Health = 2,
    FamilyFriends = 3,
    LoveRomance = 4,
    PersonalDevelopmentSpirituality = 5,
    RecreationEntertainment = 6,
    LivingEnvironment = 7
}

public enum PlanItemType { TopPriority = 0, RecommendedTask = 1, SuggestedHabit = 2, GoalStep = 3, CoachMission = 4 }
public enum PlanGenerationSource { Local = 0, ArtificialIntelligence = 1 }
public enum ReportPeriod { Daily = 0, Weekly = 1, Monthly = 2 }

public enum MemoryKind
{
    Memory = 0,
    Preference = 1,
    Constraint = 2,
    Decision = 3,
    Event = 4,
    Person = 5,
    Place = 6,
    Skill = 7,
    Topic = 8,
    Organization = 9,
    Activity = 10,
    Habit = 11,
    Game = 12,
    Goal = 13,
    Task = 14,
    Emotion = 15,
    Routine = 16,
    Role = 17,
    LifeArea = 18
}

public enum FactStatus
{
    ExplicitFact = 0,
    ImportedFact = 1,
    ObservedPattern = 2,
    Inference = 3,
    ConfirmedInference = 4
}

public enum MemoryScope { Temporary = 0, Working = 1, LongTerm = 2 }
public enum MemorySensitivity { Normal = 0, Private = 1, Sensitive = 2 }
public enum MemoryRelationType
{
    RelatedTo = 0,
    Supports = 1,
    Blocks = 2,
    CausedBy = 3,
    PartOf = 4,
    PreferredFor = 5,
    OccurredAt = 6,
    WorksAt = 7,
    HasRole = 8,
    ColleagueOf = 9,
    Plays = 10,
    Includes = 11,
    Causes = 12,
    BelongsToArea = 13,
    PartOfRoutine = 14,
    Prefers = 15,
    Affects = 16,
    Knows = 17,
    ParticipatedIn = 18,
    HasHabit = 19,
    Pursues = 20,
    Plans = 21,
    LivesIn = 22
}

public enum ActivityResolution { Unknown = 0, Completed = 1, Skipped = 2 }
public enum PreferredTimeOfDay { Any = 0, Morning = 1, Afternoon = 2, Evening = 3 }
public enum EnergyRequirement { Low = 0, Medium = 1, High = 2 }

/// <summary>
/// Build/Maintain habits reward doing the behavior. Reduce/Quit habits reward
/// staying under a limit or avoiding the behavior; a recorded occurrence is a slip.
/// </summary>
public enum HabitDirection
{
    Build = 0,
    Maintain = 1,
    Reduce = 2,
    Quit = 3
}

public enum CoachProgramStatus { Active = 0, Paused = 1, Completed = 2 }
public enum CoachMissionStatus { Pending = 0, Completed = 1, Skipped = 2 }
public enum CoachEvaluationSource { RuleEngine = 0, ArtificialIntelligence = 1, User = 2, HumanCoach = 3 }
public enum DailyEnergyLevel { Low = 0, Medium = 1, High = 2 }

public enum LocalAccountType
{
    Personal = 0,
    CoachPublisher = 1,
    OrganizationUser = 2
}

public enum ScoreConfidence
{
    Insufficient = 0,
    Low = 1,
    Medium = 2,
    High = 3
}
