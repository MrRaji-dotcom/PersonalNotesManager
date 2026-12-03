# Personal Notes Management Application

Software Engineering Group Project, Group 16, Pan-Atlantic University.
C# (.NET, Windows Forms) with local JSON file storage.

## How to run

**Visual Studio (recommended)**
1. Open `PersonalNotesApp.sln`.
2. Make sure `NotesApp` is the startup project (right-click it, *Set as Startup Project*).
3. Press **F5**.

**Command line** (needs the .NET 8 SDK, or change the version in `NotesApp.csproj`)

```
dotnet run --project NotesApp
```

Notes are saved automatically to `notes.json` next to the `.exe`
(`NotesApp\bin\Debug\net8.0-windows\notes.json` while developing). The previous version of the file is kept as `notes.json.bak`.

## Project layout (three layers, NFR8)

| Layer | File | Class | Report reference |
|---|---|---|---|
| Presentation | `UI/MainForm.cs` | `MainForm` | section 4.4 |
| Presentation | `UI/NoteEditorForm.cs` | `NoteEditorForm` | Scenarios 1 and 3 |
| Business logic | `Business/NoteManager.cs` | `NoteManager` | create, edit, delete, search, filter |
| Business logic | `Business/Validator.cs` | `Validator` | FR10 |
| Data | `Data/FileStorage.cs` | `FileStorage` | FR8, `notes.json` |
| Model | `Models/Note.cs` | `Note` | FR9 |
| Entry point | `Program.cs` | | |
| Tests | `NotesApp.Tests/Program.cs` | | section 5.2 (UT1 to UT15) |

The screens only call `NoteManager`; only `FileStorage` touches the file.

## Requirements traceability

| Req. | Where it is implemented |
|---|---|
| FR1 create note | `NoteManager.AddNote`, opened by the **New Note** button |
| FR2 list and open notes | `MainForm.RefreshList`, `ShowSelectedNote` |
| FR3 edit note | `NoteManager.EditNote`, **Edit** button or double-click |
| FR4 delete after confirming | `MainForm.OnDeleteClick` (Yes/No box), `NoteManager.DeleteNote` |
| FR5 categories | `Validator.Categories`, category drop-downs in both windows |
| FR6 search title and content | `NoteManager.Search` |
| FR7 filter by category and date | `NoteManager.FilterByCategory`, `FilterByDate` (date = day the note was created) |
| FR8 automatic save and load | `FileStorage.Save` after every change, `Load` at startup |
| FR9 created and modified dates | `Note.CreatedDate`, `ModifiedDate`, `Note.Touch()` |
| FR10 validation | `Validator`: title 1 to 100 characters, content up to 5,000, category from the list |
| NFR1, NFR2 usability and feedback | Simple one-window layout, status bar message after every action |
| NFR3, NFR4 performance | Tested by ST7 and ST8 |
| NFR5 no lost notes | Notes saved after every change, `.bak` backup copy |
| NFR6 bad or missing file | `FileStorage.Load` returns an empty list instead of crashing |
| NFR7 invalid input rejected | `NoteManager` validates before saving |
| NFR8 separate layers | See the layout table above |

## Running the tests

```
dotnet run --project NotesApp.Tests
```

Prints Input, Expected, Actual and PASS/FAIL for UT1 to UT15, plus logic-level versions of
ST7 to ST9, and saves them to `unit_test_log.txt` for the Testing and Validation Log.

To test ST7 and ST8 in the real window, create a file with 1,000 notes
(this **overwrites** any notes in that file, so close the app first):

```
dotnet run --project NotesApp.Tests -- seed "NotesApp\bin\Debug\net8.0-windows\notes.json"
```

The integration, system and acceptance tests (IT1 to IT5, ST1 to ST9, AT1 to AT3) are done by hand
in the running application, as described in section 5 of the report.
