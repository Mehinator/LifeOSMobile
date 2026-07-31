namespace LifeOS.Domain.Enums;

public enum WorkItemStatus { Pending = 0, InProgress = 1, Completed = 2 }
public enum TaskPriority { Low = 0, Medium = 1, High = 2, Critical = 3 }
public enum GoalStatus { Active = 0, Paused = 1, Completed = 2 }
public enum BrainDumpClassification { Task = 0, Goal = 1, Habit = 2, Note = 3 }
public enum BrainDumpProcessingStatus { Pending = 0, Processed = 1, Failed = 2 }
public enum LifeArea { Career = 0, Health = 1, Learning = 2, PersonalDevelopment = 3 }
public enum PlanItemType { TopPriority = 0, RecommendedTask = 1, SuggestedHabit = 2, GoalStep = 3, CoachMission = 4 }
public enum PlanGenerationSource { Local = 0, ArtificialIntelligence = 1 }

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
    Topic = 8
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
public enum MemoryRelationType { RelatedTo = 0, Supports = 1, Blocks = 2, CausedBy = 3, PartOf = 4, PreferredFor = 5, OccurredAt = 6 }
public enum ActivityResolution { Unknown = 0, Completed = 1, Skipped = 2 }
public enum PreferredTimeOfDay { Any = 0, Morning = 1, Afternoon = 2, Evening = 3 }
public enum EnergyRequirement { Low = 0, Medium = 1, High = 2 }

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

public enum LifeWheelDomain
{
    HealthEnergy = 0,
    MentalWellbeing = 1,
    Relationships = 2,
    Career = 3,
    Finance = 4,
    LearningGrowth = 5,
    Recreation = 6,
    MeaningContribution = 7
}

public enum ScoreConfidence
{
    Insufficient = 0,
    Low = 1,
    Medium = 2,
    High = 3
}
