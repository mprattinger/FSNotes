# Implementation log – central storage on PostgreSQL

Running log for [StoragePlan.md](StoragePlan.md). Branch: `feature/postgres-storage`.

Markers:
- **❓ Question** – needs your answer; I picked a default and continued.
- **📝 Note** – decision I made or something worth knowing; no action needed unless you disagree.
- **⚠️ Issue** – found a problem that is not (fully) solved.

## Status
All four phases are implemented and were checked end to end in the browser against Postgres (Aspire AppHost).
Nothing is committed yet. The dev database was left empty after testing.

Checked in the browser:
- Journal: create, edit (updates the same entry, heading shows the date), delete (prompt shows the date), promote to a folder (the entry is removed, the note gets a `# date` heading).
- Folders: create at root and in a folder, case-insensitive duplicate check ("arbeit" vs "Arbeit"), rename, recursive delete with a content count in the prompt.
- Notes: create in a folder, "keep both" on a title clash (→ "… (2)"), edit/save, concurrency conflict (row changed in the DB while editing → message, local text kept).
- Images: pasting a 3000×1500 PNG (3.3 MB) stored 1920×960 (0.95 MB); `/images/{id}` serves it with `private, max-age=31536000, immutable`; unknown id → 404; the image is linked to the note on save.
- Search: prefix search ("bearb") finds the note by content and shows its folder path.

Automated: `tests/FSNotes.Tests` (38 tests, all passing) – domain rules, the image processor and the markdown renderer.

## Follow-up: markdown view + drag and drop
- ✅ **Markdown in view mode** via **Markdig** (`UI/Common/Markdown/MarkdownRenderer.cs`, advanced extensions: tables, task lists, auto links, …).
  - Raw HTML in a note is **not rendered** (shown as text). Links and images may only use http(s), mailto or relative URLs (`javascript:`/`data:` are removed). External links open in a new tab.
  - Styles for headings, lists, code, quotes, tables and images are in `Note.razor.css`. The app's base styles remove list bullets, so the note view adds them back.
  - Checked in the browser: pasted image shows as a picture, lists/task lists/quote/code/table render, the `<script>` text and the `javascript:` link are harmless.
- ✅ **Moving via drag and drop in the tree** (FsTree `ItemDropped`): notes and folders can be dragged; only folders accept drops. The move goes through `INoteService.MoveAsync`/`IFolderService.MoveAsync`, so a name clash or a move into its own subfolder shows a toast and the tree stays as it was.
- ✅ **Moving to the top level:** FsTree only accepts drops on items, not on empty space. As a workaround, the **NOTES header is a drop zone**: drag a nested item onto it (it gets a dashed outline, "Drop: move to top level") to move it to the root. This is a small JS module next to the component (`StorageNodeTree.razor.js`); it only watches which item the tree is dragging and does not interfere with the tree's own drag handling.
- Checked in the browser (with simulated drag events): note → folder, folder with content → folder, folder → root via the header, name clash rejected with a toast. DB verified after each step.
- ⚠️ **FsTree's "Move an item" panel is hidden.** With drag and drop enabled, FsTree always renders a keyboard alternative ("Move an item" with two dropdowns) that lists raw GUIDs and can't be switched off. I hid it with CSS in `StorageNodeTree.razor.css`. Suggestion for FlintSoft.Components: a parameter to hide it, labels without ids, and support for dropping on the root/background (then the header workaround can go).
- 📝 FsTree's status line ("Moved X to Y.") is kept for screen readers but visually hidden.
- 📝 `FsMarkdownEditor` inserts a pasted image exactly at the cursor without line breaks, so pasting right before a heading glues the image and the heading together (`![Image](…)## Heading`). Minor, library behaviour.

## Follow-up: title from the first line
- ✅ **No separate title input.** A note's title is the first non-empty line of its content, without heading markers (`# My note` → "My note"); see `Core/Features/Notes/Domain/NoteTitle.cs`. `Note.UpdateContent` sets the title, `Note.Rename` is gone, and `INoteService.CreateAsync`/`UpdateAsync` no longer take a title. The `title` column stays (tree, search, unique index).
- New notes start with `# Draft`. Save is disabled while the content has no title line, and a hint is shown.
- "Keep both" on a title clash rewrites the first line to `# Title (2)`, so the title and the content stay in sync.
- 📝 Note titles may now contain `/` (they are not file names anymore). Folder names still may not. Titles longer than 200 characters are cut.
- 📝 Existing notes whose content doesn't start with their title get a new title the next time they are saved.
- ⚠️ The "Note saved." toast covers the Edit/Cancel/Save buttons at the top right until it disappears.

## Setup
- 📝 Branch `feature/postgres-storage` created from `main` (0a7a86a).
- 📝 Run the app with the AppHost **https** profile (`dotnet run --project src/Aspire/AppHost --launch-profile https`). The http profile fails at startup unless `ASPIRE_ALLOW_UNSECURED_TRANSPORT=true` is set. The web app is then at https://localhost:7252 (http://localhost:5201 redirects there).
- 📝 `dotnet run` on the AppHost created `src/Aspire/AppHost/aspire.config.json` (Aspire CLI settings, untracked). Commit it or add it to `.gitignore`, as you prefer.
- 📝 `.claude/launch.json` has a new `fsnotes-apphost` entry (AppHost, https profile).

