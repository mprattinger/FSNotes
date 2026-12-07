# Central storage on PostgreSQL – implementation plan

## Goal
Move all content (folders, notes, journal entries, images) from the `wwwroot/notes_root` folder into the Aspire-managed PostgreSQL database, so the web app and the MAUI app work on the same data.

- **v1 (this plan): the web app.** The MAUI app, the HTTP API and sign-in are **v2** (see backlog).
- The **Web project is the only thing that talks to Postgres**. Blazor Server pages use the services in-process. The contracts are designed so the v2 MAUI app can later implement the same interfaces over HTTP (always online, no local database, no sync).
- Everything is addressed by **ids**, never by file paths.
- **Fresh start:** existing files in `wwwroot/notes_root` are **not imported**. The folder is removed once phase 2 is done.

## Where we are (main @ 0a7a86a)
**Already in place**
- Aspire AppHost with Postgres (persistent volume, pgAdmin), database `notesdb`, a `MigrationWorker` that runs EF migrations before `web` starts, and a Docker Compose environment.
- `FSNotes.Core` with DDD base types:
  - `Entity` (Guid `Id`, `UserId`, `CreatedAt`, `UpdatedAt`), `AggregateRoot`, `ValueObject`.
  - `ConcurrencyException` and `IDateTimeProvider`.
- `AppDbContext`:
  - Stamps `CreatedAt`/`UpdatedAt` in `SaveChangesAsync` and translates concurrency errors.
  - Registered as a scoped `IDbContextFactory`.
  - Has no `DbSet`s or configurations yet, and the `Initial` migration is empty.

**Still file based / path based**
- `StorageService` + `IStorageService` (files under `wwwroot/notes_root/notes`).
- The tree, the note page (`/notes/{file}`), `FolderSelector` and `AskForFolder` all pass **Windows paths** around.
- `JournalService` still writes `journal.json`.
- The `StorageNode` aggregate is a path/tree view model (`FullPath`, `IsFile`, `Level`, `Children`), not a domain object.

**Regressions in the journal after the restructuring** (fixed in phase 1, because that phase replaces this code anyway)
- **Edit makes a duplicate:** `JournalEditor.Save` creates `new JournalEntity(text)`, so the id is lost and Edit/Update creates a new entry. `JournalService.Copy` also creates a new id.
- **Wrong labels:** the card title, the editor heading, the delete prompt and the promoted note heading show `entry.Text` where the date and time should be.
- **Leaking domain objects:** UI components bind directly to the domain entity, which has a public `Text` setter.

## Architecture decisions
| Topic | Decision |
|---|---|
| Layers | **Core** = domain (aggregates, invariants) + application contracts (service interfaces, DTOs, commands). **Web** = infrastructure (EF Core, image store), the service implementations and the HTTP API. **UI** = Razor components that only know the Core interfaces and DTOs. **App (MAUI)** = HTTP implementations of the same interfaces |
| Core layout | Per feature, matching UI/Web: `Core/Features/{Folders,Notes,Journal,Images}/{Domain,Contracts}`. `Common/` keeps only the shared base types. `IJournalService` moves from `Common/Interfaces` into its feature |
| UI ↔ domain | The UI never gets aggregates, only immutable DTO records (`JournalEntryDto`, `NoteDto`, `TreeNodeDto`, …). Aggregates stay inside the Web/infrastructure layer. This also makes the same contracts work over HTTP for MAUI |
| DbContext usage | One short-lived context per operation via `IDbContextFactory<AppDbContext>` (already registered). This is the right pattern for Blazor Server circuits |
| Ids | `Guid.CreateVersion7()` (already used) – time-ordered, good for B-tree indexes |
| User | `ICurrentUser` in Core. The web implementation returns `"local"` until there is authentication. `AppDbContext` stamps `UserId` on added entities (replacing the commented-out tenant code) and applies a **global query filter** `UserId == currentUser`. Adding real authentication later only changes `ICurrentUser` |
| Concurrency | Every aggregate gets a `uint Version` mapped to Postgres `xmin` (`IsRowVersion()`). DTOs carry the version; updates send it back. A `ConcurrencyException` becomes "This note was changed on another device – reload?" in the UI |
| Time | **`IDateTimeProvider` is the only source of date and time**, everywhere: no `DateTime.Now`, `DateTimeOffset.Now` or `ToLocalTime()` in domain, services or UI. It gives the same time to every caller. Stored values are UTC (`timestamptz`). For display, `IDateTimeProvider` converts UTC into the **server's time zone** (`TimeZoneInfo.Local`). Journal names like `2026-12-07 10:03` come from this. |
| Root folder | `notes.folder_id` / `folders.parent_id` are **nullable**; `null` = root. No artificial root row per user |
| Note titles | **Unique per folder and user** (decided). Unique index on `(user_id, folder_id, lower(title))`, with root handled via `NULLS NOT DISTINCT`. Promote keeps its "overwrite / keep both (2)" question |
| Images | **Stored in the database for now, behind an `IImageStore` abstraction** so they can move to a storage service (MinIO/S3, Azure Blob) later without touching the domain, the UI or any note. Metadata lives in `images` with a `storage_key`; the first store implementation (`DatabaseImageStore`) keeps the bytes in a separate 1:1 table `image_contents`, so listing or linking images never loads the bytes. **Images are shrunk on upload** to keep the blobs small (see phase 3). Notes only ever reference `/images/{id}` – never a storage location – so switching the store later is a data copy, not a content change |

