# Journal on the home page – implementation plan

## Goal
Make `/` a journal page instead of the note editor:

1. **Entry section (top):** a plain-text area and Save/Cancel buttons. Entries have **no title**; they are identified by their creation date and time.
2. **Entry list (below):** every journal entry, newest first, each with **Edit**, **Promote to note** and **Delete**.
   - **Edit** loads the entry into the entry section. Saving then updates that entry instead of creating a new one.
   - **Delete** asks for confirmation, then removes the entry.
   - **Promote** asks for a target folder with the existing `FolderSelector`, writes the entry as a `.md` note into that folder and removes the journal entry.

All journal entries are stored in a single JSON file (an array of entries) next to the notes. Entries are plain text only.

## Current state (what this builds on)
- `src/UI/Features/Home/HomePage.razor` is the **note editor** today, routed at `/` and `/{note}`. It contains the only working save logic (`SaveNote`, temp-image renaming).
- `src/UI/Features/Notes/Pages/Note.razor` (`/notes/{file}`) is the newer note page. The tree already links there, but its `SaveNote()` is still empty.
- `StorageService` (Web) stores notes under `wwwroot/notes_root/notes` and images under `notes_root/assets/images`. It only indexes `*.md`, so JSON files elsewhere will not show up in the tree.
- `FolderSelector.PickFolderAsync()` returns a `FolderResult` union (`string` | `FsCloseReason`). The string is a path **relative** to the notes root. A new subfolder name gets appended, but the folder is **not created**.
- FlintSoft.Components 2.0.35 already provides everything needed: `FsPanel`, `FsText`, `FsTextArea`, `FsButton`, `FsButtonRow`, `FsContextMenu`, `FsModal`, `FsYesNoModal`, `FsToastService`/`FsToastHost`, `FsAdorner`. No `FsToastHost` is in the layout yet.

## Design decisions
| Topic | Decision |
|---|---|
| Storage location | `wwwroot/notes_root/journal/journal.json` (sibling of `notes/`, so the note tree is unaffected) |
| File layout | **One file** holding a JSON array of all entries. Every save/delete reads the array, changes it and writes the whole file back |
| Model | `JournalEntry { Guid Id; string Text; DateTimeOffset CreatedAt; DateTimeOffset UpdatedAt; string User; }` |
| JSON shape | snake_case properties: `id`, `text`, `created_at`, `updated_at`, `user` (`JsonNamingPolicy.SnakeCaseLower`) |
| User | Always `"local"` until there is user management. It comes from one place (`IJournalService` implementation constant / later a current-user service), so swapping it later touches a single line |
| Serialization | `System.Text.Json`, indented; write to `journal.json.tmp` then `File.Move(..., overwrite: true)` so a crash never leaves a half-written file |
| Concurrency | Because all entries share one file, read-modify-write is guarded by a `SemaphoreSlim(1,1)`. The service is registered as a **singleton** (or the semaphore is `static`) so two browser circuits cannot overwrite each other's changes |
| Text | Plain text only (`FsTextArea`), no markdown editor and no image paste |
| Name | No title. An entry is shown and identified as `yyyy-MM-dd HH:mm` of its creation time (`DisplayName`, not stored in JSON) |
| Promote = move | The note is created and the journal entry is deleted afterwards (only if the note write succeeded) |
| Promoted note | File name `yyyy-MM-dd HH-mm.md` (':' is not allowed in file names), content `# yyyy-MM-dd HH:mm` + blank line + the entry text |
| List UI | One `FsPanel` card per entry (`Title` = date and time, `HeaderActions` = buttons) instead of `FsTable`; entries are prose and cards read better and already stack on mobile |
| Confirmations | `FsYesNoModal` for delete, for discarding unsaved edits, and for overwriting an existing note on promote |
| Feedback | `FsToastService` (add one `<FsToastHost />` to `MainLayout`) |

## Steps

### 1. Move the note editor off `/` (prerequisite)
`/` must be free for the journal, but today it is the only place where a new note can be saved.
- Port the save logic from `HomePage.razor` (`SaveNote`, `GetImagesFromMarkdown`, `IsTempImage`, image renaming, navigation) into `Notes/Pages/Note.razor` and finish its `SaveNote()`. Make it use the selected folder: the current code ignores the result of `PickFolderAsync()`.
- Remove the `@page "/{note}"` route. After saving, navigate to `/notes/{escapedFullPath}` instead.
- Optionally extract the markdown/image helpers into a small static `NoteImageHelper` in `Features/Notes`, so the journal promote can reuse the file-name sanitizing.

