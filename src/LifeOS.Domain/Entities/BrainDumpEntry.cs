using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class BrainDumpEntry : Entity
{
    private BrainDumpEntry(Guid id) : base(id) { }

    public BrainDumpEntry(string rawText, DateTimeOffset now, Guid? id = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new ArgumentException("Brain dump text is required.", nameof(rawText));
        }

        RawText = rawText.Trim();
        SetAudit(now, now, null);
    }

    public string RawText { get; private set; } = string.Empty;
    public BrainDumpClassification? Classification { get; private set; }
    public decimal? ClassificationConfidence { get; private set; }
    public BrainDumpProcessingStatus ProcessingStatus { get; private set; } = BrainDumpProcessingStatus.Pending;
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public Guid? CreatedEntityId { get; private set; }
    public string? CreatedEntityType { get; private set; }
    public string? AiProvider { get; private set; }
    public string? FailureMessage { get; private set; }
    public string? SuggestionJson { get; private set; }

    public void MarkSuggested(
        BrainDumpClassification classification,
        decimal confidence,
        string provider,
        string suggestionJson,
        DateTimeOffset now)
    {
        Classification = classification;
        ClassificationConfidence = Math.Clamp(confidence, 0m, 1m);
        AiProvider = string.IsNullOrWhiteSpace(provider) ? "Local rules" : provider.Trim();
        SuggestionJson = string.IsNullOrWhiteSpace(suggestionJson) ? null : suggestionJson;
        ProcessingStatus = BrainDumpProcessingStatus.Suggested;
        ProcessedAtUtc = now;
        CreatedEntityId = null;
        CreatedEntityType = null;
        FailureMessage = null;
        Touch(now);
    }

    public void MarkProcessed(
        BrainDumpClassification classification,
        decimal confidence,
        Guid createdEntityId,
        string createdEntityType,
        string provider,
        DateTimeOffset now)
    {
        Classification = classification;
        ClassificationConfidence = Math.Clamp(confidence, 0m, 1m);
        CreatedEntityId = createdEntityId;
        CreatedEntityType = createdEntityType;
        AiProvider = provider;
        ProcessingStatus = BrainDumpProcessingStatus.Processed;
        ProcessedAtUtc = now;
        FailureMessage = null;
        Touch(now);
    }

    public void MarkNarrativeProcessed(
        BrainDumpClassification classification,
        decimal confidence,
        string provider,
        string receiptJson,
        DateTimeOffset now)
    {
        Classification = classification;
        ClassificationConfidence = Math.Clamp(confidence, 0m, 1m);
        AiProvider = string.IsNullOrWhiteSpace(provider) ? "Local rules" : provider.Trim();
        SuggestionJson = string.IsNullOrWhiteSpace(receiptJson) ? null : receiptJson;
        ProcessingStatus = BrainDumpProcessingStatus.Processed;
        ProcessedAtUtc = now;
        CreatedEntityId = null;
        CreatedEntityType = "NarrativeReceipt";
        FailureMessage = null;
        Touch(now);
    }

    public void UpdateNarrativeReceipt(string receiptJson, DateTimeOffset now)
    {
        if (ProcessingStatus != BrainDumpProcessingStatus.Processed ||
            !string.Equals(CreatedEntityType, "NarrativeReceipt", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("This capture does not contain an applied narrative receipt.");
        }

        SuggestionJson = string.IsNullOrWhiteSpace(receiptJson) ? null : receiptJson;
        Touch(now);
    }

    public void MarkIgnored(DateTimeOffset now)
    {
        ProcessingStatus = BrainDumpProcessingStatus.Ignored;
        ProcessedAtUtc = now;
        FailureMessage = null;
        Touch(now);
    }

    public void MarkFailed(string message, DateTimeOffset now)
    {
        ProcessingStatus = BrainDumpProcessingStatus.Failed;
        FailureMessage = string.IsNullOrWhiteSpace(message) ? "Classification failed." : message.Trim();
        Touch(now);
    }

    public static BrainDumpEntry Rehydrate(
        Guid id,
        string rawText,
        BrainDumpClassification? classification,
        decimal? confidence,
        BrainDumpProcessingStatus status,
        DateTimeOffset? processedAtUtc,
        Guid? createdEntityId,
        string? createdEntityType,
        string? provider,
        string? failureMessage,
        string? suggestionJson,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var entry = new BrainDumpEntry(id)
        {
            RawText = rawText,
            Classification = classification,
            ClassificationConfidence = confidence,
            ProcessingStatus = status,
            ProcessedAtUtc = processedAtUtc,
            CreatedEntityId = createdEntityId,
            CreatedEntityType = createdEntityType,
            AiProvider = provider,
            FailureMessage = failureMessage,
            SuggestionJson = suggestionJson
        };
        entry.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return entry;
    }
}