## Data model (first migration set)
```
folders          id uuid pk, user_id text, parent_id uuid null → folders(id) on delete restrict,
                 name text, created_at, updated_at, xmin
                 unique (user_id, parent_id, lower(name)) nulls not distinct

notes            id uuid pk, user_id text, folder_id uuid null → folders(id) on delete restrict,
                 title text, content text, created_at, updated_at, xmin,
                 search tsvector generated (title + content), GIN index (phase 4)
                 unique (user_id, folder_id, lower(title)) nulls not distinct

journal_entries  id uuid pk, user_id text, text text, created_at, updated_at, xmin
                 index (user_id, created_at desc)

images           id uuid pk, user_id text, note_id uuid null → notes(id) on delete set null,
                 content_type text, width int, height int, size_bytes int,
                 storage_key text, created_at, updated_at

image_contents   storage_key text pk, data bytea          -- only used by DatabaseImageStore
```
Deleting a folder that still contains notes or subfolders is blocked (`restrict`). The UI asks first and deletes the contents explicitly (domain service), so nothing disappears silently.

## Domain (Core)
- **`Folder`** (aggregate): `Create(name, parentId)`, `Rename(name)`, `MoveTo(parentId)`.
  - Name rules: not empty, trimmed, max length, no `/` or `\`.
  - Uniqueness and "can't move into its own subtree" need data, so a `FolderPolicy`/domain service checks them before saving. The unique index is the final safety net.
- **`Note`** (aggregate): `Create(title, folderId, content)`, `Rename`, `UpdateContent`, `MoveTo(folderId)`. Content is plain markdown.
- **`JournalEntry`** (aggregate, renamed from `JournalEntity`): `Create(text)`, `UpdateText(text)` (not empty). The display name is the **date and time** of `CreatedAt`, formatted through `IDateTimeProvider`. It's not stored.
- **`Image`** (aggregate): `Create(contentType, width, height, sizeBytes, storageKey)`, `AttachTo(noteId)`. Enforces the size limit after shrinking. It never holds the bytes itself; those belong to the `IImageStore`.
- **Promote journal → note** is an application-level use case across two aggregates: `IJournalService.PromoteToNoteAsync(entryId, folderId, conflictResolution)`. It creates the note (`# {date}` heading + text) and deletes the entry in **one `SaveChangesAsync` = one transaction**. Today these are two independent file operations.

