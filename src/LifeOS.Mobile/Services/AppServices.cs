using System.Globalization;
using LifeOS.Application.Abstractions;
using Microsoft.Maui.Storage;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace LifeOS.Mobile.Services;

public sealed class PreferencesSettings : IUserPrivacySettings, IPlanningSettings, ITimeZoneSettings
{
    private const string AiConsentKey="settings.ai-consent";
    private const string LanguageKey="settings.language";
    private const string ThemeKey="settings.theme";
    private const string DailyAvailableMinutesKey="settings.daily-available-minutes";
    private const string UseDailyCapacityLimitKey="settings.use-daily-capacity-limit";
    private const string UseDeviceTimeZoneKey="settings.use-device-time-zone";
    private const string TimeZoneIdKey="settings.time-zone-id";
    private const string OnboardingCompletedKey="settings.onboarding-completed";
    private const string GrowthHapticsKey="settings.growth-haptics";
    private const string GrowthSoundKey="settings.growth-sound";
    public bool AiProcessingAllowed { get=>Preferences.Default.Get(AiConsentKey,true); set=>Preferences.Default.Set(AiConsentKey,value); }
    public int DailyAvailableMinutes { get=>Math.Clamp(Preferences.Default.Get(DailyAvailableMinutesKey,90),15,720); set=>Preferences.Default.Set(DailyAvailableMinutesKey,Math.Clamp(value,15,720)); }
    public bool UseDailyCapacityLimit { get=>Preferences.Default.Get(UseDailyCapacityLimitKey,false); set=>Preferences.Default.Set(UseDailyCapacityLimitKey,value); }
    public bool UseDeviceTimeZone { get=>Preferences.Default.Get(UseDeviceTimeZoneKey,true); set=>Preferences.Default.Set(UseDeviceTimeZoneKey,value); }
    public string TimeZoneId { get=>Preferences.Default.Get(TimeZoneIdKey,TimeZoneInfo.Local.Id); set=>Preferences.Default.Set(TimeZoneIdKey,string.IsNullOrWhiteSpace(value)?TimeZoneInfo.Local.Id:value); }
    public bool OnboardingCompleted { get=>Preferences.Default.Get(OnboardingCompletedKey,false); set=>Preferences.Default.Set(OnboardingCompletedKey,value); }
    public bool GrowthHapticsEnabled { get=>Preferences.Default.Get(GrowthHapticsKey,true); set=>Preferences.Default.Set(GrowthHapticsKey,value); }
    public bool GrowthSoundEnabled { get=>Preferences.Default.Get(GrowthSoundKey,false); set=>Preferences.Default.Set(GrowthSoundKey,value); }
    public bool TaskRemindersEnabled { get=>Preferences.Default.Get("settings.task-reminders",true); set=>Preferences.Default.Set("settings.task-reminders",value); }
    public string Language
    {
        get
        {
            var systemDefault = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
                .Equals("fa", StringComparison.OrdinalIgnoreCase)
                ? "fa"
                : "en";
            return Preferences.Default.Get(LanguageKey, systemDefault);
        }
        set => Preferences.Default.Set(LanguageKey, value);
    }
    public AppTheme Theme { get=>Enum.TryParse<AppTheme>(Preferences.Default.Get(ThemeKey,"Unspecified"),out var x)?x:AppTheme.Unspecified; set=>Preferences.Default.Set(ThemeKey,value.ToString()); }
}

