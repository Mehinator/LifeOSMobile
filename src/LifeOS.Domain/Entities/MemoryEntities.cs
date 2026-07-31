using LifeOS.Domain.Common;
using LifeOS.Domain.Enums;

namespace LifeOS.Domain.Entities;

public sealed class MemoryNode : Entity
{
    private MemoryNode(Guid id) : base(id) { }

    public MemoryNode(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        FactStatus factStatus,
        MemoryScope scope,
        MemorySensitivity sensitivity,
        int importance,
        decimal confidence,
        DateTimeOffset recordedAtUtc,
        DateTimeOffset? occurredAtUtc = null,
        DateTimeOffset? validFromUtc = null,
        DateTimeOffset? validUntilUtc = null,
        bool isUserConfirmed = true,
        Guid? id = null) : base(id)
    {
        SetContent(title, originalText, summary, kind, factStatus, scope, sensitivity, importance,
            confidence, occurredAtUtc, validFromUtc, validUntilUtc, isUserConfirmed, recordedAtUtc);
        RecordedAtUtc = recordedAtUtc;
        LastConfirmedAtUtc = isUserConfirmed ? recordedAtUtc : null;
        SetAudit(recordedAtUtc, recordedAtUtc, null);
    }

    public string Title { get; private set; } = string.Empty;
    public string OriginalText { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public MemoryKind Kind { get; private set; }
    public FactStatus FactStatus { get; private set; }
    public MemoryScope Scope { get; private set; }
    public MemorySensitivity Sensitivity { get; private set; }
    public int Importance { get; private set; }
    public decimal Confidence { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public DateTimeOffset? OccurredAtUtc { get; private set; }
    public DateTimeOffset? ValidFromUtc { get; private set; }
    public DateTimeOffset? ValidUntilUtc { get; private set; }
    public DateTimeOffset? LastConfirmedAtUtc { get; private set; }
    public bool IsUserConfirmed { get; private set; }

    public bool IsActiveAt(DateTimeOffset utcNow) =>
        !IsDeleted &&
        (!ValidFromUtc.HasValue || ValidFromUtc.Value <= utcNow) &&
        (!ValidUntilUtc.HasValue || ValidUntilUtc.Value >= utcNow);

    public void Update(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        FactStatus factStatus,
        MemoryScope scope,
        MemorySensitivity sensitivity,
        int importance,
        decimal confidence,
        DateTimeOffset? occurredAtUtc,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        bool isUserConfirmed,
        DateTimeOffset now)
    {
        SetContent(title, originalText, summary, kind, factStatus, scope, sensitivity, importance,
            confidence, occurredAtUtc, validFromUtc, validUntilUtc, isUserConfirmed, now);
        if (isUserConfirmed)
        {
            LastConfirmedAtUtc = now;
        }
        Touch(now);
    }

    public void Confirm(DateTimeOffset now)
    {
        IsUserConfirmed = true;
        if (FactStatus == FactStatus.Inference)
        {
            FactStatus = FactStatus.ConfirmedInference;
        }
        LastConfirmedAtUtc = now;
        Touch(now);
    }

    private void SetContent(
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        FactStatus factStatus,
        MemoryScope scope,
        MemorySensitivity sensitivity,
        int importance,
        decimal confidence,
        DateTimeOffset? occurredAtUtc,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        bool isUserConfirmed,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Memory title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(originalText))
        {
            throw new ArgumentException("Original memory text is required.", nameof(originalText));
        }

        if (validFromUtc.HasValue && validUntilUtc.HasValue && validUntilUtc < validFromUtc)
        {
            throw new ArgumentException("Memory validity end cannot be before its start.", nameof(validUntilUtc));
        }

        Title = title.Trim();
        OriginalText = originalText.Trim();
        Summary = string.IsNullOrWhiteSpace(summary) ? Title : summary.Trim();
        Kind = kind;
        FactStatus = factStatus;
        Scope = scope;
        Sensitivity = sensitivity;
        Importance = Math.Clamp(importance, 1, 5);
        Confidence = Math.Clamp(confidence, 0m, 1m);
        OccurredAtUtc = occurredAtUtc;
        ValidFromUtc = validFromUtc;
        ValidUntilUtc = validUntilUtc;
        IsUserConfirmed = isUserConfirmed;

        if (factStatus is FactStatus.ExplicitFact or FactStatus.ImportedFact && !isUserConfirmed)
        {
            Confidence = Math.Max(Confidence, .8m);
        }

        _ = now;
    }

    public static MemoryNode Rehydrate(
        Guid id,
        string title,
        string originalText,
        string summary,
        MemoryKind kind,
        FactStatus factStatus,
        MemoryScope scope,
        MemorySensitivity sensitivity,
        int importance,
        decimal confidence,
        DateTimeOffset recordedAtUtc,
        DateTimeOffset? occurredAtUtc,
        DateTimeOffset? validFromUtc,
        DateTimeOffset? validUntilUtc,
        DateTimeOffset? lastConfirmedAtUtc,
        bool isUserConfirmed,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var node = new MemoryNode(id)
        {
            Title = title,
            OriginalText = originalText,
            Summary = summary,
            Kind = kind,
            FactStatus = factStatus,
            Scope = scope,
            Sensitivity = sensitivity,
            Importance = importance,
            Confidence = confidence,
            RecordedAtUtc = recordedAtUtc,
            OccurredAtUtc = occurredAtUtc,
            ValidFromUtc = validFromUtc,
            ValidUntilUtc = validUntilUtc,
            LastConfirmedAtUtc = lastConfirmedAtUtc,
            IsUserConfirmed = isUserConfirmed
        };
        node.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return node;
    }
}

public sealed class MemoryEdge : Entity
{
    private MemoryEdge(Guid id) : base(id) { }

    public MemoryEdge(
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        decimal strength,
        decimal confidence,
        bool isUserConfirmed,
        DateTimeOffset now,
        Guid? id = null) : base(id)
    {
        if (sourceNodeId == Guid.Empty || targetNodeId == Guid.Empty)
        {
            throw new ArgumentException("Memory edge nodes are required.");
        }

        if (sourceNodeId == targetNodeId)
        {
            throw new ArgumentException("A memory cannot be linked to itself.");
        }

        SourceNodeId = sourceNodeId;
        TargetNodeId = targetNodeId;
        RelationType = relationType;
        Strength = Math.Clamp(strength, 0m, 1m);
        Confidence = Math.Clamp(confidence, 0m, 1m);
        IsUserConfirmed = isUserConfirmed;
        SetAudit(now, now, null);
    }

    public Guid SourceNodeId { get; private set; }
    public Guid TargetNodeId { get; private set; }
    public MemoryRelationType RelationType { get; private set; }
    public decimal Strength { get; private set; }
    public decimal Confidence { get; private set; }
    public bool IsUserConfirmed { get; private set; }

    public void Confirm(DateTimeOffset now)
    {
        IsUserConfirmed = true;
        Touch(now);
    }

    public static MemoryEdge Rehydrate(
        Guid id,
        Guid sourceNodeId,
        Guid targetNodeId,
        MemoryRelationType relationType,
        decimal strength,
        decimal confidence,
        bool isUserConfirmed,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc,
        DateTimeOffset? deletedAtUtc)
    {
        var edge = new MemoryEdge(id)
        {
            SourceNodeId = sourceNodeId,
            TargetNodeId = targetNodeId,
            RelationType = relationType,
            Strength = strength,
            Confidence = confidence,
            IsUserConfirmed = isUserConfirmed
        };
        edge.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return edge;
    }
}