## Application contracts (Core)
```csharp
ITreeService     Task<IReadOnlyList<TreeNodeDto>> GetTreeAsync(ct)        // folders + note titles, built in memory
IFolderService   CreateAsync(name, parentId) / RenameAsync / MoveAsync / DeleteAsync(id, recursive)
INoteService     GetAsync(id) → NoteDto (incl. Version) / CreateAsync(title, folderId, content)
                 UpdateAsync(id, title, content, version) / MoveAsync / DeleteAsync
                 ExistsInFolderAsync(title, folderId) / SearchAsync(term)
IJournalService  GetAllAsync / CreateAsync(text) / UpdateAsync(id, text, version) / DeleteAsync
                 PromoteToNoteAsync(id, folderId, NoteConflict.Overwrite | KeepBoth)
IImageService    UploadAsync(stream, contentType) → ImageRefDto(id, url) / OpenReadAsync(id)

// Infrastructure port, implemented in Web – the only place that knows where bytes live
IImageStore      Task<string> PutAsync(Stream data, string contentType, ct)   // returns storage key
                 Task<Stream> OpenReadAsync(string storageKey, ct)
                 Task DeleteAsync(string storageKey, ct)
```
`IImageService` (application) = process image → `IImageStore.PutAsync` → save `Image` row. Moving to MinIO/S3 later = add `S3ImageStore`, switch the registration, and run a one-time copy of `image_contents` into the bucket (keys stay the same).
All results are DTO records; errors are typed (`NotFound`, `NameConflict`, `ConcurrencyException`) so the UI can show proper messages.

## Phases
Each phase ends with a working app and its own EF migration.

### Phase 1 – Persistence foundation + journal on Postgres
Smallest end-to-end slice. It proves the domain → EF → Aspire → UI path.
1. `ICurrentUser` (+ `"local"` implementation), `UserId` stamping and a global query filter in `AppDbContext`.
2. `Version`/`xmin` on `Entity`. `IEntityTypeConfiguration`s in `Infrastructure/Persistence/Configurations` (the folder already exists).
3. `JournalEntry` aggregate, `JournalEntryDto`, `IJournalService` (without promote for now), and an EF implementation using `IDbContextFactory`. Remove the JSON implementation. Migration `AddJournal`.
4. Extend `IDateTimeProvider` for display in the server's time zone: `LocalNow` and `ToLocal(utc)` (both via `TimeZoneInfo.Local`). Replace every `DateTime.Now`, `DateTimeOffset.Now` and `ToLocalTime()` in the code with it.
5. Fix the journal UI against the DTO:
   - **Edit updates the existing entry:** the editor keeps the entry's id and version, and Update calls `UpdateAsync(id, text, version)`. Only Save on a new entry creates one.
   - Card title, editor heading ("Journal · {date}") and delete prompt show the **date and time**, not the text.
6. Show the concurrency message when an update hits a stale version.

### Phase 2 – Folders and notes by id
The biggest phase. It removes all path handling.
1. `Folder` and `Note` aggregates, configurations, migration `AddFoldersAndNotes`.
2. `ITreeService`, `IFolderService`, `INoteService` (EF implementations).
3. UI:
   - **Routes:** `/notes/{id:guid}` for an existing note, `/notes/new?folder={id}` for a new one (no `folder` = root). The tree still decides what opens.
   - **Tree, `FolderSelector`, `AskForFolder`:** work with `TreeNodeDto`. `FolderSelector` returns a folder **id** (or root) instead of a relative path, and creating a new folder inside the picker really creates it.
   - **Note page:** load/save through `INoteService`. Renaming a note is now a real rename, instead of writing a second file and leaving the old one.
   - **Promote:** `PromoteToNoteAsync` (one transaction). The name-clash question stays.
4. Remove `StorageService`, `IStorageService`, the `StorageNode` "aggregate", `ResolveFolder`, `NoteExistsInFolder` and `NoteNames` (title validation moves into the domain).
5. Delete `wwwroot/notes_root` (fresh start, no import) and the `wwwroot\notes` entries in `FSNotes.Web.csproj`.