public sealed class LocalizationService(PreferencesSettings settings)
{
    private static readonly IReadOnlyDictionary<string,string> En=new Dictionary<string,string>
    {
        ["AppTitle"]="Zistara",["AppSubtitle"]="Your memory, plan, and growth",["PhaseOneLabel"]="Alpha 1 • Context & Coach",
        ["Dashboard"]="Dashboard",["BrainDump"]="Brain Dump",["Tasks"]="Tasks",["Goals"]="Goals",["Habits"]="Habits",["Reports"]="Reports",["Settings"]="Settings",
        ["TodayPlan"]="Today's plan",["TopPriority"]="Top priority",["RecommendedTask"]="Recommended task",["SuggestedHabit"]="Suggested habit",["RecentEntries"]="Recent captures",["Classification"]="Classification",["GeneratePlan"]="Generate plan",["LifeBalance"]="Life Balance",["TodayHabits"]="Today's habits",["ActiveGoals"]="Active goals",["NoData"]="No data yet",["QuickStart"]="Quick start",["QuickStartHint"]="Add your first thought, task, goal, or habit to activate the dashboard.",
        ["CaptureThought"]="Capture a thought",["OpenTasks"]="Open tasks",["OpenGoals"]="Open goals",["OpenHabits"]="Open habits",
        ["PlanNotGenerated"]="Add at least one task, goal, or habit, then generate today's plan.",["AddDataBeforePlan"]="There is nothing to plan yet. Add a task, goal, or habit first.",
        ["NoPlanItems"]="No plan items yet",["NoHabitsYet"]="No habits have been added yet.",["NoGoalsYet"]="No active goals have been added yet.",["BalanceNeedsData"]="Add activity in a life area to calculate its score.",
        ["CaptureHint"]="Write anything on your mind...",["Organize"]="Organize with AI",["LocalMode"]="Works offline when AI is unavailable",["Title"]="Title",["Description"]="Description",
        ["Priority"]="Priority",["Status"]="Status",["DueDate"]="Due date",["UseDueDate"]="Set due date",["LifeArea"]="Life area",["Goal"]="Goal",["Save"]="Save",["Cancel"]="Cancel",["AddTask"]="Add task",["ShowCompleted"]="Show completed",
        ["Importance"]="Importance (1-5)",["LinkedTasks"]="Linked tasks",["TargetDate"]="Target date",["UseTargetDate"]="Set target date",["AddGoal"]="Add goal",["AddHabit"]="Add habit",["Streak"]="Streak",["Consistency"]="7-day consistency",["History"]="Last 7 days",
        ["WeeklyReview"]="Weekly review",["GenerateReview"]="Generate weekly review",["CompletedTasks"]="Completed tasks",["MissedActivities"]="Missed activities",["GoalProgress"]="Goal progress",["Observations"]="Observations",["Recommendations"]="Recommendations",
        ["Language"]="Language",["Persian"]="Persian",["English"]="English",["DarkTheme"]="Dark theme",["AiConsent"]="Allow selected data to be sent to the configured AI provider",["PrivacyNote"]="Without consent, all suggestions stay local.",
        ["Edit"]="Edit",["Delete"]="Delete",["Complete"]="Complete",["Reopen"]="Reopen",["Refresh"]="Refresh",["Pending"]="Pending",["InProgress"]="In progress",["Completed"]="Completed",["Skipped"]="Skipped",
        ["None"]="None",["Result"]="Created",["Error"]="Error",["ClassTask"]="Task",["ClassGoal"]="Goal",["ClassHabit"]="Habit",["ClassNote"]="Note",["Processed"]="Processed",["Failed"]="Failed",
        ["Memory"]="Memory",["LifeGraph"]="Life Graph",["AskZistara"]="Ask Zistara",["HabitCoach"]="Habit Coach",["AiProviderCenter"]="AI Provider Center",["About"]="About",
        ["GoalStep"]="Goal step",["CoachMission"]="Coach mission",["PreferredTime"]="Preferred time",["RequiredEnergy"]="Required energy",["EstimatedMinutes"]="Estimated minutes",["MinimumSessionMinutes"]="Minimum session minutes",["CanSplit"]="Can be split",
        ["AnyTime"]="Any time",["Morning"]="Morning",["Afternoon"]="Afternoon",["Evening"]="Evening",["EnergyLow"]="Low energy",["EnergyMedium"]="Medium energy",["EnergyHigh"]="High energy",
        ["Provider"]="Provider",["DisplayName"]="Display name",["BaseUrl"]="Base URL",["Model"]="Model",["ApiKey"]="API key",["Enabled"]="Enabled",["TestConnection"]="Test connection",["RemoveApiKey"]="Remove key",
        ["ByokDescription"]="Use your own provider key. The key stays in this device's secure storage and is not written to SQLite or Git.",["SecureStorageNotice"]="Secrets are stored with .NET MAUI SecureStorage. On another device, enter the key again.",
        ["AiSettingsSaved"]="AI settings saved.",["ConnectionSuccessful"]="Connection successful",["ConnectionFailed"]="Connection failed",["ApiKeyRemoved"]="API key removed.",["LocalModeReady"]="Local mode is ready.",["TestConnectionHint"]="Save and test the provider before using AI features.",
        ["MemoryTitle"]="Memory title",["MemoryOriginalText"]="What exactly happened or what did you state?",["MemorySummary"]="Short summary",["MemoryKind"]="Memory type",["MemoryScope"]="Memory scope",["Sensitivity"]="Sensitivity",["SaveMemory"]="Save confirmed memory",["MemoryInbox"]="Memory inbox",["MemoryTrustNote"]="Explicit facts are stored as facts. AI inferences require confirmation.",
        ["OccurredDate"]="The event occurred on another date",["Expires"]="This memory expires",["RelatedMemory"]="Related memory",["Relation"]="Relationship",["Confirm"]="Confirm",
        ["MemoryKindMemory"]="Memory",["Preference"]="Preference",["Constraint"]="Constraint",["Decision"]="Decision",["Event"]="Event",["Person"]="Person",["Place"]="Place",["Skill"]="Skill",["Topic"]="Topic",
        ["Temporary"]="Temporary",["Working"]="Working",["LongTerm"]="Long-term",["Normal"]="Normal",["Private"]="Private",["Sensitive"]="Sensitive",
        ["RelatedTo"]="Related to",["Supports"]="Supports",["Blocks"]="Blocks",["CausedBy"]="Caused by",["PartOf"]="Part of",["PreferredFor"]="Preferred for",["OccurredAt"]="Occurred at",
        ["ExplicitFact"]="Explicit fact",["ImportedFact"]="Imported fact",["ObservedPattern"]="Observed pattern",["Inference"]="Unconfirmed inference",["ConfirmedInference"]="Confirmed inference",
        ["GraphHint"]="Pinch to zoom and drag to move. Orange borders mark unconfirmed inferences.",["AskAnything"]="Describe a goal, memory, problem, or ask about today's plan...",["Send"]="Send",["Clear"]="Clear",["GeneratedBy"]="Generated by",["GeneratedLocally"]="Generated locally",
        ["MemoryProposal"]="Memory proposal",["MemoryProposalNotice"]="This draft is not saved until you confirm it.",["ConfirmAndSaveMemory"]="Confirm and save",["Reject"]="Reject",["MemorySavedAfterConfirmation"]="The memory was saved after your confirmation.",
        ["ChooseHabit"]="Choose a habit",["MinimumVersion"]="Smallest useful version of this habit",["DailyMinuteBudget"]="Daily minute budget",["StartCoaching"]="Start coaching",["StartHabitCoach"]="Start a habit coach",["HabitCoachIntro"]="The coach creates one realistic daily mission, tracks recovery, and rewards real action.",
        ["ReflectionOptional"]="Optional reflection: what helped or blocked you?",["Level"]="Level",["MissionCompleted"]="Mission completed",["SkipToday"]="Skip today",["TodayMissions"]="Today's missions",
        ["BrandTagline"]="Your personal Life OS",["AboutDescription"]="Zistara is a local-first personal system for trustworthy memory, capacity-aware planning, and evidence-based coaching.",["CreatedBy"]="Created by",["TrustPrinciples"]="Trust principles",["TrustPrincipleFacts"]="• It does not present an unconfirmed inference as a fact.",["TrustPrincipleTime"]="• Time comes from the device and configured time zone, not from model guesses.",["TrustPrincipleOwnership"]="• Personal data and provider keys remain under the user's control.",
        ["DailyCapacity"]="Daily planning capacity (minutes)",["AiConnected"]="AI connected",["LocalFallback"]="Local fallback",["ContextStatus"]="Context",["WelcomeBack"]="Welcome back",
        ["UseDeviceTimeZone"]="Use device time zone",["TimeZone"]="Time zone",["TimeAuthorityNote"]="Current time always comes from the device clock and this selected time zone; the AI model never guesses it.",
        ["MorningCheckIn"]="Morning check-in",["MorningFocus"]="What matters most today?",["EnergyToday"]="Energy today",["SaveMorningCheckIn"]="Save morning check-in",["MorningSaved"]="Morning check-in saved",
        ["EveningCheckIn"]="Evening review",["EveningReflection"]="What was completed, changed, or blocked today?",["SaveEveningCheckIn"]="Save evening review",["EveningSaved"]="Evening review saved",["UnknownNotFailure"]="Unrecorded activity stays Unknown; it is not automatically marked as failed.",
        ["Skip"]="Skip",["Unknown"]="Unknown",["CompletedToday"]="Today: completed",["SkippedToday"]="Today: explicitly skipped",["UnknownToday"]="Today: not recorded",["NoResolvedDays"]="no answered days",["HabitStatusLegend"]="✓ completed   × explicitly skipped   · unknown (not a failure)",["SaveAsMemory"]="Save as confirmed memory",["CaptureSavedToMemory"]="Capture saved to your private memory.",
        ["Diagnostics"]="Diagnostics",["EnableDiagnostics"]="Enable diagnostic logging",["ViewDiagnostics"]="View diagnostic logs",["CopyDiagnostics"]="Copy diagnostic report",["ClearDiagnostics"]="Clear logs",["DiagnosticsPrivacyNotice"]="Logging is off by default. When enabled, Zistara records technical events without API keys, passwords, or private life content.",["DiagnosticsSummaryFormat"]="Files: {0} • Size: {1} • Last entry: {2}",["DiagnosticsCopied"]="Diagnostic report copied.",["DiagnosticsCleared"]="Diagnostic logs cleared.",
        ["AiSettingsSavedNotTested"]="AI settings saved. Connection has not been tested yet.",["ApiKeyStoredNotTested"]="API key is stored. Test the connection before using AI features.",["ApiKeyStored"]="A key is stored securely on this device.",["ApiKeyNotStored"]="No API key is stored for this provider.",["ApiKeyNotRequired"]="This provider does not require an API key.",["ApiKeyRequired"]="Enter and save an API key before testing this provider.",["ApiKeyRemoveFailed"]="The API key could not be removed from secure storage.",["ApiKeyReplacementHint"]="Enter a new key to add or replace the stored key",["ApiKeyFieldHint"]="The stored key is never shown again. Leave this field empty to keep the current key.",["FailureCode"]="Failure code",
        ["UseDailyCapacityLimit"]="Use a fixed daily planning limit",["DailyCapacityOptionalNote"]="This limit is optional and off by default. When off, Zistara does not invent or mention a daily time cap.",
        ["MemoryTitleRequired"]="Enter a memory title.",["MemoryOriginalRequired"]="Enter the original event or statement.",["MemorySaved"]="Memory saved.",["MemoryConfirmed"]="Memory confirmed.",["MemoryDeleted"]="Memory deleted.",
        ["AddMemory"]="Add a memory",["OpenLifeGraph"]="Open Life Graph",["HowMemoryWorks"]="How memory works",["SavedMemories"]="Saved memories",["NoMemoriesYet"]="No memories yet",["NoMemoriesHint"]="Add a memory here or confirm a memory proposal in Ask Zistara.",
        ["AddFirstMemory"]="Add the first memory",["HowLifeGraphWorks"]="How the graph works",["GraphCountFormat"]="Nodes / relationships: {0}",["GraphEmptyTitle"]="Your Life Graph is empty",["GraphEmptyHint"]="Save at least one memory. Select a node and create a relationship to another memory.",
        ["GraphInteractionHint"]="Drag to pan, pinch or use +/− to zoom, and select a numbered node to read its full content.",["ResetView"]="Reset",["SelectedMemory"]="Selected memory",["SelectMemoryNode"]="Select a memory node",["SelectMemoryNodeHint"]="The full title, summary, and relationships appear here instead of being crowded inside the graph." ,
        ["MemoryRelations"]="Relationships",["GraphNoRelations"]="This memory has no relationships yet.",["GraphRelationTarget"]="Target memory",["GraphRelationType"]="Relationship type",["CreateRelation"]="Create relationship",["GraphSelectRelationTarget"]="Select a source node, target memory, and relationship type.",["GraphRelationAlreadyExists"]="This relationship already exists.",["GraphRelationCreated"]="Relationship created.",["GraphRelationDeleted"]="Relationship deleted.",["AtlasDeleteRelationTitle"]="Delete relationship",["AtlasDeleteRelationConfirm"]="Delete this relationship? You can create it again later.",["GraphNodeMetadataFormat"]="Type: {0} • importance: {1}/5 • trust: {2}",
        ["ReportsReadyHint"]="Some activity data is available. Generate a review to analyze the last seven days.",["ReportsNeedActivity"]="Reports need real outcomes: complete tasks or resolve habit days as Completed or Skipped.",["NoReviewYet"]="No weekly review has been generated yet.",["ReportsUsageHint"]="Record task completion and habit outcomes, then generate the review again.",["GeneratingReview"]="Generating the weekly review…",["ReviewGenerated"]="Weekly review generated.",["ReportsHelp"]="How reports work",["HowReportsWork"]="How reports become meaningful",
        ["HelpAndGuide"]="Help & guide",["HelpIntro"]="A complete guide to menus, AI providers, memory, reports, privacy, and diagnostics.",
        ["StartConversation"]="Start a conversation",["AskZistaraEmptyHint"]="Ask about your plan, goals, habits, or record a memory. Zistara uses only the context you have provided.",
        ["LifeWheel"]="Life Wheel",["EditLifeWheel"]="Edit Life Wheel",["LifeWheelIntro"]="Create a baseline for the eight areas of your life. Zistara uses this self-assessment to suggest where attention may be useful.",
        ["LifeWheelQuestionsHint"]="For every area, rate current satisfaction, how important it is to focus on during the next three months, and the target level you want to reach by the end of that period. Importance and target are different measures. Choose at most two focus areas.",
        ["LifeWheelAssessment"]="Life Wheel assessment",["LifeWheelLegend"]="Purple shows the current level; gray shows the target level. Three-month importance is a priority weight and is not another future score.",["SaveLifeWheel"]="Save assessment",["LifeLevel"]="Overall life level",["BalanceScore"]="Balance",["NeedsAttention"]="Needs attention",
        ["CurrentSatisfaction"]="Current satisfaction",["ThreeMonthImportance"]="Importance in the next 3 months",["DesiredLevel"]="Desired level",["FocusArea"]="Focus area",
        ["LifeWheelFirstAssessmentHint"]="Complete the first assessment to create your Life Wheel.",["LifeWheelFocusLimit"]="Choose at most two focus areas.",["LifeWheelSaved"]="Life Wheel assessment saved.",
                ["PerformanceScore"]="Performance score",["TaskReliability"]="Task reliability",["HabitScore"]="Habit consistency",["GoalMomentum"]="Goal momentum",["PlanningRealism"]="Planning realism",["ReflectionRecovery"]="Review & recovery",
        ["ConfidenceHigh"]="Data confidence: high",["ConfidenceMedium"]="Data confidence: medium",["ConfidenceLow"]="Data confidence: low",["ConfidenceInsufficient"]="Data confidence: insufficient",
        ["ScoreEvidenceFormat"]="Active days: {0} • measurable events: {1}",["PerformanceScoreReady"]="Your score is calculated against fixed ideal targets, not against other users.",["PerformanceBaselineBuilding"]="A baseline is still forming. An official score appears after at least 5 active days or 10 measurable events.",
        ["PerformanceFormulaHint"]="100 means: about 85% task completion, 80% on-time work, 80% resolved habit consistency, goal progress near schedule, realistic daily plans, and regular reflection.",
        ["OpenLifeWheel"]="Open Life Wheel",["NoAssessmentYet"]="No assessment yet",["MemorySavedDirectly"]="Saved as a structured explicit memory.",["SaveMessageToMemory"]="Save to memory",
        ["LocalResponse"]="Local Zistara",["LocalFallbackQuota"]="Local response: the AI provider quota or rate limit was reached.",["LocalFallbackAccess"]="Local response: the AI provider denied access. Check the key, provider settings, or network.",["LocalFallbackNotConfigured"]="Local response: external AI is not configured or consent is disabled.",["LocalFallbackUnavailable"]="Local response: the external AI service was unavailable.",
        ["ZistaraMemory"]="Zistara Memory",["MemoryAwaitingDetail"]="Memory draft is waiting for one clarifying detail.",["MemoryNotSavedYet"]="Not saved yet; your next answer will complete the memory.",["MemorySavedAfterDetail"]="The clarified memory was saved.",["MemorySavedFromConversation"]="The summary includes the original statement and your follow-up context.",["MemorySavedWithTitle"]="Saved in memory as “{0}”.",["MemoryCaptureCancelled"]="Memory capture was cancelled.",["MemoryDetailLabel"]="Follow-up context",
        ["MemoryAskFatigueReason"]="Before saving this, what was the main reason or context for the fatigue: work pressure, lack of sleep, the commute, or something else?",["MemoryAskStressContext"]="Before saving this, what situation or trigger was connected to the stress or worry?",["MemoryAskContext"]="What extra context would make this memory useful later?",["MemoryTitleEveningFatigue"]="Evening fatigue",["MemoryTitleFatigue"]="Feeling tired",["MemoryTitleStress"]="Stress or worry",["MemoryTitleMorningFocus"]="Better focus in the morning",["MemoryTitleWorkReturn"]="Returning home from work",
        ["TaskEditor"]="Task editor",["NoTasksYet"]="No tasks yet",["TasksQuickUseHint"]="Use the checkbox to complete a task and tap its title to edit it.",
        ["DatabaseInspector"]="Local database inspector",["CopyDatabasePath"]="Copy database path",["BackupDatabase"]="Create database backup",["DatabasePathCopied"]="Database path copied.",["DatabaseBackupCreated"]="Database backup created and its path copied: {0}",
        ["PersonalAccount"]="Personal user",["CoachPublisher"]="Coach pack publisher",["OrganizationUser"]="Organization user",["UserProfile"]="User profile",["AccountType"]="Account type",["SaveProfile"]="Save profile",["ProfileSaved"]="Profile saved.",["PersonalAccountOnlyNote"]="This offline alpha currently supports one personal local profile. Cloud accounts and admin roles come in a later server phase.",
        ["AreaBusiness"]="Business",["AreaFinancial"]="Financial matters",["AreaHealth"]="Health",["AreaFamilyFriends"]="Family / friends",["AreaLoveRomance"]="Love & romance",["AreaPersonalDevelopmentSpirituality"]="Personal development / spirituality",["AreaRecreationEntertainment"]="Recreation & entertainment",["AreaLivingEnvironment"]="Living environment",
        ["AreaBusinessDescription"]="Work, career direction, business, professional skills, and satisfaction with your working life.",["AreaFinancialDescription"]="Income, expenses, savings, debt, financial security, and control over money.",["AreaHealthDescription"]="Physical health, sleep, energy, nutrition, movement, and access to care.",
        ["AreaFamilyFriendsDescription"]="Quality, closeness, support, and time in family and friendship relationships.",["AreaLoveRomanceDescription"]="Romantic relationship, intimacy, emotional connection, and satisfaction with love life.",["AreaPersonalDevelopmentSpiritualityDescription"]="Learning, self-awareness, values, meaning, spirituality, and personal growth.",
        ["AreaRecreationEntertainmentDescription"]="Fun, play, hobbies, travel, novelty, rest, and enjoyable experiences.",["AreaLivingEnvironmentDescription"]="Home, room, neighborhood, order, comfort, safety, and the spaces where you live.",["LifeAreaFixedNote"]="These eight areas are fixed across the Life Wheel, tasks, goals, habits, memory, reports, and Life Atlas so your data stays comparable.",
        ["HabitDirection"]="Habit direction",["HabitBuild"]="Build",["HabitMaintain"]="Maintain",["HabitReduce"]="Reduce",["HabitQuit"]="Quit",["DailyLimitMinutes"]="Daily limit (minutes)",["HabitSuccessToday"]="Successful today",["HabitSlipToday"]="Record slip",["HabitDirectionFormat"]="Direction: {0}",
        ["HabitBuildHint"]="Build or increase a useful behavior.",["HabitMaintainHint"]="Protect a useful behavior that already exists.",["HabitReduceHint"]="Keep the behavior under a daily limit; exceeding it is recorded as a slip.",["HabitQuitHint"]="Avoid the behavior; an occurrence is recorded as a slip.",
        ["DailyReport"]="Daily",["WeeklyReport"]="Weekly",["MonthlyReport"]="Monthly",["DailySuggestions"]="Today's suggestions",["ReportPeriodSummary"]="Period summary",["ReportRangeFormat"]="{0} to {1}",
        ["DailySuggestionRest"]="Keep tonight light: recent context indicates lower energy.",["DailySuggestionPriority"]="Finish one important open task before adding more work.",["DailySuggestionHabit"]="Protect one small habit action today.",["DailySuggestionWheel"]="Give one small action to the life area that currently needs the most attention.",["DailySuggestionNoData"]="Record one real outcome today so tomorrow's suggestion can use evidence.",
        ["LifeAtlas"]="Life Atlas",["LifeAtlasHint"]="A practical map of what Zistara knows: your timeline, fixed life areas, direct relationships, and evidence-based insights.",["AtlasView"]="Atlas view",["AtlasTimeline"]="Timeline",["AtlasAreas"]="Life areas",["AtlasConnections"]="Connections",["AtlasInsights"]="Insights",["AtlasSearch"]="Search memories and entities...",["AtlasSearchPlaceholder"]="Search memories, people, activities, goals, and areas...",["AtlasToday"]="Today",["AtlasYesterday"]="Yesterday",["AtlasThisWeek"]="This week",["AtlasOlder"]="Earlier",["AtlasNoItems"]="No items match this view.",["AtlasTimelineEmpty"]="No timeline items",["AtlasTimelineEmptyHint"]="Memories, tasks, goals, habits, and explicit conversation facts will appear here.",["OpenInGraph"]="Open connections",["ExploreArea"]="Explore area",["FitGraph"]="Fit view",["AtlasGraphSelectHint"]="Tap a node to reveal its title. Double-tap or press and hold for full details and relationships.",["AtlasInteractionHint"]="Tap: title • Double-tap or hold: details",["AtlasRecordedAt"]="Recorded",["AtlasOriginalText"]="Source / reason",["AtlasCountFormat"]="{0} atlas items • {1} relationships",
        ["AtlasAreaCountFormat"]="{0} items",["AtlasMap"]="Atlas map",["AtlasOpenDetailsHint"]="Double-click or press and hold for full details",["AtlasInteractionHintV2"]="Hover: preview • Click: select • Double-click or hold: details",["AtlasNodeDetails"]="Node details",["AtlasStartRelation"]="Connect this node",["AtlasCreateRelationTitle"]="Create a relationship",["AtlasRelationSelectTarget"]="Select another node on the atlas as the destination.",["AtlasRelationChooseDifferentTarget"]="Choose a node other than the source node.",["AtlasRelationTargetSelected"]="Destination selected: {0}. Now choose the relationship type.",["AtlasRelationTargetFormat"]="Destination: {0}",["AtlasSelectNode"]="Select a card to see its facts and direct relationships.",["AtlasInsightEvidence"]="Based on {0} confirmed items",["AtlasNoInsights"]="More confirmed memories and outcomes are needed before an evidence-based insight can be shown.",["AtlasFocusedGraphHint"]="The selected item stays in focus. Only its direct relationships are emphasized; use the wheel to zoom and drag the canvas to pan.",
        ["Organization"]="Organization",["Activity"]="Activity",["Game"]="Game",["Emotion"]="Emotion",["Routine"]="Routine",["Role"]="Role",["WorksAt"]="Works at",["HasRole"]="Has role",["ColleagueOf"]="Colleague of",["Plays"]="Plays",["Includes"]="Includes",["Causes"]="Causes",["BelongsToArea"]="Belongs to life area",["PartOfRoutine"]="Part of routine",["Prefers"]="Prefers",["Affects"]="Affects",["Knows"]="Knows",["ParticipatedIn"]="Participated in",["HasHabit"]="Has habit",["Pursues"]="Pursues",["Plans"]="Plans",["LivesIn"]="Lives in",
        ["Today"]="Today",["FreeAiBetaStatus"]="Zistara Free AI — Beta",["UseMyOwnApi"]="Use My Own API",["CaptureDeleted"]="Capture deleted.",["AllCapturesCleared"]="All captures were cleared.",["ClearAllCaptures"]="Clear captures",["ClearAllCapturesConfirm"]="Remove all items from My Captures? Converted tasks and habits will not be deleted.",["DeleteCapture"]="Delete capture",["DeleteCaptureConfirm"]="Remove this item from My Captures? Converted tasks and habits will not be deleted.",["ChatCaptureReceiptTitle"]="Zistara understood this as",["ChatCaptureNotApplied"]="No reliable program change was applied from this message.",
        ["PersonalAiConnection"]="Personal AI connection",
        ["FreeAiSelected"]="Zistara Free AI is selected. Activate it once to use cloud AI, or continue with local fallback.",
        ["FreeAiTitle"]="Zistara Free AI",
        ["FreeAiDescription"]="Zistara Free AI — Beta uses a free cloud model without an API key. Availability can change; Zistara remains usable without AI.",
        ["FreeAiActive"]="Zistara Free AI is active.",
        ["FreeAiActivationReady"]="Free AI is ready for optional activation.",
        ["FreeAiLoading"]="Preparing free AI...",
        ["FreeAiPrivacyNotice"]="Only the text needed for the requested AI action is sent after your activation. Core data remains local.",
        ["AiAccessModes"]="AI access",
        ["AiAccessModesDescription"]="Use free Zistara AI, connect your own provider, or stay with local rules. Zistara Pro AI is reserved for a future release.",
        ["PersonalAiOptional"]="Optional. Your personal API key stays in SecureStorage on this device and is never required at startup.",
        ["ReturnToFreeAi"]="Return to Zistara Free AI",
        ["QuickCaptureRequired"]="Write or speak something first.",
        ["QuickCaptureSaved"]="Saved. You can continue immediately.",
        ["QuickCaptureSavedAiUnavailable"]="Saved. AI suggestion is unavailable right now; nothing was lost.",
        ["QuickCaptureSavedWithSuggestion"]="Saved. Zistara has a suggestion below.",
        ["VoiceUnavailable"]="Voice capture is not available on this device.",
        ["VoiceListening"]="Listening...",
        ["VoiceNothingRecognized"]="No speech was recognized. You can type instead.",
        ["VoiceReadyToSave"]="Speech converted to text. Review it and save.",
        ["SuggestionAccepted"]="Suggestion accepted.",
        ["SuggestionChangedAndAccepted"]="Type changed and suggestion accepted.",
        ["SuggestionIgnored"]="Suggestion ignored; the original capture remains saved.",
        ["PrioritiesSuggestedByAi"]="Zistara suggested today's priorities. You can still change them.",
        ["PrioritiesSuggestedLocally"]="Today's priorities were selected locally.",
        ["FreeAiTodayStatus"]="Zistara Free AI - {0} quick-capture suggestions remaining today",
        ["WelcomeBackGentleTitle"]="Welcome back",
        ["WelcomeBackGentleMessage"]="You do not need to catch up on everything. Let us rebuild only today.",
        ["ImportantToday"]="Important today",
        ["KeepForLater"]="Keep for later",
        ["NoLongerNeeded"]="No longer needed",
        ["BuildOnlyToday"]="Continue with today",
        ["ImportantTasksToday"]="Important today",
        ["ImportantTasksTodayHint"]="Keep only one to three tasks in view.",
        ["TodayIsOpen"]="Today is open",
        ["TodayIsOpenHint"]="Capture what is on your mind, or let Zistara help choose a small next step.",
        ["HelpChooseToday"]="Help me choose today's priorities",
        ["ZistaraSuggestion"]="Zistara suggestion",
        ["DoneForToday"]="Done",
        ["TomorrowList"]="Tomorrow",
        ["LaterList"]="Later & no date",
        ["DoneTodayList"]="Done today",
        ["QuickAddPlaceholder"]="Add a task...",
        ["AddForToday"]="Add for today",
        ["AddForTomorrow"]="Add for tomorrow",
        ["SetTimeToggle"]="⏰ Time",
        ["MoveToToday"]="Today",
        ["MoveToTomorrowShort"]="Tomorrow",
        ["TodayProgressFormat"]="{0} of {1} done",
        ["AllTasks"]="All tasks",
        ["UseStartTime"]="Set a start time",
        ["QuickAddTitleRequired"]="Write the task first.",
        ["TaskTimeAbbrev"]="Time",
        ["TellAnythingOnMind"]="Tell me anything on your mind",
        ["QuickCaptureNoFields"]="No category, date, tag, or life area is required now.",
        ["QuickCapturePrompt"]="Write a thought, task, goal, memory, or concern...",
        ["SaveThoughtNow"]="Save now",
        ["SpeakThought"]="Speak",
        ["ZistaraThinksThisIs"]="Zistara thinks this is",
        ["AcceptSuggestion"]="Accept",
        ["ChangeSuggestion"]="Change type",
        ["IgnoreSuggestion"]="Ignore",
        ["ChooseSuggestionType"]="Choose the right type",
        ["YourGrowthTree"]="Your growth tree",
        ["TreeNeverPunishes"]="The tree rests when you are away; it never dries out or punishes you.",
        ["TreeFirstStep"]="One meaningful step will water the tree.",
        ["TreeGrowthFormat"]="{0} meaningful steps have grown this tree.",
        ["OtherSections"]="Other sections",
        ["ClassMemory"]="Memory",
        ["ClassConcern"]="Concern",
        ["CarriedFromBefore"]="Carried from before",
        ["DueToday"]="Due today",
        ["PriorityCritical"]="Critical",
        ["PriorityHigh"]="High",
        ["PriorityMedium"]="Medium",
        ["PriorityLow"]="Low",
        ["GrowthFeedbackSettings"]="Gentle tree feedback",
        ["GrowthHaptics"]="Optional vibration after an important task",
        ["GrowthSound"]="Optional short sound after an important task",
        ["GrowthFeedbackGentleNote"]="These effects celebrate a real action. Absence never removes progress.",
        ["ReminderSettings"]="Reminders",["TaskReminders"]="Remind me at the start time of a task",
        ["ReminderSettingsNote"]="A task reminds you only when you gave it a start time. On Windows the reminder appears while Zistara is open.",
        ["NewTask"]="New task",["MoreOptions"]="More options",["FewerOptions"]="Fewer options",["HabitNameHint"]="Habit name, for example: 10 minute walk",["HabitsEmptyHint"]="Write your first habit in the box above.",["MoreAiTitle"]="AI",
        ["GoalNameHint"]="Goal name, for example: learn English",["GoalsEmptyHint"]="Write your first goal in the box above.",["HideForm"]="Close",
        ["SettingsGroupLook"]="Look and language",["SettingsGroupDay"]="Your day",["SettingsGroupAi"]="AI",["SettingsGroupOther"]="Other",
        ["ApplyLanguage"]="Apply language",
        ["BackButton"]="Back",
        ["UntimedTasks"]="No set time",["DayTimeline"]="Your day",["DayTimelineHint"]="Tap an hour to add a task at that time.",
        ["AddShort"]="Add",
        ["TabMore"]="More",["AddTaskHint"]="Write a new task",["AddToToday"]="Add to today",["SetTime"]="Set time",["RemoveTime"]="No time",
        ["TodayEmptyTitle"]="Nothing planned for today yet",["TodayEmptyHint"]="Write your first task in the box below.",
        ["TodayHabitsTitle"]="Today's habits",["TellZistaraTitle"]="Tell Zistara",
        ["TellZistaraHint"]="Write what you did or what you need to do. Zistara ticks existing tasks and adds the new ones.",
        ["TellZistaraPrompt"]="For example: I called the doctor, and tomorrow at 5 I have the gym",["SaveCapture"]="Send to Zistara",
        ["MoreTitle"]="More",["MoreGroupPlan"]="Plan",["MoreGroupMemory"]="Memory",["MoreGroupApp"]="Settings",
        ["MoreGoalsDesc"]="Bigger things you are working toward",["MoreWheelDesc"]="Rate the eight areas of your life",
        ["MoreReportsDesc"]="Daily and weekly review",["MoreCoachDesc"]="One small daily mission for a habit",
        ["MoreCapturesDesc"]="Everything you told Zistara",["MoreMemoryDesc"]="What Zistara knows about you",
        ["MoreAtlasDesc"]="Your life as a map",["MoreSettingsDesc"]="Language, theme, reminders, time zone",
        ["MoreAiDesc"]="Free AI or your own API key",["MoreHelpDesc"]="How each part works",
        ["ReminderBodyFormat"]="It is {0}, the time you set for this.",["ReminderDone"]="Done",["ReminderSnooze"]="In 15 min",["ReminderTomorrow"]="Tomorrow",
        ["ActivateFreeAi"]="Activate free AI",
        ["SimpleTodaySummary"]="A calm summary of today",
        ["SimpleTodaySummaryHint"]="Built from your recorded tasks, habits, goals, and check-in without inventing details.",
        ["BuildTodaySummary"]="Summarize today",
        ["Suggested"]="Suggested",
        ["Ignored"]="Ignored",
        ["Concern"]="Concern",
        ["GraphCapturedFormat"]="Life Atlas updated: {0} nodes and {1} relationships added from this conversation.",
        ["Zistara"]="Zistara",
        ["MyCaptures"]="My Captures",
        ["MyCapturesHint"]="Everything you say is kept here, together with exactly what Zistara changed and where it went.",
        ["SavedInMyCaptures"]="Saved in My Captures. Zistara is understanding it now...",
        ["CaptureAnalyzedAndApplied"]="Understood and applied. Review the receipt below.",
        ["QuickCaptureSimpleTitle"]="Tell Zistara what happened",
        ["QuickCaptureSimpleHint"]="Write naturally. Zistara can complete existing tasks, record obstacles, keep unfinished work open, and avoid duplicates.",
        ["WhatZistaraUnderstood"]="What Zistara understood",
        ["MoveToTomorrow"]="Move to tomorrow",
        ["UndoCaptureChanges"]="Undo these changes",
        ["OpenMyCaptures"]="Open My Captures",
        ["TalkToZistara"]="Talk to Zistara",
        ["SaveAndUnderstand"]="Save and understand",
        ["NoCapturesYet"]="No captures yet",
        ["NoCapturesYetHint"]="Write naturally from Today or this page. Your original text and the resulting changes will remain visible here.",
        ["CaptureWaitingForAnalysis"]="Saved and waiting for analysis.",
        ["CaptureAnalysisUnavailable"]="Saved, but AI analysis was unavailable.",
        ["CaptureKeptOnly"]="Kept in My Captures without changing the program.",
        ["FreeAiNoInternalLimitStatus"]="Zistara Free AI • no daily limit imposed by Zistara",
        ["Blocked"]="Blocked",
        ["Deferred"]="Deferred",
        ["Canceled"]="Canceled",
        ["MyWorld"]="My World",
        ["MyWorldHint"]="Your plans, routines, memories, life map, and settings live here without crowding Today.",
        ["LifeAndMemory"]="Life and memory",
        ["LifeAndMemoryHint"]="Explore the Atlas, life areas, and confirmed memories.",
        ["PlansAndRoutines"]="Plans and routines",
        ["PlansAndRoutinesHint"]="Manage detailed tasks, goals, habits, and coaching only when you need them.",
        ["InsightsAndSettings"]="Insights and settings",
        ["InsightsAndSettingsHint"]="Reports, AI connection, preferences, and diagnostics."
    };
    private static readonly IReadOnlyDictionary<string,string> Fa=new Dictionary<string,string>
    {
        ["AppTitle"]="زیستارا",["AppSubtitle"]="حافظه، برنامه و رشد شخصی تو",["PhaseOneLabel"]="آلفا ۱ • زمینه و مربی",
        ["Dashboard"]="داشبورد",["BrainDump"]="تخلیه ذهن",["Tasks"]="کارها",["Goals"]="اهداف",["Habits"]="عادت‌ها",["Reports"]="گزارش‌ها",["Settings"]="تنظیمات",
        ["TodayPlan"]="برنامه امروز",["TopPriority"]="اولویت اصلی",["RecommendedTask"]="کار پیشنهادی",["SuggestedHabit"]="عادت پیشنهادی",["RecentEntries"]="ورودی‌های اخیر",["Classification"]="دسته‌بندی",["GeneratePlan"]="ساخت برنامه",["LifeBalance"]="تعادل زندگی",["TodayHabits"]="عادت‌های امروز",["ActiveGoals"]="اهداف فعال",["NoData"]="هنوز داده‌ای وجود ندارد",["QuickStart"]="شروع سریع",["QuickStartHint"]="برای فعال شدن داشبورد، اولین فکر، کار، هدف یا عادت خود را ثبت کنید.",
        ["CaptureThought"]="ثبت یک فکر",["OpenTasks"]="رفتن به کارها",["OpenGoals"]="رفتن به اهداف",["OpenHabits"]="رفتن به عادت‌ها",
        ["PlanNotGenerated"]="حداقل یک کار، هدف یا عادت ثبت کنید و سپس برنامه امروز را بسازید.",["AddDataBeforePlan"]="هنوز چیزی برای برنامه‌ریزی وجود ندارد؛ ابتدا یک کار، هدف یا عادت اضافه کنید.",
        ["NoPlanItems"]="هنوز آیتمی برای برنامه وجود ندارد",["NoHabitsYet"]="هنوز عادتی ثبت نشده است.",["NoGoalsYet"]="هنوز هدف فعالی ثبت نشده است.",["BalanceNeedsData"]="برای محاسبه امتیاز، در یکی از حوزه‌های زندگی فعالیت ثبت کنید.",
        ["CaptureHint"]="هر چیزی در ذهن دارید بنویسید...",["Organize"]="دسته‌بندی و ثبت",["LocalMode"]="در نبود هوش مصنوعی، آفلاین کار می‌کند",["Title"]="عنوان",["Description"]="توضیحات",
        ["Priority"]="اولویت",["Status"]="وضعیت",["DueDate"]="موعد انجام",["UseDueDate"]="روز مشخص دارد",["LifeArea"]="حوزه زندگی",["Goal"]="هدف مرتبط",["Save"]="ذخیره",["Cancel"]="انصراف",["AddTask"]="افزودن کار",["ShowCompleted"]="نمایش تکمیل‌شده‌ها",
        ["Importance"]="اهمیت (۱ تا ۵)",["LinkedTasks"]="کارهای مرتبط",["TargetDate"]="تاریخ هدف",["UseTargetDate"]="تعیین تاریخ هدف",["AddGoal"]="افزودن هدف",["AddHabit"]="افزودن عادت",["Streak"]="تداوم",["Consistency"]="پیوستگی ۷ روزه",["History"]="۷ روز اخیر",
        ["WeeklyReview"]="مرور هفتگی",["GenerateReview"]="ساخت مرور هفتگی",["CompletedTasks"]="کارهای تکمیل‌شده",["MissedActivities"]="فعالیت‌های ازدست‌رفته",["GoalProgress"]="پیشرفت اهداف",["Observations"]="مشاهدات",["Recommendations"]="پیشنهادها",
        ["Language"]="زبان",["Persian"]="فارسی",["English"]="انگلیسی",["DarkTheme"]="حالت تاریک",["AiConsent"]="اجازه ارسال داده‌های انتخاب‌شده به سرویس هوش مصنوعی",["PrivacyNote"]="بدون این اجازه، تمام پیشنهادها به‌صورت محلی تولید می‌شوند.",
        ["Edit"]="ویرایش",["Delete"]="حذف",["Complete"]="تکمیل",["Reopen"]="بازگشایی",["Refresh"]="بروزرسانی",["Pending"]="در انتظار",["InProgress"]="در حال انجام",["Completed"]="تکمیل‌شده",["Skipped"]="انجام نشد",
        ["None"]="بدون حوزه",["Result"]="ایجاد شد",["Error"]="خطا",["ClassTask"]="کار",["ClassGoal"]="هدف",["ClassHabit"]="عادت",["ClassNote"]="یادداشت",["Processed"]="پردازش‌شده",["Failed"]="ناموفق",
        ["Memory"]="حافظه",["LifeGraph"]="نقشه زندگی",["AskZistara"]="گفت‌وگو با زیستارا",["HabitCoach"]="مربی عادت",["AiProviderCenter"]="مرکز ارائه‌دهندگان هوش",["About"]="درباره",
        ["GoalStep"]="گام هدف",["CoachMission"]="مأموریت مربی",["PreferredTime"]="زمان ترجیحی",["RequiredEnergy"]="انرژی موردنیاز",["EstimatedMinutes"]="مدت تقریبی به دقیقه",["MinimumSessionMinutes"]="حداقل زمان هر جلسه",["CanSplit"]="قابل تقسیم است",
        ["AnyTime"]="هر زمان",["Morning"]="صبح",["Afternoon"]="بعدازظهر",["Evening"]="شب",["EnergyLow"]="انرژی کم",["EnergyMedium"]="انرژی متوسط",["EnergyHigh"]="انرژی زیاد",
        ["Provider"]="ارائه‌دهنده",["DisplayName"]="نام نمایشی",["BaseUrl"]="آدرس پایه",["Model"]="مدل",["ApiKey"]="کلید API",["Enabled"]="فعال",["TestConnection"]="آزمایش اتصال",["RemoveApiKey"]="حذف کلید",
        ["ByokDescription"]="کلید سرویس هوش خودت را وارد کن. کلید فقط در Secure Storage همین دستگاه می‌ماند و داخل SQLite یا Git نوشته نمی‌شود.",["SecureStorageNotice"]="رمزها با SecureStorage دات‌نت MAUI نگهداری می‌شوند و در دستگاه دیگر باید دوباره وارد شوند.",
        ["AiSettingsSaved"]="تنظیمات هوش ذخیره شد.",["ConnectionSuccessful"]="اتصال موفق بود",["ConnectionFailed"]="اتصال ناموفق بود",["ApiKeyRemoved"]="کلید API حذف شد.",["LocalModeReady"]="حالت محلی آماده است.",["TestConnectionHint"]="قبل از استفاده، تنظیمات را ذخیره و اتصال را آزمایش کن.",
        ["MemoryTitle"]="عنوان حافظه",["MemoryOriginalText"]="دقیقاً چه اتفاقی افتاد یا چه چیزی گفتی؟",["MemorySummary"]="خلاصه کوتاه",["MemoryKind"]="نوع حافظه",["MemoryScope"]="دامنه حافظه",["Sensitivity"]="حساسیت",["SaveMemory"]="ذخیره حافظه تأییدشده",["MemoryInbox"]="صندوق حافظه",["MemoryTrustNote"]="واقعیت صریح به‌عنوان واقعیت ذخیره می‌شود؛ استنتاج هوش به تأیید نیاز دارد.",
        ["OccurredDate"]="اتفاق در تاریخ دیگری رخ داده",["Expires"]="این حافظه منقضی می‌شود",["RelatedMemory"]="حافظه مرتبط",["Relation"]="نوع ارتباط",["Confirm"]="تأیید",
        ["MemoryKindMemory"]="خاطره",["Preference"]="ترجیح",["Constraint"]="محدودیت",["Decision"]="تصمیم",["Event"]="رویداد",["Person"]="شخص",["Place"]="مکان",["Skill"]="مهارت",["Topic"]="موضوع",
        ["Temporary"]="موقت",["Working"]="کاری",["LongTerm"]="بلندمدت",["Normal"]="عادی",["Private"]="خصوصی",["Sensitive"]="حساس",
        ["RelatedTo"]="مرتبط با",["Supports"]="حمایت می‌کند",["Blocks"]="مانع می‌شود",["CausedBy"]="ناشی از",["PartOf"]="بخشی از",["PreferredFor"]="ترجیح برای",["OccurredAt"]="رخ‌داده در",
        ["ExplicitFact"]="واقعیت صریح",["ImportedFact"]="واقعیت واردشده",["ObservedPattern"]="الگوی مشاهده‌شده",["Inference"]="حدس تأییدنشده",["ConfirmedInference"]="استنتاج تأییدشده",
        ["GraphHint"]="برای بزرگ‌نمایی دو انگشت و برای جابه‌جایی درگ کن. کادر نارنجی یعنی حدس تأییدنشده.",["AskAnything"]="هدفت، خاطره، مشکل یا سؤال درباره برنامه امروز را بنویس...",["Send"]="ارسال",["Clear"]="پاک‌کردن",["GeneratedBy"]="تولیدشده توسط",["GeneratedLocally"]="تولیدشده در حالت محلی",
        ["MemoryProposal"]="پیشنهاد حافظه",["MemoryProposalNotice"]="این پیش‌نویس تا قبل از تأیید تو ذخیره نمی‌شود.",["ConfirmAndSaveMemory"]="تأیید و ذخیره",["Reject"]="رد",["MemorySavedAfterConfirmation"]="حافظه بعد از تأیید تو ذخیره شد.",
        ["ChooseHabit"]="یک عادت انتخاب کن",["MinimumVersion"]="کوچک‌ترین نسخه مفید این عادت",["DailyMinuteBudget"]="بودجه زمانی روزانه",["StartCoaching"]="شروع مربیگری",["StartHabitCoach"]="راه‌اندازی مربی عادت",["HabitCoachIntro"]="مربی یک مأموریت روزانه واقع‌بینانه می‌سازد، بازگشت بعد از وقفه را ثبت می‌کند و به عمل واقعی امتیاز می‌دهد.",
        ["ReflectionOptional"]="بازتاب اختیاری: چه چیزی کمک کرد یا مانع شد؟",["Level"]="سطح",["MissionCompleted"]="مأموریت انجام شد",["SkipToday"]="امروز انجام نشد",["TodayMissions"]="مأموریت‌های امروز",
        ["BrandTagline"]="سیستم‌عامل شخصی زندگی تو",["AboutDescription"]="زیستارا یک سیستم آفلاین‌محور برای حافظه قابل‌اعتماد، برنامه‌ریزی متناسب با ظرفیت و مربیگری مبتنی بر شواهد است.",["CreatedBy"]="ساخته‌شده توسط",["TrustPrinciples"]="اصول اعتماد",["TrustPrincipleFacts"]="• حدس تأییدنشده را به‌عنوان واقعیت بیان نمی‌کند.",["TrustPrincipleTime"]="• زمان از دستگاه و منطقه زمانی می‌آید، نه از حدس مدل.",["TrustPrincipleOwnership"]="• داده شخصی و کلیدهای هوش تحت کنترل کاربر می‌مانند.",
        ["DailyCapacity"]="ظرفیت برنامه‌ریزی روزانه به دقیقه",["AiConnected"]="هوش متصل است",["LocalFallback"]="حالت محلی",["ContextStatus"]="زمینه زمانی",["WelcomeBack"]="خوش برگشتی",
        ["UseDeviceTimeZone"]="استفاده از منطقه زمانی دستگاه",["TimeZone"]="منطقه زمانی",["TimeAuthorityNote"]="زمان جاری همیشه از ساعت دستگاه و منطقه زمانی انتخاب‌شده می‌آید؛ مدل هوش آن را حدس نمی‌زند.",
        ["MorningCheckIn"]="بررسی صبح",["MorningFocus"]="مهم‌ترین موضوع امروز چیست؟",["EnergyToday"]="انرژی امروز",["SaveMorningCheckIn"]="ذخیره بررسی صبح",["MorningSaved"]="بررسی صبح ذخیره شد",
        ["EveningCheckIn"]="مرور شب",["EveningReflection"]="امروز چه چیزی انجام شد، تغییر کرد یا مانع شد؟",["SaveEveningCheckIn"]="ذخیره مرور شب",["EveningSaved"]="مرور شب ذخیره شد",["UnknownNotFailure"]="فعالیت ثبت‌نشده در وضعیت نامشخص می‌ماند و خودکار شکست محسوب نمی‌شود.",
        ["Skip"]="انجام نشد",["Unknown"]="نامشخص",["CompletedToday"]="امروز: انجام شد",["SkippedToday"]="امروز: صریحاً انجام نشد",["UnknownToday"]="امروز: ثبت نشده",["NoResolvedDays"]="روز پاسخ‌داده‌شده‌ای نیست",["HabitStatusLegend"]="✓ انجام شد   × صریحاً انجام نشد   · نامشخص (شکست نیست)",["SaveAsMemory"]="ذخیره به‌عنوان حافظه تأییدشده",["CaptureSavedToMemory"]="این ورودی در حافظه خصوصی تو ذخیره شد.",
        ["Diagnostics"]="عیب‌یابی و لاگ‌ها",["EnableDiagnostics"]="فعال‌کردن لاگ تشخیصی",["ViewDiagnostics"]="مشاهده لاگ‌های تشخیصی",["CopyDiagnostics"]="کپی گزارش عیب‌یابی",["ClearDiagnostics"]="پاک‌کردن لاگ‌ها",["DiagnosticsPrivacyNotice"]="لاگ به‌صورت پیش‌فرض خاموش است. بعد از فعال‌سازی فقط رویدادهای فنی ثبت می‌شوند و کلید API، رمز عبور یا محتوای خصوصی زندگی داخل لاگ نوشته نمی‌شود.",["DiagnosticsSummaryFormat"]="تعداد فایل: {0} • حجم: {1} • آخرین رویداد: {2}",["DiagnosticsCopied"]="گزارش عیب‌یابی کپی شد.",["DiagnosticsCleared"]="لاگ‌های تشخیصی پاک شدند.",
        ["AiSettingsSavedNotTested"]="تنظیمات هوش ذخیره شد؛ اتصال هنوز آزمایش نشده است.",["ApiKeyStoredNotTested"]="کلید API ذخیره شده است؛ قبل از استفاده اتصال را آزمایش کن.",["ApiKeyStored"]="یک کلید به‌صورت امن روی این دستگاه ذخیره شده است.",["ApiKeyNotStored"]="برای این ارائه‌دهنده کلیدی ذخیره نشده است.",["ApiKeyNotRequired"]="این ارائه‌دهنده به کلید API نیاز ندارد.",["ApiKeyRequired"]="قبل از آزمایش اتصال، کلید API را وارد و ذخیره کن.",["ApiKeyRemoveFailed"]="کلید API از Secure Storage حذف نشد.",["ApiKeyReplacementHint"]="برای افزودن یا جایگزینی، کلید جدید را وارد کن",["ApiKeyFieldHint"]="کلید ذخیره‌شده دوباره نمایش داده نمی‌شود. برای حفظ کلید فعلی این فیلد را خالی بگذار.",["FailureCode"]="کد خطا",
        ["UseDailyCapacityLimit"]="فعال‌کردن سقف ثابت برای برنامه روزانه",["DailyCapacityOptionalNote"]="این سقف اختیاری و به‌صورت پیش‌فرض خاموش است. وقتی خاموش باشد، زیستارا محدودیت زمانی ساختگی بیان نمی‌کند.",
        ["MemoryTitleRequired"]="عنوان حافظه را وارد کن.",["MemoryOriginalRequired"]="متن اصلی اتفاق یا گفته را وارد کن.",["MemorySaved"]="حافظه ذخیره شد.",["MemoryConfirmed"]="حافظه تأیید شد.",["MemoryDeleted"]="حافظه حذف شد.",
        ["AddMemory"]="افزودن حافظه",["OpenLifeGraph"]="بازکردن نقشه زندگی",["HowMemoryWorks"]="حافظه چطور کار می‌کند؟",["SavedMemories"]="حافظه‌های ذخیره‌شده",["NoMemoriesYet"]="هنوز حافظه‌ای ثبت نشده",["NoMemoriesHint"]="از همین صفحه یک حافظه بساز یا پیشنهاد حافظه در گفت‌وگو با زیستارا را تأیید کن.",
        ["AddFirstMemory"]="ثبت اولین حافظه",["HowLifeGraphWorks"]="نقشه زندگی چطور کار می‌کند؟",["GraphCountFormat"]="گره / ارتباط: {0}",["GraphEmptyTitle"]="نقشه زندگی هنوز خالی است",["GraphEmptyHint"]="حداقل یک حافظه ذخیره کن. سپس یک گره را انتخاب کن و برای آن با حافظه دیگری رابطه بساز.",
        ["GraphInteractionHint"]="برای جابه‌جایی بکش، برای زوم از حرکت دو انگشت یا دکمه‌های + و − استفاده کن و برای دیدن متن کامل روی گره شماره‌دار بزن.",["ResetView"]="بازنشانی",["SelectedMemory"]="حافظه انتخاب‌شده",["SelectMemoryNode"]="یک گره حافظه را انتخاب کن",["SelectMemoryNodeHint"]="عنوان کامل، خلاصه و رابطه‌ها اینجا نمایش داده می‌شوند تا متن‌ها داخل نمودار روی هم نیفتند.",
        ["MemoryRelations"]="رابطه‌ها",["GraphNoRelations"]="این حافظه هنوز رابطه‌ای ندارد.",["GraphRelationTarget"]="حافظه مقصد",["GraphRelationType"]="نوع رابطه",["CreateRelation"]="ایجاد رابطه",["GraphSelectRelationTarget"]="گره مبدأ، حافظه مقصد و نوع رابطه را انتخاب کن.",["GraphRelationAlreadyExists"]="این رابطه از قبل وجود دارد.",["GraphRelationCreated"]="رابطه ایجاد شد.",["GraphRelationDeleted"]="ارتباط حذف شد.",["AtlasDeleteRelationTitle"]="حذف ارتباط",["AtlasDeleteRelationConfirm"]="این ارتباط حذف شود؟ بعداً می‌توانی دوباره آن را ایجاد کنی.",["GraphNodeMetadataFormat"]="نوع: {0} • اهمیت: {1} از ۵ • وضعیت اعتماد: {2}",
        ["ReportsReadyHint"]="مقداری داده عملکرد وجود دارد. برای تحلیل هفت روز اخیر مرور هفتگی را بساز.",["ReportsNeedActivity"]="گزارش به نتیجه واقعی نیاز دارد: کارها را تکمیل کن یا وضعیت روزهای عادت را انجام‌شده/انجام‌نشده ثبت کن.",["NoReviewYet"]="هنوز مرور هفتگی ساخته نشده است.",["ReportsUsageHint"]="نتیجه کارها و عادت‌ها را ثبت کن و دوباره مرور هفتگی را بساز.",["GeneratingReview"]="در حال ساخت مرور هفتگی…",["ReviewGenerated"]="مرور هفتگی ساخته شد.",["ReportsHelp"]="راهنمای گزارش‌ها",["HowReportsWork"]="گزارش‌ها چطور معنا پیدا می‌کنند؟",
        ["HelpAndGuide"]="آموزش و راهنما",["HelpIntro"]="راهنمای کامل منوها، سرویس‌های هوش، حافظه، گزارش‌ها، حریم خصوصی و عیب‌یابی.",
        ["StartConversation"]="گفت‌وگو را شروع کن",["AskZistaraEmptyHint"]="درباره برنامه، هدف‌ها و عادت‌ها بپرس یا یک خاطره ثبت کن. زیستارا فقط از زمینه‌ای استفاده می‌کند که خودت داده‌ای.",
        ["LifeWheel"]="چرخ زندگی",["EditLifeWheel"]="ویرایش چرخ زندگی",["LifeWheelIntro"]="برای هشت حوزه زندگی یک خط مبنا بساز. زیستارا از این ارزیابی شخصی برای پیشنهاد حوزه‌های نیازمند توجه استفاده می‌کند.",
        ["LifeWheelQuestionsHint"]="برای هر حوزه، رضایت فعلی، میزان اهمیت تمرکز روی آن در سه ماه آینده و سطح هدفی را که می‌خواهی تا پایان این دوره به آن برسی از صفر تا ده مشخص کن. اهمیت و سطح هدف دو معیار متفاوت‌اند. حداکثر دو حوزه تمرکز انتخاب کن.",
        ["LifeWheelAssessment"]="ارزیابی چرخ زندگی",["LifeWheelLegend"]="خط بنفش سطح فعلی و خط خاکستری سطح هدف را نشان می‌دهد. اهمیت سه‌ماهه فقط وزن اولویت است و یک امتیاز آینده جداگانه نیست.",["SaveLifeWheel"]="ذخیره ارزیابی",["LifeLevel"]="سطح کلی زندگی",["BalanceScore"]="تعادل",["NeedsAttention"]="نیازمند توجه",
        ["CurrentSatisfaction"]="رضایت فعلی",["ThreeMonthImportance"]="اهمیت تمرکز در ۳ ماه آینده",["DesiredLevel"]="سطح هدف تا پایان ۳ ماه",["FocusArea"]="حوزه تمرکز",
        ["LifeWheelFirstAssessmentHint"]="ارزیابی اولیه را تکمیل کن تا چرخ زندگی رسم شود.",["LifeWheelFocusLimit"]="حداکثر دو حوزه تمرکز انتخاب کن.",["LifeWheelSaved"]="ارزیابی چرخ زندگی ذخیره شد.",
                ["PerformanceScore"]="امتیاز عملکرد",["TaskReliability"]="قابلیت اعتماد در کارها",["HabitScore"]="پیوستگی عادت‌ها",["GoalMomentum"]="حرکت هدف‌ها",["PlanningRealism"]="واقع‌بینی برنامه",["ReflectionRecovery"]="مرور و بازگشت",
        ["ConfidenceHigh"]="اطمینان داده: زیاد",["ConfidenceMedium"]="اطمینان داده: متوسط",["ConfidenceLow"]="اطمینان داده: کم",["ConfidenceInsufficient"]="اطمینان داده: ناکافی",
        ["ScoreEvidenceFormat"]="روزهای فعال: {0} • رویدادهای قابل‌اندازه‌گیری: {1}",["PerformanceScoreReady"]="امتیاز تو با معیارهای ایده‌آل ثابت محاسبه شده، نه با مقایسه با کاربران دیگر.",["PerformanceBaselineBuilding"]="خط مبنا هنوز در حال شکل‌گیری است. بعد از حداقل ۵ روز فعال یا ۱۰ رویداد قابل‌اندازه‌گیری امتیاز رسمی نمایش داده می‌شود.",
        ["PerformanceFormulaHint"]="امتیاز ۱۰۰ یعنی حدود ۸۵٪ تکمیل کار، ۸۰٪ انجام به‌موقع، ۸۰٪ پیوستگی عادت‌های ثبت‌شده، حرکت متناسب هدف‌ها، برنامه روزانه واقع‌بینانه و مرور منظم.",
        ["OpenLifeWheel"]="بازکردن چرخ زندگی",["NoAssessmentYet"]="هنوز ارزیابی نشده",["MemorySavedDirectly"]="به‌صورت یک حافظه صریح و ساختاریافته ذخیره شد.",["SaveMessageToMemory"]="ذخیره در حافظه",
        ["LocalResponse"]="پاسخ محلی زیستارا",["LocalFallbackQuota"]="پاسخ محلی: سهمیه یا محدودیت تعداد درخواست‌های سرویس هوش پر شده است.",["LocalFallbackAccess"]="پاسخ محلی: سرویس هوش دسترسی را رد کرد؛ کلید، تنظیمات ارائه‌دهنده یا شبکه را بررسی کن.",["LocalFallbackNotConfigured"]="پاسخ محلی: هوش خارجی تنظیم نشده یا رضایت پردازش خاموش است.",["LocalFallbackUnavailable"]="پاسخ محلی: سرویس هوش خارجی در دسترس نبود.",
        ["ZistaraMemory"]="حافظه زیستارا",["MemoryAwaitingDetail"]="پیش‌نویس حافظه منتظر یک توضیح تکمیلی است.",["MemoryNotSavedYet"]="هنوز ذخیره نشده؛ پاسخ بعدی تو حافظه را کامل می‌کند.",["MemorySavedAfterDetail"]="حافظه تکمیل‌شده ذخیره شد.",["MemorySavedFromConversation"]="خلاصه حافظه از جمله اصلی و توضیح تکمیلی خودت ساخته شد.",["MemorySavedWithTitle"]="با عنوان «{0}» در حافظه ذخیره شد.",["MemoryCaptureCancelled"]="ثبت حافظه لغو شد.",["MemoryDetailLabel"]="توضیح تکمیلی",
        ["MemoryAskFatigueReason"]="قبل از ذخیره، علت یا زمینه اصلی خستگی چه بود: فشار کار، کم‌خوابی، مسیر برگشت یا چیز دیگری؟",["MemoryAskStressContext"]="قبل از ذخیره، چه موقعیت یا محرکی با این استرس یا نگرانی مرتبط بود؟",["MemoryAskContext"]="چه توضیحی باعث می‌شود این حافظه بعداً برایت مفید باشد؟",["MemoryTitleEveningFatigue"]="خستگی عصرگاهی",["MemoryTitleFatigue"]="احساس خستگی",["MemoryTitleStress"]="استرس یا نگرانی",["MemoryTitleMorningFocus"]="تمرکز بهتر در صبح",["MemoryTitleWorkReturn"]="بازگشت از محل کار",
        ["TaskEditor"]="جزئیات کار",["NoTasksYet"]="هنوز کاری ثبت نشده",["TasksQuickUseHint"]="با مربع کنار کار آن را تکمیل کن و با کلیک روی عنوان، ویرایشش کن.",
        ["DatabaseInspector"]="بررسی دیتابیس محلی",["CopyDatabasePath"]="کپی مسیر دیتابیس",["BackupDatabase"]="ساخت نسخه پشتیبان دیتابیس",["DatabasePathCopied"]="مسیر دیتابیس کپی شد.",["DatabaseBackupCreated"]="نسخه پشتیبان ساخته شد و مسیر آن کپی شد: {0}",
        ["PersonalAccount"]="کاربر شخصی",["CoachPublisher"]="ناشر بسته مربی",["OrganizationUser"]="کاربر سازمانی",["UserProfile"]="پروفایل کاربر",["AccountType"]="نوع حساب",["SaveProfile"]="ذخیره پروفایل",["ProfileSaved"]="پروفایل ذخیره شد.",["PersonalAccountOnlyNote"]="در این آلفای آفلاین فعلاً یک پروفایل شخصی محلی فعال است. حساب ابری و نقش‌های مدیریتی در مرحله سرور اضافه می‌شوند.",
        ["AreaBusiness"]="کسب و کار",["AreaFinancial"]="مسائل مالی",["AreaHealth"]="سلامت",["AreaFamilyFriends"]="خانواده / دوستان",["AreaLoveRomance"]="عشق و علاقه",["AreaPersonalDevelopmentSpirituality"]="توسعه فردی / معنویت",["AreaRecreationEntertainment"]="تفریح و سرگرمی",["AreaLivingEnvironment"]="محیط زندگی",
        ["AreaBusinessDescription"]="کار، مسیر شغلی، کسب‌وکار، مهارت حرفه‌ای و میزان رضایت از زندگی کاری.",["AreaFinancialDescription"]="درآمد، هزینه‌ها، پس‌انداز، بدهی، امنیت مالی و میزان کنترل روی پول.",["AreaHealthDescription"]="سلامت جسم، خواب، انرژی، تغذیه، تحرک و رسیدگی درمانی.",
        ["AreaFamilyFriendsDescription"]="کیفیت، صمیمیت، حمایت و زمانی که برای خانواده و دوستان می‌گذاری.",["AreaLoveRomanceDescription"]="رابطه عاطفی، صمیمیت، ارتباط احساسی و رضایت از زندگی عاشقانه.",["AreaPersonalDevelopmentSpiritualityDescription"]="یادگیری، خودشناسی، ارزش‌ها، معنا، معنویت و رشد شخصی.",
        ["AreaRecreationEntertainmentDescription"]="لذت، بازی، سرگرمی، سفر، تجربه تازه، استراحت و تفریح سالم.",["AreaLivingEnvironmentDescription"]="خانه، اتاق، محله، نظم، آسایش، امنیت و کیفیت فضاهای زندگی.",["LifeAreaFixedNote"]="همین هشت حوزه در چرخ زندگی، کارها، هدف‌ها، عادت‌ها، حافظه، گزارش و اطلس زندگی استفاده می‌شوند تا دسته‌بندی‌ها یکدست و قابل‌مقایسه بمانند.",
        ["HabitDirection"]="جهت عادت",["HabitBuild"]="ساختن",["HabitMaintain"]="حفظ‌کردن",["HabitReduce"]="کاهش‌دادن",["HabitQuit"]="ترک‌کردن",["DailyLimitMinutes"]="سقف روزانه (دقیقه)",["HabitSuccessToday"]="امروز موفق بودم",["HabitSlipToday"]="ثبت لغزش",["HabitDirectionFormat"]="جهت: {0}",
        ["HabitBuildHint"]="یک رفتار مفید را ایجاد یا بیشتر کن.",["HabitMaintainHint"]="از یک رفتار مفید موجود محافظت کن.",["HabitReduceHint"]="رفتار را زیر سقف روزانه نگه دار؛ عبور از سقف به‌عنوان لغزش ثبت می‌شود.",["HabitQuitHint"]="رفتار را انجام نده؛ وقوع آن به‌عنوان لغزش ثبت می‌شود.",
        ["DailyReport"]="روزانه",["WeeklyReport"]="هفتگی",["MonthlyReport"]="ماهانه",["DailySuggestions"]="پیشنهادهای امروز",["ReportPeriodSummary"]="خلاصه بازه",["ReportRangeFormat"]="از {0} تا {1}",
        ["DailySuggestionRest"]="امشب برنامه را سبک نگه دار؛ زمینه اخیر کاهش انرژی را نشان می‌دهد.",["DailySuggestionPriority"]="قبل از افزودن کار تازه، یک کار باز مهم را تمام کن.",["DailySuggestionHabit"]="امروز حداقل نسخه کوچک یکی از عادت‌ها را حفظ کن.",["DailySuggestionWheel"]="برای حوزه‌ای که در چرخ زندگی نیاز بیشتری به توجه دارد یک اقدام کوچک انجام بده.",["DailySuggestionNoData"]="امروز یک نتیجه واقعی ثبت کن تا پیشنهاد فردا بر پایه شواهد باشد.",
        ["LifeAtlas"]="اطلس زندگی",["LifeAtlasHint"]="نقشه‌ای کاربردی از چیزهایی که زیستارا می‌داند: روایت زمانی، هشت حوزه ثابت، ارتباط‌های مستقیم و بینش‌های مبتنی بر شواهد.",["AtlasView"]="نمای اطلس",["AtlasTimeline"]="روایت زمانی",["AtlasAreas"]="حوزه‌های زندگی",["AtlasConnections"]="ارتباط‌ها",["AtlasInsights"]="بینش‌ها",["AtlasSearch"]="جست‌وجو در حافظه‌ها و موجودیت‌ها...",["AtlasSearchPlaceholder"]="جست‌وجوی حافظه، شخص، فعالیت، هدف و حوزه...",["AtlasToday"]="امروز",["AtlasYesterday"]="دیروز",["AtlasThisWeek"]="این هفته",["AtlasOlder"]="قبل‌تر",["AtlasNoItems"]="در این نما موردی پیدا نشد.",["AtlasTimelineEmpty"]="هنوز روایتی ثبت نشده",["AtlasTimelineEmptyHint"]="حافظه‌ها، کارها، هدف‌ها، عادت‌ها و واقعیت‌های صریح گفتگو اینجا دیده می‌شوند.",["OpenInGraph"]="نمایش ارتباط‌ها",["ExploreArea"]="بررسی حوزه",["FitGraph"]="نمایش کامل",["AtlasGraphSelectHint"]="برای دیدن عنوان روی نود بزن؛ برای جزئیات کامل دابل‌تپ کن یا انگشت را نگه دار.",["AtlasInteractionHint"]="تپ: عنوان • دابل‌تپ یا نگه‌داشتن: جزئیات",["AtlasRecordedAt"]="زمان ثبت",["AtlasOriginalText"]="منبع / دلیل",["AtlasCountFormat"]="{0} مورد در اطلس • {1} رابطه",
        ["AtlasAreaCountFormat"]="{0} مورد",["AtlasMap"]="نقشه اطلس",["AtlasOpenDetailsHint"]="برای جزئیات کامل دابل‌کلیک کن یا انگشت را نگه دار",["AtlasInteractionHintV2"]="مکث ماوس: پیش‌نمایش • کلیک: انتخاب • دابل‌کلیک یا نگه‌داشتن: جزئیات",["AtlasNodeDetails"]="جزئیات نود",["AtlasStartRelation"]="اتصال این نود",["AtlasCreateRelationTitle"]="ایجاد ارتباط",["AtlasRelationSelectTarget"]="یک نود دیگر را در اطلس به‌عنوان مقصد انتخاب کن.",["AtlasRelationChooseDifferentTarget"]="نودی غیر از نود مبدأ را انتخاب کن.",["AtlasRelationTargetSelected"]="مقصد «{0}» انتخاب شد؛ حالا نوع ارتباط را مشخص کن.",["AtlasRelationTargetFormat"]="مقصد: {0}",["AtlasSelectNode"]="یک کارت را انتخاب کن تا واقعیت‌ها و رابطه‌های مستقیم آن نمایش داده شود.",["AtlasInsightEvidence"]="براساس {0} مورد تأییدشده",["AtlasNoInsights"]="برای نمایش بینش مبتنی بر شواهد، حافظه‌ها و نتیجه‌های تأییدشده بیشتری لازم است.",["AtlasFocusedGraphHint"]="مورد انتخاب‌شده در مرکز توجه می‌ماند. فقط رابطه‌های مستقیم آن برجسته می‌شوند؛ با چرخ ماوس زوم و با کشیدن جابه‌جا کن.",
        ["Organization"]="سازمان / شرکت",["Activity"]="فعالیت",["Game"]="بازی",["Emotion"]="احساس",["Routine"]="روال",["Role"]="نقش",["WorksAt"]="کار می‌کند در",["HasRole"]="نقش دارد",["ColleagueOf"]="همکار",["Plays"]="بازی می‌کند",["Includes"]="شامل",["Causes"]="باعث می‌شود",["BelongsToArea"]="متعلق به حوزه",["PartOfRoutine"]="بخشی از روال",["Prefers"]="ترجیح می‌دهد",["Affects"]="اثر می‌گذارد بر",["Knows"]="می‌شناسد",["ParticipatedIn"]="شرکت داشته در",["HasHabit"]="عادت دارد",["Pursues"]="دنبال می‌کند",["Plans"]="برای انجام دارد",["LivesIn"]="زندگی می‌کند در",
        ["Today"]="امروز",["FreeAiBetaStatus"]="Zistara Free AI — Beta",["UseMyOwnApi"]="API شخصی من",["CaptureDeleted"]="ثبت حذف شد.",["AllCapturesCleared"]="همه ثبت‌ها پاک شدند.",["ClearAllCaptures"]="پاک‌کردن ثبت‌ها",["ClearAllCapturesConfirm"]="همه موارد «ثبت‌های من» حذف شوند؟ کارها و عادت‌هایی که قبلاً ساخته شده‌اند حذف نمی‌شوند.",["DeleteCapture"]="حذف ثبت",["DeleteCaptureConfirm"]="این مورد از «ثبت‌های من» حذف شود؟ کار یا عادتی که قبلاً ساخته شده حذف نمی‌شود.",["ChatCaptureReceiptTitle"]="زیستارا از این پیام فهمید",["ChatCaptureNotApplied"]="از این پیام تغییر قابل‌اعتمادی در برنامه اعمال نشد.",
        ["PersonalAiConnection"]="اتصال هوش مصنوعی شخصی",
        ["FreeAiSelected"]="Zistara Free AI — Beta انتخاب شد. API Key یا فعال‌سازی جداگانه لازم نیست.",
        ["FreeAiTitle"]="هوش مصنوعی رایگان زیستارا",
        ["FreeAiDescription"]="Zistara Free AI — Beta بدون API Key از مدل رایگان ابری استفاده می‌کند. دسترسی سرویس ممکن است تغییر کند و زیستارا بدون AI هم قابل استفاده می‌ماند.",
        ["FreeAiActive"]="هوش رایگان زیستارا فعال است.",
        ["FreeAiActivationReady"]="هوش رایگان برای فعال‌سازی اختیاری آماده است.",
        ["FreeAiLoading"]="در حال آماده‌سازی هوش رایگان...",
        ["FreeAiPrivacyNotice"]="پس از فعال‌سازی، فقط متن لازم برای همان درخواست AI ارسال می‌شود. داده‌های اصلی برنامه محلی می‌مانند.",
        ["AiAccessModes"]="روش دسترسی به هوش مصنوعی",
        ["AiAccessModesDescription"]="از هوش رایگان زیستارا استفاده کن، سرویس شخصی خودت را متصل کن یا با قواعد محلی ادامه بده. Zistara Pro AI برای آینده رزرو شده است.",
        ["PersonalAiOptional"]="کاملاً اختیاری است. کلید شخصی فقط در SecureStorage همین دستگاه نگهداری می‌شود و هنگام شروع برنامه درخواست نمی‌شود.",
        ["ReturnToFreeAi"]="بازگشت به هوش رایگان زیستارا",
        ["QuickCaptureRequired"]="اول چیزی بنویس یا بگو.",
        ["QuickCaptureSaved"]="ذخیره شد؛ می‌توانی فوراً ادامه بدهی.",
        ["QuickCaptureSavedAiUnavailable"]="ذخیره شد. پیشنهاد هوش مصنوعی فعلاً در دسترس نیست و چیزی از دست نرفت.",
        ["QuickCaptureSavedWithSuggestion"]="ذخیره شد. پیشنهاد زیستارا پایین صفحه آماده است.",
        ["VoiceUnavailable"]="ثبت صوتی روی این دستگاه در دسترس نیست.",
        ["VoiceListening"]="دارم گوش می‌دهم...",
        ["VoiceNothingRecognized"]="صدایی تشخیص داده نشد؛ می‌توانی متن را بنویسی.",
        ["VoiceReadyToSave"]="صدا به متن تبدیل شد؛ آن را بررسی و ذخیره کن.",
        ["SuggestionAccepted"]="پیشنهاد پذیرفته شد.",
        ["SuggestionChangedAndAccepted"]="نوع تغییر کرد و پیشنهاد پذیرفته شد.",
        ["SuggestionIgnored"]="پیشنهاد نادیده گرفته شد؛ ثبت اصلی همچنان ذخیره است.",
        ["PrioritiesSuggestedByAi"]="زیستارا اولویت‌های امروز را پیشنهاد داد؛ همچنان می‌توانی آن‌ها را تغییر بدهی.",
        ["PrioritiesSuggestedLocally"]="اولویت‌های امروز به‌صورت محلی انتخاب شدند.",
        ["FreeAiTodayStatus"]="هوش رایگان زیستارا - امروز {0} پیشنهاد ثبت سریع باقی مانده است",
        ["WelcomeBackGentleTitle"]="خوش برگشتی",
        ["WelcomeBackGentleMessage"]="لازم نیست همه‌چیز را جبران کنی؛ بیایید فقط امروز را دوباره بسازیم.",
        ["ImportantToday"]="امروز مهم است",
        ["KeepForLater"]="برای بعد بماند",
        ["NoLongerNeeded"]="دیگر لازم نیست",
        ["BuildOnlyToday"]="فقط امروز را بسازیم",
        ["ImportantTasksToday"]="کارهای مهم امروز",
        ["ImportantTasksTodayHint"]="فقط یک تا سه کار را جلوی چشم نگه دار.",
        ["TodayIsOpen"]="امروز هنوز باز است",
        ["TodayIsOpenHint"]="هرچه در ذهنت هست ثبت کن یا از زیستارا برای یک قدم کوچک کمک بگیر.",
        ["HelpChooseToday"]="برای انتخاب کارهای امروز کمکم کن",
        ["ZistaraSuggestion"]="پیشنهاد زیستارا",
        ["DoneForToday"]="انجام شد",
        ["TomorrowList"]="فردا",
        ["LaterList"]="بعداً و بدون تاریخ",
        ["DoneTodayList"]="انجام‌شده امروز",
        ["QuickAddPlaceholder"]="کار جدید...",
        ["AddForToday"]="برای امروز",
        ["AddForTomorrow"]="برای فردا",
        ["SetTimeToggle"]="⏰ ساعت",
        ["MoveToToday"]="امروز",
        ["MoveToTomorrowShort"]="فردا",
        ["TodayProgressFormat"]="{0} از {1} انجام شد",
        ["AllTasks"]="همه کارها",
        ["UseStartTime"]="ساعت شروع دارد",
        ["QuickAddTitleRequired"]="اول کار را بنویس.",
        ["TaskTimeAbbrev"]="ساعت",
        ["TellAnythingOnMind"]="هرچه در ذهن داری بگو",
        ["QuickCaptureNoFields"]="فعلاً انتخاب حوزه، نوع، تاریخ یا برچسب لازم نیست.",
        ["QuickCapturePrompt"]="یک فکر، کار، هدف، خاطره یا نگرانی را بنویس...",
        ["SaveThoughtNow"]="همین حالا ذخیره کن",
        ["SpeakThought"]="با صدا بگو",
        ["ZistaraThinksThisIs"]="به نظر زیستارا این مورد",
        ["AcceptSuggestion"]="پذیرفتن",
        ["ChangeSuggestion"]="تغییر نوع",
        ["IgnoreSuggestion"]="نادیده گرفتن",
        ["ChooseSuggestionType"]="نوع درست را انتخاب کن",
        ["YourGrowthTree"]="درخت رشد تو",
        ["TreeNeverPunishes"]="درخت هنگام غیبت استراحت می‌کند؛ هرگز خشک نمی‌شود و تو را تنبیه نمی‌کند.",
        ["TreeFirstStep"]="یک قدم معنادار کافی است تا درخت آب بخورد.",
        ["TreeGrowthFormat"]="این درخت با {0} قدم معنادار رشد کرده است.",
        ["OtherSections"]="سایر بخش‌ها",
        ["ClassMemory"]="خاطره",
        ["ClassConcern"]="نگرانی",
        ["CarriedFromBefore"]="مانده از قبل",
        ["DueToday"]="موعد امروز",
        ["PriorityCritical"]="فوری",
        ["PriorityHigh"]="زیاد",
        ["PriorityMedium"]="متوسط",
        ["PriorityLow"]="کم",
        ["GrowthFeedbackSettings"]="بازخورد آرام درخت",
        ["GrowthHaptics"]="لرزش اختیاری پس از انجام کار مهم",
        ["GrowthSound"]="صدای کوتاه اختیاری پس از انجام کار مهم",
        ["GrowthFeedbackGentleNote"]="این بازخورد فقط اقدام واقعی را جشن می‌گیرد؛ غیبت هیچ رشدی را کم نمی‌کند.",
        ["ReminderSettings"]="یادآورها",["TaskReminders"]="سر ساعت شروع کار یادآوری کن",
        ["ReminderSettingsNote"]="فقط کاری یادآوری می‌شود که برایش ساعت شروع گذاشته باشی. در ویندوز یادآور وقتی می‌آید که زیستارا باز باشد.",
        ["NewTask"]="کار تازه",["MoreOptions"]="گزینه‌های بیشتر",["FewerOptions"]="گزینه‌های کمتر",["HabitNameHint"]="نام عادت؛ مثلاً ۱۰ دقیقه پیاده‌روی",["HabitsEmptyHint"]="اولین عادتت را در کادر بالا بنویس.",["MoreAiTitle"]="هوش مصنوعی",
        ["GoalNameHint"]="نام هدف؛ مثلاً یادگیری زبان انگلیسی",["GoalsEmptyHint"]="اولین هدفت را در کادر بالا بنویس.",["HideForm"]="بستن",
        ["SettingsGroupLook"]="ظاهر و زبان",["SettingsGroupDay"]="روز تو",["SettingsGroupAi"]="هوش مصنوعی",["SettingsGroupOther"]="سایر",
        ["ApplyLanguage"]="اعمال زبان",
        ["BackButton"]="بازگشت",
        ["UntimedTasks"]="بدون ساعت",["DayTimeline"]="برنامه‌ی روز",["DayTimelineHint"]="روی هر ساعت بزن تا کاری برای همان ساعت بگذاری.",
        ["AddShort"]="افزودن",
        ["TabMore"]="بیشتر",["AddTaskHint"]="کار تازه‌ات را بنویس",["AddToToday"]="افزودن به امروز",["SetTime"]="تعیین ساعت",["RemoveTime"]="بدون ساعت",
        ["TodayEmptyTitle"]="هنوز کاری برای امروز نگذاشته‌ای",["TodayEmptyHint"]="اولین کار امروزت را در کادر پایین بنویس.",
        ["TodayHabitsTitle"]="عادت‌های امروز",["TellZistaraTitle"]="به زیستارا بگو",
        ["TellZistaraHint"]="بنویس چه کردی یا چه باید بکنی. زیستارا کارهای قبلی را تیک می‌زند و کارهای تازه را اضافه می‌کند.",
        ["TellZistaraPrompt"]="مثلاً: به دکتر زنگ زدم، فردا ساعت ۵ هم باشگاه دارم",["SaveCapture"]="بفرست برای زیستارا",
        ["MoreTitle"]="بیشتر",["MoreGroupPlan"]="برنامه‌ریزی",["MoreGroupMemory"]="حافظه",["MoreGroupApp"]="تنظیمات",
        ["MoreGoalsDesc"]="چیزهای بزرگ‌تری که دنبالشان هستی",["MoreWheelDesc"]="به هشت حوزه زندگی‌ات نمره بده",
        ["MoreReportsDesc"]="مرور روزانه و هفتگی",["MoreCoachDesc"]="هر روز یک مأموریت کوچک برای یک عادت",
        ["MoreCapturesDesc"]="هر چه به زیستارا گفته‌ای",["MoreMemoryDesc"]="آنچه زیستارا درباره تو می‌داند",
        ["MoreAtlasDesc"]="زندگی‌ات به شکل نقشه",["MoreSettingsDesc"]="زبان، تم، یادآور و منطقه زمانی",
        ["MoreAiDesc"]="هوش مصنوعی رایگان یا کلید شخصی خودت",["MoreHelpDesc"]="هر بخش چطور کار می‌کند",
        ["ReminderBodyFormat"]="ساعت {0} شد؛ همان وقتی که خودت گذاشته بودی.",["ReminderDone"]="انجام شد",["ReminderSnooze"]="۱۵ دقیقه بعد",["ReminderTomorrow"]="بماند برای فردا",
        ["ActivateFreeAi"]="فعال‌سازی هوش رایگان",
        ["SimpleTodaySummary"]="خلاصه آرام امروز",
        ["SimpleTodaySummaryHint"]="فقط از کارها، عادت‌ها، اهداف و وضعیت ثبت‌شده استفاده می‌کند و چیزی را حدس نمی‌زند.",
        ["BuildTodaySummary"]="خلاصه امروز را بساز",
        ["Suggested"]="پیشنهادشده",
        ["Ignored"]="نادیده‌گرفته‌شده",
        ["Concern"]="نگرانی",
        ["GraphCapturedFormat"]="اطلس زندگی به‌روزرسانی شد: {0} گره و {1} رابطه از این گفت‌وگو افزوده شد.",
        ["Zistara"]="زیستارا",
        ["MyCaptures"]="ثبت‌های من",
        ["MyCapturesHint"]="هرچه می‌گویی اینجا می‌ماند؛ همراه با اینکه زیستارا دقیقاً چه چیزی را تغییر داده و به کجا فرستاده است.",
        ["SavedInMyCaptures"]="در «ثبت‌های من» ذخیره شد؛ زیستارا در حال فهمیدن آن است...",
        ["CaptureAnalyzedAndApplied"]="فهمیده و اعمال شد؛ رسید تغییرها را پایین ببین.",
        ["QuickCaptureSimpleTitle"]="به زیستارا بگو چه شد",
        ["QuickCaptureSimpleHint"]="طبیعی بنویس. زیستارا می‌تواند کار قبلی را تیک بزند، مانع را ثبت کند، کار ناتمام را باز نگه دارد و مورد تکراری نسازد.",
        ["WhatZistaraUnderstood"]="زیستارا چه فهمید",
        ["MoveToTomorrow"]="انتقال به فردا",
        ["UndoCaptureChanges"]="برگرداندن این تغییرها",
        ["OpenMyCaptures"]="بازکردن ثبت‌های من",
        ["TalkToZistara"]="گفت‌وگو با زیستارا",
        ["SaveAndUnderstand"]="ذخیره و پردازش",
        ["NoCapturesYet"]="هنوز چیزی ثبت نشده",
        ["NoCapturesYetHint"]="در صفحه امروز یا همین‌جا طبیعی بنویس. متن اصلی و نتیجه تغییرها همیشه اینجا دیده می‌شوند.",
        ["CaptureWaitingForAnalysis"]="ذخیره شده و منتظر پردازش است.",
        ["CaptureAnalysisUnavailable"]="ذخیره شد، اما تحلیل هوشمند در دسترس نبود.",
        ["CaptureKeptOnly"]="فقط در ثبت‌های من نگهداری شد و برنامه را تغییر نداد.",
        ["FreeAiNoInternalLimitStatus"]="هوش رایگان زیستارا • بدون محدودیت روزانه از طرف زیستارا",
        ["Blocked"]="به مانع خورده",
        ["Deferred"]="موکول‌شده",
        ["Canceled"]="لغوشده",
        ["MyWorld"]="جهان من",
        ["MyWorldHint"]="برنامه‌ها، روال‌ها، حافظه‌ها، نقشه زندگی و تنظیمات اینجا هستند تا صفحه امروز شلوغ نشود.",
        ["LifeAndMemory"]="زندگی و حافظه",
        ["LifeAndMemoryHint"]="اطلس، حوزه‌های زندگی و حافظه‌های تأییدشده را ببین.",
        ["PlansAndRoutines"]="برنامه‌ها و روال‌ها",
        ["PlansAndRoutinesHint"]="جزئیات کارها، هدف‌ها، عادت‌ها و مربی را فقط وقتی لازم داری مدیریت کن.",
        ["InsightsAndSettings"]="بینش‌ها و تنظیمات",
        ["InsightsAndSettingsHint"]="گزارش‌ها، اتصال هوش، ترجیحات و عیب‌یابی."
    };
    public string Language=>settings.Language;
    public bool IsPersian=>Language.StartsWith("fa",StringComparison.OrdinalIgnoreCase);
    public FlowDirection FlowDirection=>IsPersian?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
    public string this[string key]=> (IsPersian?Fa:En).TryGetValue(key,out var value)?value:key;

