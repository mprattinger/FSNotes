using FSNotes.Core.Common.Domains;
using FSNotes.Core.Features.Storage.Models;

namespace FSNotes.Core.Features.Storage.Interfaces;

public interface IStorageService
{
    StorageNode RootTree { get; }
    string GetRootPath { get; }

    string GetDraftNote(string parent = "");
    void CreateFolder(string name, string parent = "");
    string GetNote(string note, string path);

    /// <summary>
    /// Creates a new Note
    /// </summary>
    /// <param name="name">Name of the Note</param>
    /// <param name="folder">Folder where the note should be stored. If empty store it in the root</param>
    /// <param name="content">Markdown string with the note content</param>
    /// <returns>Fullpath to the note</returns>
    string CreateNote(string name, string folder = "", string content = "");
    void RenameNote(string note, string newName);
    void MoveNote(string note, string parent);
    void MoveFolder(string folder, string parent);
    void DeleteNote(string note);
    void DeleteFolder(string folder);
    //string StoreImage(string? name, MemoryStream image);
    Task<string> StoreImageAsync(string? name, MemoryStream image, CancellationToken cancellationToken = default);
    Task<string> MoveImageAsync(string? name, string? newName, CancellationToken cancellationToken = default);
    StorageSearchResult? FolderExists(string folder);
    StorageSearchResult? NoteExists(string note);
    IEnumerable<StorageSearchResult> Search(string searchTerm);

    /// <summary>
    /// Turns a folder path relative to the notes root (as returned by the FolderSelector) into a full path
    /// and makes sure the folder exists. Empty resolves to the notes root.
    /// </summary>
    string ResolveFolder(string relativePath);

    /// <summary>
    /// True if a note with exactly this name exists directly in the given folder (full path).
    /// </summary>
    bool NoteExistsInFolder(string name, string folder);

    void Refresh();
}
