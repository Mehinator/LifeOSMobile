using LifeOS.Domain.Common;

namespace LifeOS.Domain.Entities;

public sealed class NoteItem : Entity
{
    private NoteItem(Guid id) : base(id) { }

    public NoteItem(string title, string content, DateTimeOffset now, Guid? id = null) : base(id)
    {
        Title = string.IsNullOrWhiteSpace(title) ? "Note" : title.Trim();
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Note content is required.", nameof(content));
        Content = content.Trim();
        SetAudit(now, now, null);
    }

    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;

    public void Edit(string title, string content, DateTimeOffset now)
    {
        Title = string.IsNullOrWhiteSpace(title) ? "Note" : title.Trim();
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Note content is required.", nameof(content));
        Content = content.Trim();
        Touch(now);
    }

    public static NoteItem Rehydrate(Guid id, string title, string content, DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc, DateTimeOffset? deletedAtUtc)
    {
        var note = new NoteItem(id) { Title = title, Content = content };
        note.SetAudit(createdAtUtc, updatedAtUtc, deletedAtUtc);
        return note;
    }
}
