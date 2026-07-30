namespace LifeOS.Domain.Enums;

public enum WorkItemStatus { Pending = 0, InProgress = 1, Completed = 2 }
public enum TaskPriority { Low = 0, Medium = 1, High = 2, Critical = 3 }
public enum GoalStatus { Active = 0, Paused = 1, Completed = 2 }
public enum BrainDumpClassification { Task = 0, Goal = 1, Habit = 2, Note = 3 }
public enum BrainDumpProcessingStatus { Pending = 0, Processed = 1, Failed = 2 }
public enum LifeArea { Career = 0, Health = 1, Learning = 2, PersonalDevelopment = 3 }
public enum PlanItemType { TopPriority = 0, RecommendedTask = 1, SuggestedHabit = 2 }
public enum PlanGenerationSource { Local = 0, ArtificialIntelligence = 1 }
