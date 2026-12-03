using System;
using System.Collections.Generic;
using System.Linq;
using NotesApp.Data;
using NotesApp.Models;

namespace NotesApp.Business
{
    /// <summary>
    /// Business logic layer: create, edit, delete, search and filter notes.
    /// The screens talk only to this class, never to the file (NFR8).
    /// </summary>
    public class NoteManager
    {
        // Text used by the category filter for "do not filter by category".
        public const string AllCategories = "All";

        private List<Note> notes;
        private FileStorage storage;
        private Validator validator;

        // Loads the saved notes at startup (FR8).
        public NoteManager(FileStorage storage)
        {
            this.storage = storage;
            this.validator = new Validator();
            this.notes = storage.Load();
        }

        // ---------- Create, edit, delete ----------

        // Validates, creates and saves a note (FR1, FR8, FR10).
        // Returns the new note, or null when the input is invalid
        // (the reason is returned in "error" and nothing is saved).
        public Note AddNote(string title, string content, string category, out string error)
        {
            title = (title ?? "").Trim();
            content = content ?? "";

            error = Validate(title, content, category);
            if (error != "")
            {
                return null;
            }

            Note note = new Note(title, content, category);
            notes.Add(note);
            storage.Save(notes);
            return note;
        }

        // Validates and updates an existing note, then saves (FR3, FR8, FR9, FR10).
        // Only ModifiedDate changes; CreatedDate stays as it was.
        public bool EditNote(Guid id, string title, string content, string category, out string error)
        {
            title = (title ?? "").Trim();
            content = content ?? "";

            error = Validate(title, content, category);
            if (error != "")
            {
                return false;
            }

            Note note = GetNoteById(id);
            if (note == null)
            {
                error = "That note no longer exists";
                return false;
            }

            note.Title = title;
            note.Content = content;
            note.Category = category;
            note.Touch();
            storage.Save(notes);
            return true;
        }

        // Removes a note and saves (FR4, FR8). Returns false if the id is unknown (UT9).
        // The "are you sure?" question is asked by the screen before calling this.
        public bool DeleteNote(Guid id)
        {
            Note note = GetNoteById(id);
            if (note == null)
            {
                return false;
            }

            notes.Remove(note);
            storage.Save(notes);
            return true;
        }

        // ---------- Reading ----------

        // All notes, most recently modified first (FR2).
        public List<Note> GetAllNotes()
        {
            return notes.OrderByDescending(n => n.ModifiedDate).ToList();
        }

        // One note by id, or null if there is none.
        public Note GetNoteById(Guid id)
        {
            return notes.FirstOrDefault(n => n.Id == id);
        }

        // The category names for drop-down lists (FR5).
        public List<string> GetCategories()
        {
            return new List<string>(Validator.Categories);
        }

        // ---------- Search and filter ----------
        // Each method looks through "source" if one is given, otherwise through all notes.
        // This lets them be combined (see GetFilteredNotes).

        // Notes whose title OR content contains the text, ignoring upper/lower case (FR6).
        // Empty search text returns every note.
        public List<Note> Search(string text, List<Note> source = null)
        {
            if (source == null)
            {
                source = notes;
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                return new List<Note>(source);
            }

            text = text.Trim();
            return source.Where(n =>
                n.Title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Content.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        // Notes in one category (FR5, FR7). "All" or empty means every category.
        public List<Note> FilterByCategory(string category, List<Note> source = null)
        {
            if (source == null)
            {
                source = notes;
            }
            if (string.IsNullOrEmpty(category) || category == AllCategories)
            {
                return new List<Note>(source);
            }

            return source.Where(n => n.Category == category).ToList();
        }

        // Notes that were created on the given day (FR7).
        public List<Note> FilterByDate(DateTime date, List<Note> source = null)
        {
            if (source == null)
            {
                source = notes;
            }

            return source.Where(n => n.CreatedDate.Date == date.Date).ToList();
        }

        // Search text + category + (optional) date all applied together, newest first.
        // This is what the main window uses (Scenario 2 in the report).
        public List<Note> GetFilteredNotes(string searchText, string category, DateTime? date)
        {
            List<Note> result = Search(searchText);
            result = FilterByCategory(category, result);
            if (date.HasValue)
            {
                result = FilterByDate(date.Value, result);
            }
            return result.OrderByDescending(n => n.ModifiedDate).ToList();
        }

        // ---------- Helper ----------

        // Runs the three validation checks and returns the first error ("" if all fine).
        private string Validate(string title, string content, string category)
        {
            string error = validator.ValidateTitle(title);
            if (error != "")
            {
                return error;
            }

            error = validator.ValidateContent(content);
            if (error != "")
            {
                return error;
            }

            return validator.ValidateCategory(category);
        }
    }
}
