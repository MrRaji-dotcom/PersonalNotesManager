using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using NotesApp.Business;
using NotesApp.Data;
using NotesApp.Models;

namespace NotesApp.Tests
{
    /// <summary>
    /// A simple test runner with no extra packages needed.
    /// It runs the unit tests from section 5.2 of the report (UT1 - UT15) and
    /// prints Input, Expected Output, Actual Output and PASS/FAIL for each one,
    /// so the results can be copied straight into the Testing and Validation Log.
    ///
    ///   dotnet run --project NotesApp.Tests            runs all tests
    ///   dotnet run --project NotesApp.Tests -- seed [file]   creates a notes file with 1,000 notes
    ///                                                        (for system tests ST7 and ST8 in the UI)
    /// </summary>
    internal static class Program
    {
        private static int passed = 0;
        private static int failed = 0;
        private static StringBuilder log = new StringBuilder();
        private static List<string> tempFiles = new List<string>();

        private static int Main(string[] args)
        {
            if (args.Length >= 1 && args[0] == "seed")
            {
                string path = args.Length >= 2 ? args[1] : "notes.json";
                SeedFile(path);
                return 0;
            }

            Print("UNIT TESTS (section 5.2 of the report)");
            Print("======================================");
            RunValidatorTests();
            RunNoteTests();
            RunManagerTests();
            RunStorageTests();

            Print("");
            Print("SYSTEM TESTS - logic level only (run ST7-ST9 in the real window as well)");
            Print("======================================");
            RunPerformanceTests();

            Print("");
            Print("Passed: " + passed + "    Failed: " + failed);

            File.WriteAllText("unit_test_log.txt", log.ToString());
            Console.WriteLine("(Full log saved to unit_test_log.txt)");

            foreach (string file in tempFiles)
            {
                if (File.Exists(file)) File.Delete(file);
                if (File.Exists(file + ".bak")) File.Delete(file + ".bak");
            }

            return failed == 0 ? 0 : 1;
        }

        // ---------- Validator: UT1 - UT4 ----------
        private static void RunValidatorTests()
        {
            Validator v = new Validator();
            string r;

            r = v.ValidateTitle("");
            Report("UT1", "FR10", "ValidateTitle(\"\")",
                "Invalid: Title cannot be empty", Describe(r), r == "Title cannot be empty");

            r = v.ValidateTitle("Physics");
            Report("UT2", "FR10", "ValidateTitle(\"Physics\")",
                "Valid", Describe(r), r == "");

            r = v.ValidateTitle(new string('A', 101));
            Report("UT3", "FR10", "ValidateTitle with 101 characters",
                "Invalid: title too long", Describe(r), r != "");

            r = v.ValidateContent(new string('B', 5001));
            Report("UT4", "FR10", "ValidateContent with 5,001 characters",
                "Invalid: content too long", Describe(r), r != "");
        }

        // ---------- Note: UT5, UT6 ----------
        private static void RunNoteTests()
        {
            Note note = new Note("A", "text", "School");
            Report("UT5", "FR1, FR9", "new Note(\"A\", \"text\", \"School\")",
                "Note created; CreatedDate equals ModifiedDate",
                "CreatedDate = " + note.CreatedDate.ToString("s") + ", ModifiedDate = " + note.ModifiedDate.ToString("s"),
                note.Title == "A" && note.CreatedDate == note.ModifiedDate);

            DateTime createdBefore = note.CreatedDate;
            Thread.Sleep(1100);   // dates are stored to the second, so wait a moment
            note.Touch();
            Report("UT6", "FR9", "Call Touch() on an existing note",
                "ModifiedDate updated; CreatedDate unchanged",
                "CreatedDate = " + note.CreatedDate.ToString("s") + ", ModifiedDate = " + note.ModifiedDate.ToString("s"),
                note.ModifiedDate > note.CreatedDate && note.CreatedDate == createdBefore);
        }

        // ---------- NoteManager: UT7 - UT12 ----------
        private static void RunManagerTests()
        {
            string error;

            // UT7
            NoteManager m = NewManager();
            int before = m.GetAllNotes().Count;
            m.AddNote("A", "text", "School", out error);
            int after = m.GetAllNotes().Count;
            Report("UT7", "FR1", "AddNote(\"A\", \"text\", \"School\")",
                "List count increases by 1", "Count went from " + before + " to " + after,
                after == before + 1 && error == "");

            // UT8
            m = NewManager();
            Note note = m.AddNote("A", "text", "School", out error);
            bool deleted = m.DeleteNote(note.Id);
            Report("UT8", "FR4", "DeleteNote(id) with a valid id",
                "Note removed; returns true", "Returned " + deleted + "; count = " + m.GetAllNotes().Count,
                deleted && m.GetAllNotes().Count == 0);

            // UT9
            m = NewManager();
            m.AddNote("A", "text", "School", out error);
            deleted = m.DeleteNote(Guid.NewGuid());
            Report("UT9", "FR4", "DeleteNote(id) with an unknown id",
                "Returns false; list unchanged", "Returned " + deleted + "; count = " + m.GetAllNotes().Count,
                !deleted && m.GetAllNotes().Count == 1);

            // UT10
            m = NewManager();
            m.AddNote("Physics Lecture 4", "Voltage is the potential difference between two points.", "School", out error);
            m.AddNote("Shopping", "milk and bread", "Personal", out error);
            List<Note> found = m.Search("volt");
            Report("UT10", "FR6", "Search(\"volt\") with a note containing \"Voltage\"",
                "That note is returned",
                found.Count + " note(s) returned" + (found.Count > 0 ? ": " + found[0].Title : ""),
                found.Count == 1 && found[0].Title == "Physics Lecture 4");

            // UT11
            found = m.Search("xyz");
            Report("UT11", "FR6", "Search(\"xyz\") with no match",
                "Empty list", found.Count + " note(s) returned", found.Count == 0);

            // UT12
            m = NewManager();
            m.AddNote("N1", "", "School", out error);
            m.AddNote("N2", "", "Work", out error);
            m.AddNote("N3", "", "School", out error);
            found = m.FilterByCategory("School");
            bool allSchool = true;
            foreach (Note n in found)
            {
                if (n.Category != "School") allSchool = false;
            }
            Report("UT12", "FR7", "FilterByCategory(\"School\")",
                "Only School notes returned", found.Count + " note(s) returned, all School = " + allSchool,
                found.Count == 2 && allSchool);
        }