### 2. Journal domain + service contract (UI project)
New folder `src/UI/Features/Journal/`:
- `Models/JournalEntry.cs` – the class above (`Id`, `Text`, `CreatedAt`, `UpdatedAt`, `User`).
- `Services/IJournalService.cs`:
  ```csharp
  Task<IReadOnlyList<JournalEntry>> GetAllAsync(CancellationToken ct = default); // newest first
  Task<JournalEntry?> GetAsync(Guid id, CancellationToken ct = default);
  Task<JournalEntry> SaveAsync(JournalEntry entry, CancellationToken ct = default); // create if Id == Guid.Empty, else update
  Task DeleteAsync(Guid id, CancellationToken ct = default);
  ```
  This keeps the same split as Storage (interface in UI, implementation in Web), so the MAUI app can provide its own later.

### 3. Journal service implementation (Web project)
`src/Web/Features/Journal/Services/JournalService.cs` + `Extensions.cs` (`AddJournal()`), registered in `Web/Features/Extensions.cs` as a **singleton** (see Concurrency).
- File: `Path.Combine(env.WebRootPath, "notes_root", "journal", "journal.json")`; `Directory.CreateDirectory` for the folder in the ctor. A missing file means "no entries".
- Private helpers `ReadAllAsync()` (deserialize `List<JournalEntry>`; empty list if the file is missing) and `WriteAllAsync(list)` (tmp file + `File.Move`).
- If the file cannot be parsed, do **not** overwrite it: copy it to `journal.corrupt-{timestamp}.json`, log an error, and throw, so no entries are silently lost.
- `GetAllAsync`: read, order by `CreatedAt` desc.
- `SaveAsync` (under the lock): new entry (`Id == Guid.Empty`) → new `Guid`, `CreatedAt = UpdatedAt = now`, `User = "local"`, append. Existing → replace `Text`, set `UpdatedAt`, keep `CreatedAt`/`User`. Write the whole array back.
- `DeleteAsync` (under the lock): remove by id, write back.

Example `journal.json`:
```json
[
  {
    "id": "3f2b6c1e-8a0d-4c55-9a51-2b7f0e9d1c11",
    "text": "Plain text entry…",
    "created_at": "2026-12-06T08:15:00+01:00",
    "updated_at": "2026-12-06T08:20:00+01:00",
    "user": "local"
  }
]
```
- Note: `notes_root` is under `wwwroot`, so these files are publicly served as static files. That already applies to the notes. Moving all storage out of `wwwroot` is a separate topic, but keep the path in one constant so it is easy to change.

### 4. Promote support in storage
Promoting needs a few things `IStorageService` / `FolderSelector` do not cover cleanly today:
- **Absolute folder path:** add `string ResolveFolder(string relativePath)` to `IStorageService` (returns `GetRootPath` for empty, otherwise `Path.Combine(root, relative)`, and `Directory.CreateDirectory` so a new folder picked in `FolderSelector` actually exists). Alternatively make `FolderSelector` return the full path, but other callers already expect the relative form.
- **File-safe note name:** the creation date and time as `yyyy-MM-dd HH-mm`, run through `NoteNames.ToFileName`.
- **Collision check:** `CreateNote` silently overwrites a note with the same name in the same folder. Before creating, check `File.Exists(Path.Combine(folder, name + ".md"))`. If it exists, ask with `FsYesNoModal` ("Overwrite?"). On No, append ` (2)`, ` (3)`, … .
- Note content: `# yyyy-MM-dd HH:mm`, a blank line, then the journal text (plain text is valid markdown).