    /// <summary>Shows numbers with Persian digits when the app language is Persian.</summary>
    public string Digits(string value)=>IsPersian
        ?string.Concat(value.Select(c=>c is >='0' and <='9'?(char)('۰'+(c-'0')):c))
        :value;
    public void SetLanguage(string language)=>settings.Language=language.StartsWith("fa",StringComparison.OrdinalIgnoreCase)?"fa":"en";
}

public sealed class ThemeService(PreferencesSettings settings)
{
    public bool IsDark=>settings.Theme==AppTheme.Dark;

    public void Apply(bool dark)
    {
        settings.Theme=dark?AppTheme.Dark:AppTheme.Light;
        if(MauiApplication.Current is null)return;
        MauiApplication.Current.UserAppTheme=settings.Theme;
        ApplyResources(MauiApplication.Current.Resources,dark);
    }

    public void ApplySaved()
    {
        var dark=settings.Theme==AppTheme.Dark;
        if(MauiApplication.Current is not null)
        {
            MauiApplication.Current.UserAppTheme=dark?AppTheme.Dark:AppTheme.Light;
            ApplyResources(MauiApplication.Current.Resources,dark);
        }
    }

    public void ApplyResources(ResourceDictionary resources,bool dark)
    {
        // Warm paper neutrals with one green accent (the sprout). Every text/surface pair is above 4.5:1.
        resources["PageBackground"]=dark?Color.FromArgb("#0F1412"):Color.FromArgb("#F6F4EE");
        resources["CardBackground"]=dark?Color.FromArgb("#171D1A"):Colors.White;
        resources["SurfaceSubtle"]=dark?Color.FromArgb("#1F2723"):Color.FromArgb("#EFECE4");
        resources["TextPrimary"]=dark?Color.FromArgb("#EEF2EE"):Color.FromArgb("#1C231F");
        resources["TextSecondary"]=dark?Color.FromArgb("#A1ADA6"):Color.FromArgb("#5C6660");
        resources["AccentTint"]=dark?Color.FromArgb("#1D3329"):Color.FromArgb("#E3F1EA");
        resources["BorderLine"]=dark?Color.FromArgb("#2A332E"):Color.FromArgb("#E4DFD4");
        resources["BorderColor"]=new SolidColorBrush(dark?Color.FromArgb("#2A332E"):Color.FromArgb("#E4DFD4"));
        resources["PrimaryColor"]=dark?Color.FromArgb("#4CC38A"):Color.FromArgb("#1F7A5C");
        resources["OnPrimary"]=dark?Color.FromArgb("#0C1410"):Colors.White;
        resources["SuccessColor"]=dark?Color.FromArgb("#4CC38A"):Color.FromArgb("#1F7A5C");
        resources["DangerColor"]=dark?Color.FromArgb("#F0787A"):Color.FromArgb("#B93A2E");
        AddTextStyles(resources);
    }

