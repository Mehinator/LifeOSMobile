using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class BrainDumpEntry : Entity
{
    private BrainDumpEntry(Guid id) : base(id) { }

    public BrainDumpEntry(string rawText, DateTimeOffset now, Guid? id = null) : base(id)
    {
        if (string.IsNullOrWhiteSpace(rawText)) throw new ArgumentException("Brain dump text is required.", nameof(rawText));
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

    public void MarkProcessed(BrainDumpClassification classification, decimal confidence,
        Guid createdEntityId, string createdEntityType, string provider, DateTimeOffset now)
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

    public void MarkFailed(string message, DateTimeOffset now)
    {
        ProcessingStatus = BrainDumpProcessingStatus.Failed;
        FailureMessage = string.IsNullOrWhiteSpace(message) ? "Classification failed." : message.Trim();
        Touch(now);
    }

    public static BrainDumpEntry Rehydrate(Guid id, string rawText, BrainDumpClassification? classification,
        decimal? confidence, BrainDumpProcessingStatus status, DateTimeOffset? processedAtUtc,
        Guid? createdEntityId, string? createdEntityType, string? provider, string? failureMessage,
        DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc, DateTimeOffset? deletedAtUtc)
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
            FailureMessage = failureMessage
        };
        entry.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return entry;
    }
}