### 5. Journal UI components
`src/UI/Features/Journal/Components/`:
- **`JournalEditor.razor`** – the entry section.
  - `FsPanel Title="Journal" Badge="@(editing ? "EDITING" : "NEW")"` (the title shows the entry's date while editing) with only `FsTextArea Label="Entry" Rows="8" UpdateOnInput="true"`.
  - Footer: `FsButton Secondary` *Cancel* (visible while editing or dirty), `FsButton Primary` *Save* / *Update*, disabled while content is empty or saving.
  - Public API: `Task LoadAsync(JournalEntry entry)` (called by the page for Edit), `bool IsDirty`. Raises `EventCallback<JournalEntry> OnSaved`.
- **`JournalEntryCard.razor`** – one list item.
  - `FsPanel Title="@entry.DisplayName"`.
  - Body: content with `white-space: pre-wrap`, clamped to ~6 lines with a "Show more" toggle.
  - `HeaderActions`: compact `FsButton`s *Edit*, *To note*, *Delete* (`FsAppearance.Danger`). On narrow screens, collapse them into an `FsContextMenu` with an `Ellipsis` icon.
  - Raises `OnEdit`, `OnPromote`, `OnDelete` callbacks. The card has no service logic.
- **`JournalList.razor`** – renders the cards, an empty state ("No journal entries yet") and an `FsAdorner` while loading. The currently edited entry gets a highlight class.

### 6. Home page
Rewrite `src/UI/Features/Home/HomePage.razor` (`@page "/"` only):
- Inject `IJournalService`, `IStorageService`, `FsToastService`, cascading `ApplicationContext`.
- Contains `<JournalEditor>`, `<JournalList>`, one `<FsYesNoModal>` and the existing `<FolderSelector>`.
- Flows:
  - **Save:** `SaveAsync` → reload list → reset editor → toast "Saved".
  - **Edit:** if the editor is dirty, confirm "Discard current changes?"; then `editor.LoadAsync(entry)` and scroll to the top.
  - **Delete:** confirm "Delete the entry from {date}?" → `DeleteAsync` → if it was the entry being edited, reset the editor → reload → toast.
  - **Promote:** `folderSelector.PickFolderAsync()` → on cancel (`FsCloseReason`) stop → `ResolveFolder` → sanitize name → collision check → `StorageService.CreateNote(name, folder, content)` → `JournalService.DeleteAsync(id)` → `Context.NotifyStorageUpdated()` (refreshes the tree) → toast with the note name. Optionally navigate to `/notes/{path}`. Default: stay on the journal, because the user is probably processing several entries.
- Update `HomePage.razor.css`: two stacked sections, max-width as today, card list with `gap: 1rem`, textarea font matching the editor.

### 7. Layout touch-ups
- Add `<FsToastHost />` to `MainLayout.razor`.
- Optionally add a "Journal" link/label above the tree in the sidebar (the brand already links to `/`).

### 8. Verification
- Manual run (`.claude/launch.json` / `FSNotes.Web`):
  - Create, edit, cancel an edit, delete with and without confirming.
  - Promote to the root folder, to an existing folder and to a new folder created inside `FolderSelector`. Check that the `.md` file exists, the tree refreshes and the JSON file is gone.
  - Promote two entries from the same minute (name clash → overwrite or "(2)").
  - Restart the app: entries persist and the order is correct.
  - Check the narrow viewport and the dark theme.
- Quick unit tests for `JournalService` (save/update/delete/ordering/corrupt file) if a test project is added. There is none yet.

## Files touched
New:
- `src/UI/Features/Journal/Models/JournalEntry.cs`
- `src/UI/Features/Journal/Services/IJournalService.cs`
- `src/UI/Features/Journal/Components/JournalEditor.razor(.css)`
- `src/UI/Features/Journal/Components/JournalEntryCard.razor(.css)`
- `src/UI/Features/Journal/Components/JournalList.razor(.css)`
- `src/Web/Features/Journal/Services/JournalService.cs`
- `src/Web/Features/Journal/Extensions.cs`

Changed:
- `src/UI/Features/Home/HomePage.razor(.css)` – rewritten as the journal page
- `src/UI/Features/Notes/Pages/Note.razor` – takes over note creation/saving
- `src/UI/Features/Storage/Services/IStorageService.cs`, `src/Web/Features/Storage/Services/StorageService.cs` – `ResolveFolder`
- `src/UI/Common/Layout/MainLayout.razor` – `FsToastHost`
- `src/Web/Features/Extensions.cs` – `AddJournal()`

## Decisions (confirmed)
1. Promoting **deletes** the journal entry.
2. The promoted note is named after the entry's date and time and starts with it as `#` heading.
3. Journal entries stay **plain text only**.
4. Journal entries have **no title**; date and time identify them.
5. Storage is a **single JSON array** (`id`, `text`, `created_at`, `updated_at`, `user`), with `user = "local"` until user management exists.