        // ---------- FileStorage: UT13 - UT15 ----------
        private static void RunStorageTests()
        {
            // UT13
            string path = TempPath();
            FileStorage storage = new FileStorage(path);
            List<Note> saved = new List<Note>();
            saved.Add(new Note("First", "Hello", "General"));
            saved.Add(new Note("Second", "World", "Work"));
            storage.Save(saved);
            List<Note> loaded = storage.Load();

            bool same = loaded.Count == saved.Count;
            for (int i = 0; same && i < saved.Count; i++)
            {
                same = loaded[i].Id == saved[i].Id
                    && loaded[i].Title == saved[i].Title
                    && loaded[i].Content == saved[i].Content
                    && loaded[i].Category == saved[i].Category
                    && loaded[i].CreatedDate == saved[i].CreatedDate
                    && loaded[i].ModifiedDate == saved[i].ModifiedDate;
            }
            Report("UT13", "FR8", "Save(notes) then Load()",
                "Loaded list equals saved list", "Saved " + saved.Count + ", loaded " + loaded.Count + ", all fields equal = " + same, same);

            // UT14
            loaded = new FileStorage(TempPath()).Load();
            Report("UT14", "NFR6", "Load() when the file is missing",
                "Empty list; no crash", "Empty list returned (count = " + loaded.Count + "); no crash", loaded.Count == 0);

            // UT15
            path = TempPath();
            File.WriteAllText(path, "this is {{ not valid json");
            loaded = new FileStorage(path).Load();
            Report("UT15", "NFR6", "Load() when the file contains invalid JSON",
                "Empty list; no crash", "Empty list returned (count = " + loaded.Count + "); no crash", loaded.Count == 0);
        }

        // ---------- ST7, ST8, ST9 (logic level) ----------
        private static void RunPerformanceTests()
        {
            string path = TempPath();
            WriteSampleNotes(path, 1000);

            Stopwatch watch = Stopwatch.StartNew();
            NoteManager m = new NoteManager(new FileStorage(path));
            watch.Stop();
            long loadMs = watch.ElapsedMilliseconds;
            Report("ST8", "NFR4", "Start with 1,000 notes (load the file)",
                "Ready within 3 seconds", "Loaded " + m.GetAllNotes().Count + " notes in " + loadMs + " ms",
                m.GetAllNotes().Count == 1000 && loadMs < 3000);

            watch = Stopwatch.StartNew();
            List<Note> found = m.GetFilteredNotes("voltage", NoteManager.AllCategories, null);
            watch.Stop();
            Report("ST7", "NFR3", "Search for \"voltage\" with 1,000 notes loaded",
                "Results within 1 second", found.Count + " result(s) in " + watch.ElapsedMilliseconds + " ms",
                found.Count == 100 && watch.ElapsedMilliseconds < 1000);

            File.Delete(path);
            NoteManager empty = new NoteManager(new FileStorage(path));
            Report("ST9", "NFR6", "Delete notes.json, then start",
                "Starts with an empty list; no crash", "Started with " + empty.GetAllNotes().Count + " notes; no crash",
                empty.GetAllNotes().Count == 0);
        }

        // ---------- helpers ----------

        private static NoteManager NewManager()
        {
            return new NoteManager(new FileStorage(TempPath()));
        }

        private static string TempPath()
        {
            string path = Path.Combine(Path.GetTempPath(), "notes_test_" + Guid.NewGuid() + ".json");
            tempFiles.Add(path);
            return path;
        }

        private static string Describe(string error)
        {
            return error == "" ? "Valid" : "Invalid: " + error;
        }

        private static void Report(string id, string requirement, string input, string expected, string actual, bool pass)
        {
            if (pass) passed++; else failed++;
            Print(id + "  [" + requirement + "]  " + (pass ? "PASS" : "FAIL"));
            Print("    Input:    " + input);
            Print("    Expected: " + expected);
            Print("    Actual:   " + actual);
        }

        private static void Print(string line)
        {
            Console.WriteLine(line);
            log.AppendLine(line);
        }

        // Writes a file with many sample notes (every 10th note mentions "voltage").
        private static void WriteSampleNotes(string path, int count)
        {
            string[] categories = Validator.Categories;
            List<Note> list = new List<Note>();
            for (int i = 1; i <= count; i++)
            {
                string content = (i % 10 == 0) ? "Voltage is the potential difference between two points." : "Sample content for note " + i;
                list.Add(new Note("Sample note " + i, content, categories[i % categories.Length]));
            }
            new FileStorage(path).Save(list);
        }

        private static void SeedFile(string path)
        {
            WriteSampleNotes(path, 1000);
            Console.WriteLine("Wrote 1,000 sample notes to: " + Path.GetFullPath(path));
        }
    }
}
