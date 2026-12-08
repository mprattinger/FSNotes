using FSNotes.Core.Common.Abstractions;
using FSNotes.Core.Common.Errors;
using FSNotes.Core.Features.Folders.Domain;
using FSNotes.Core.Features.Images.Domain;
using FSNotes.Core.Features.Journal.Domain;
using FSNotes.Core.Features.Notes.Domain;

namespace FSNotes.Tests;

public class NameRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a\b")]
    [InlineData("a\nb")]
    public void Invalid_names_are_rejected(string? name)
    {
        Assert.Throws<DomainException>(() => NameRules.Validate(name, "name"));
    }

    [Fact]
    public void Too_long_names_are_rejected()
    {
        Assert.Throws<DomainException>(() => NameRules.Validate(new string('x', NameRules.MaxLength + 1), "name"));
    }

    [Fact]
    public void Names_are_trimmed()
    {
        Assert.Equal("Work", NameRules.Validate("  Work  ", "name"));
    }

    [Fact]
    public void Dates_with_colons_are_valid_names()
    {
        //Promoted journal entries are named after their date and time
        Assert.Equal("2026-12-07 10:12", NameRules.Validate("2026-12-07 10:12", "title"));
    }
}

public class JournalEntryTests
{
    [Fact]
    public void Create_keeps_the_text()
    {
        var entry = JournalEntry.Create("hello\nworld");
        Assert.Equal("hello\nworld", entry.Text);
        Assert.NotEqual(Guid.Empty, entry.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \n ")]
    public void Empty_text_is_rejected(string? text)
    {
        Assert.Throws<DomainException>(() => JournalEntry.Create(text));
        Assert.Throws<DomainException>(() => JournalEntry.Create("x").UpdateText(text));
    }

    [Fact]
    public void Update_keeps_the_id()
    {
        var entry = JournalEntry.Create("first");
        var id = entry.Id;

        entry.UpdateText("second");

        Assert.Equal(id, entry.Id);
        Assert.Equal("second", entry.Text);
    }
}

public class FolderTests
{
    [Fact]
    public void A_folder_cannot_be_its_own_parent()
    {
        var folder = Folder.Create("Work", null);
        Assert.Throws<DomainException>(() => folder.MoveTo(folder.Id));
    }

    [Fact]
    public void Rename_validates()
    {
        var folder = Folder.Create("Work", null);
        Assert.Throws<DomainException>(() => folder.Rename(" "));
        Assert.Equal("Work", folder.Name);
    }
}

public class NoteTests
{
    [Fact]
    public void Title_comes_from_the_first_line()
    {
        var note = Note.Create(null, "# My note\n\nText");
        Assert.Equal("My note", note.Title);
        Assert.Null(note.FolderId);

        note.UpdateContent("# Renamed\n\nText");
        Assert.Equal("Renamed", note.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n\n")]
    [InlineData("#\n\nText")]
    public void Content_without_a_title_is_rejected(string? content)
    {
        Assert.Throws<DomainException>(() => Note.Create(null, content));
    }

    [Fact]
    public void Failed_update_keeps_the_note_unchanged()
    {
        var note = Note.Create(null, "# A");
        Assert.Throws<DomainException>(() => note.UpdateContent(""));
        Assert.Equal("A", note.Title);
        Assert.Equal("# A", note.Content);
    }
}

public class NoteTitleTests
{
    [Theory]
    [InlineData("# Title", "Title")]
    [InlineData("\n\n  # Title  \nmore", "Title")]
    [InlineData("## Sub", "Sub")]
    [InlineData("# Closed #", "Closed")]
    [InlineData("# A/B testing", "A/B testing")]
    [InlineData("Plain first line\n# Heading", "Plain first line")]
    [InlineData("\r\n# Windows\r\nText", "Windows")]
    [InlineData("#hashtag", "#hashtag")]
    [InlineData("#", "")]
    [InlineData("", "")]
    public void First_line_without_heading_markers(string content, string expected)
    {
        Assert.Equal(expected, NoteTitle.FromContent(content));
    }

    [Fact]
    public void Long_titles_are_cut()
    {
        Assert.Equal(NameRules.MaxLength, NoteTitle.FromContent("# " + new string('x', 300)).Length);
    }

    [Fact]
    public void Draft_content_has_a_title()
    {
        Assert.Equal("Draft", NoteTitle.FromContent(NoteTitle.DraftContent));
    }

    [Theory]
    [InlineData("# Title\n\nText", "# Title (2)\n\nText")]
    [InlineData("\n## Title\r\nText", "\n# Title (2)\r\nText")]
    [InlineData("", "# Title (2)\n\n")]
    public void Replace_changes_only_the_title_line(string content, string expected)
    {
        Assert.Equal(expected, NoteTitle.Replace(content, "Title (2)"));
    }
}

public class ImageTests
{
    [Fact]
    public void Too_large_images_are_rejected()
    {
        Assert.Throws<DomainException>(() => Image.Create(Guid.NewGuid(), "image/png", 10, 10, 2001, 2000, "key"));
    }

    [Fact]
    public void Empty_images_are_rejected()
    {
        Assert.Throws<DomainException>(() => Image.Create(Guid.NewGuid(), "image/png", 10, 10, 0, 2000, "key"));
    }

    [Fact]
    public void Images_start_unattached()
    {
        var image = Image.Create(Guid.NewGuid(), "image/png", 10, 10, 100, 2000, "key");
        Assert.Null(image.NoteId);

        var noteId = Guid.NewGuid();
        image.AttachTo(noteId);
        Assert.Equal(noteId, image.NoteId);
    }
}