    /// <summary>Gives every text control the Persian-friendly app font and themed colors, once.</summary>
    private static void AddTextStyles(ResourceDictionary resources)
    {
        if(resources.ContainsKey(typeof(Label).FullName!))return;

        Style Text(Type type,BindableProperty font,BindableProperty color,BindableProperty? placeholder=null)
        {
            var style=new Style(type);
            style.Setters.Add(new Setter{Property=font,Value=Fonts.Regular});
            style.Setters.Add(new Setter{Property=color,Value=new Microsoft.Maui.Controls.Internals.DynamicResource("TextPrimary")});
            if(placeholder is not null)style.Setters.Add(new Setter{Property=placeholder,Value=new Microsoft.Maui.Controls.Internals.DynamicResource("TextSecondary")});
            return style;
        }

        resources.Add(Text(typeof(Label),Label.FontFamilyProperty,Label.TextColorProperty));
        resources.Add(Text(typeof(Button),Button.FontFamilyProperty,Button.TextColorProperty));
        resources.Add(Text(typeof(Entry),Entry.FontFamilyProperty,Entry.TextColorProperty,Entry.PlaceholderColorProperty));
        resources.Add(Text(typeof(Editor),Editor.FontFamilyProperty,Editor.TextColorProperty,Editor.PlaceholderColorProperty));
        resources.Add(Text(typeof(Picker),Picker.FontFamilyProperty,Picker.TextColorProperty));
        resources.Add(Text(typeof(DatePicker),DatePicker.FontFamilyProperty,DatePicker.TextColorProperty));
        resources.Add(Text(typeof(TimePicker),TimePicker.FontFamilyProperty,TimePicker.TextColorProperty));
        var toggle=new Style(typeof(Switch));
        toggle.Setters.Add(new Setter{Property=Switch.OnColorProperty,Value=new Microsoft.Maui.Controls.Internals.DynamicResource("PrimaryColor")});
        resources.Add(toggle);
    }
}

/// <summary>Font aliases registered in MauiProgram.</summary>
public static class Fonts
{
    public const string Regular="Vazir";
    public const string SemiBold="VazirSemiBold";
    public const string Bold="VazirBold";
}

public static class ApiDefaults
{
#if ANDROID
    public const string BaseUrl="http://10.0.2.2:5180/";
#else
    public const string BaseUrl="http://localhost:5180/";
#endif
}