## Fixes outside the plan
- ⚠️→✅ **`Program.cs` never registered the database.** `builder.AddInfrastructure()` resolved to the *Core* extension (via `using FSNotes.Core.Infrastructure;`), so `AddPersistence()` never ran and the app crashed at startup once services depended on `IDbContextFactory`. It now imports `FSNotes.Web.Infrastructure`; the Core infrastructure is still added by `AddCore()`. Having two extension methods with the same name in different layers is easy to trip over again. Consider renaming one (e.g. `AddWebInfrastructure`).
- ✅ **MigrationWorker:** `AddNpgsqlDbContext<AppDbContext>` uses DbContext pooling, which does not work with the extra constructor parameters (clock, current user). It now uses `AddDbContext` + `EnrichNpgsqlDbContext`, and registers `ICurrentUser`.
- 📝 **Snake-case naming also renames the EF history table columns** (`migration_id`, `product_version`). Your dev DB had the old `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) from the empty `Initial` migration, so the worker failed. I renamed the two columns once in the dev DB (`ALTER TABLE … RENAME COLUMN`). A fresh database (e.g. on the VPS later) needs nothing.

## Deviations from the plan
- 📝 **One migration `AddStorage`** instead of one per phase (`AddJournal`, `AddFoldersAndNotes`, `AddImages`). Everything landed together on one branch, so separate migrations would only have added noise.
- 📝 **No separate `ITreeService`.** The tree comes from `IFolderService.GetTreeAsync()`.
- 📝 **Unique names are expression indexes in raw SQL** in the migration: `(user_id, parent_id, lower(name)) NULLS NOT DISTINCT` for folders, `(user_id, folder_id, lower(title)) NULLS NOT DISTINCT` for notes. EF can't model them, so they exist only in the migration, not in the model snapshot. `NULLS NOT DISTINCT` needs PostgreSQL 15+ (dev runs 18).
- 📝 **`IImageStore.PutAsync` takes the key from the caller.** The image service creates the key, writes the bytes, then saves the metadata. If saving the metadata fails, it deletes the bytes again. The store does not take part in the EF transaction, so this is the pattern a future S3/Blob store needs anyway.
- 📝 **Search** is prefix full-text (`word:*` with config `simple`) **or** `ILIKE` on the title. The `pg_trgm` index speeds up the `ILIKE`, but there is no typo-tolerant ("fuzzy") similarity search yet. Easy to add later with `similarity()` / `%`.
- 📝 **Tests:** one project `tests/FSNotes.Tests` (domain + image processor) instead of `FSNotes.Core.Tests`. There are **no service tests against a real Postgres yet** (Testcontainers/`Aspire.Hosting.Testing`). The unique indexes, query filter, xmin concurrency and the promote transaction were checked manually in the browser and DB instead.

## UI behaviour worth knowing
- 📝 Navigating from `/notes/{id}` to `/notes/new` reuses the page instance. Blazor keeps route parameters that are not supplied, and the query-string provider sends the old parameters once more. Both caused the new-note page to show the previous note. `Note.razor` now clears `Id`/`Folder` in `SetParametersAsync` and drops stale loads (load counter).
- 📝 On a concurrency conflict on the note page, the user's text stays in the editor (they can copy it), and Cancel loads the latest version. On the journal, the editor is reset and the list reloaded.
- 📝 Deleting a folder while a note page is open navigates to the journal page, because the open note may have been inside it.
- 📝 Promote with a title clash: the overwrite/keep-both question is asked after the first attempt fails. That's a second round trip but no race.

## Open issues
- ⚠️ **Orphaned images.** Images stay in the DB when the note is deleted (FK sets `note_id` to NULL), when their markdown is removed from a note, or when a draft is never saved. The plan's cleanup job (delete images with `note_id IS NULL` older than N days, plus their bytes via `IImageStore`) is not built yet.
- ⚠️ **`FsYesNoModal` shows no title** – the `title` argument of `Open(title, text)` isn't rendered (FlintSoft.Components). The prompts still read fine because the text is self-explanatory.
- ⚠️ **Context-menu clicks are sometimes swallowed.** Right after a `FsContextMenu` opens, the first click on "Neuer Ordner" occasionally does nothing (seen several times while testing). It's probably in FlintSoft.Components.
- 📝 **EXIF orientation is not applied** when shrinking JPEGs. Phone photos taken in portrait may show rotated.
- 📝 **Linux/Docker:** SkiaSharp needs `SkiaSharp.NativeAssets.Linux.NoDependencies` in the web image. Add it when you build the compose setup.
- 📝 **MAUI app (v2):** it references `FSNotes.UI`, whose pages now inject `IJournalService`, `IFolderService`, `INoteService` and `IImageService`. The MAUI app registers none of them. That's expected until the v2 HTTP client exists, but the MAUI app will fail at runtime when it opens those pages. It was not built as part of this work (Android/iOS/Windows targets).
- 📝 Minor: the "Ordner Name" field label in the folder dialog overlaps its text when the field is empty and unfocused, and the build reports `BL0012` for `StateHasChanged` in `JournalEditor.Reset` (it's needed there, because the page calls `Reset` from outside an event).

## Questions
- ❓ None blocking. Two choices I made that you might want differently:
  1. The title of a promoted note is `yyyy-MM-dd HH:mm` (with a colon; it's no longer a file name, so `:` is allowed). The old file-based version used `HH-mm`.
  2. Folder names and note titles are compared **case-insensitively** for uniqueness ("Arbeit" and "arbeit" can't coexist in the same folder).