### Phase 3 – Images (stored in the database, shrunk on upload)
1. `Image` aggregate, `IImageStore` + `DatabaseImageStore`, `images` + `image_contents` tables, migration `AddImages`.
2. **Shrinking on upload** (`IImageProcessor` in Web):
   - Scale down so the longer side is at most **1920 px** (screenshots stay readable; smaller images are not enlarged).
   - Re-encode: screenshots and images with transparency → **PNG**, photos → **JPEG quality ~85**. WebP is smaller still but some markdown viewers/exports handle it worse, so not by default.
   - After processing, reject anything still above **2 MB** with a clear message.
   - All three values are configurable (`Images:MaxDimension`, `Images:JpegQuality`, `Images:MaxBytes`).
   - Library: **SkiaSharp** (MIT). SixLabors.ImageSharp is easier to use but has its own commercial licence terms, so it's only an alternative if its licence fits.
3. `GET /images/{id}`: returns the bytes with content type and long-lived caching headers (images never change; a new paste is a new id). It's user-filtered.
4. Paste in the editor:
   - The image is processed and stored, and the editor inserts `/images/{id}`.
   - On note save, every image id referenced in the markdown is linked to the note.
   - The draft-GUID-then-rename logic in `Note.razor` goes away.
5. Orphan cleanup (images never linked to a note after N days) as a background job. It can come later.

### Phase 4 – Search
- Generated `tsvector` column (configuration `simple` – notes are mixed German/English) + GIN index; `pg_trgm` for typo-tolerant title matches.
- `INoteService.SearchAsync`, plus a search box above the tree.

## Scope: dev PC only
v1 runs only on the development PC through the Aspire AppHost. Hosting (VPS, NGINX, existing Postgres, Docker Compose file) is set up separately later and is **not part of this plan**. No authentication in v1.

## Backlog – v2: API, authentication, MAUI client
Not part of v1. Kept here so the v1 contracts stay compatible with it.
1. **Authentication with Microsoft Entra ID**, for both the web app and the API (Microsoft.Identity.Web).
   - Web app: OpenID Connect sign-in. API: bearer tokens, used by the MAUI app (MSAL).
   - `ICurrentUser` then returns the Entra user id (the `oid` claim). Data created as `"local"` during v1 gets re-assigned to that user once.
   - Required before the app is deployed anywhere reachable from outside.
2. Minimal API endpoint groups in Web: `/api/tree`, `/api/folders`, `/api/notes`, `/api/journal`, `/api/images`.
   - They map 1:1 to the Core interfaces.
   - `ProblemDetails` for errors, `409` for name or concurrency conflicts.
3. `FSNotes.Client` class library with typed `HttpClient` implementations of the Core interfaces. The MAUI app registers those plus the auth handler. The Aspire AppHost can pass the web URL to the MAUI project during development.
4. **Images inside the MAUI WebView:** a plain `<img src>` can't send a bearer token. Use either short-lived signed image URLs, or intercept the WebView's requests and fetch them with the token. Decide in v2.

## Testing
There is no test project yet. Add:
- `FSNotes.Core.Tests`: domain rules (names, uniqueness policy, move-into-subtree, journal text).
- `FSNotes.Web.Tests`: service tests against a real Postgres (Testcontainers or `Aspire.Hosting.Testing`). They cover the unique indexes, the query filter, xmin concurrency and the promote transaction.

## Decisions
1. MAUI app, HTTP API and sign-in → **v2 backlog**.
2. **No import** of existing files; fresh start.
3. Note titles stay **unique per folder**.
4. Images are stored **in the database**, shrunk on upload to keep blobs small.
5. Journal **Edit updates the existing entry**; entries show their **date and time**, not their text.
6. All dates and times come from **`IDateTimeProvider`**, displayed in the **server's time zone**.
7. Image limits: 1920 px / JPEG 85 / 2 MB. Images sit behind **`IImageStore`** so they can move to a storage service later.
8. v1 runs **only on the dev PC**, without authentication. Hosting is done separately later.
9. Authentication later via **Microsoft Entra ID**, for the web app and the API.

## Open
Nothing blocking.

## Status
Phases 1–4 are implemented on `feature/postgres-storage` (not committed yet). See [ImplementationLog.md](ImplementationLog.md) for what was checked, deviations from this plan and open issues.
