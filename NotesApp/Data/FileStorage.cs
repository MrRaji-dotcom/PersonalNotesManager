using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NotesApp.Models;

namespace NotesApp.Data
{
    /// <summary>
    /// Data layer: saves and loads notes to/from a local JSON file (FR8).
    /// This is the only class that touches the file.
    /// </summary>
    public class FileStorage
    {
        private string filePath;

        // Normal use: notes.json in the application folder.
        public FileStorage() : this(Path.Combine(AppContext.BaseDirectory, "notes.json"))
        {
        }

        // Lets the tests use a different file.
        public FileStorage(string filePath)
        {
            this.filePath = filePath;
        }

        // Writes the whole list to the file. Called after every add, edit or delete.
        public void Save(List<Note> notes)
        {
            // Keep a backup copy of the previous file (risk table, section 1.6).
            if (File.Exists(filePath))
            {
                File.Copy(filePath, filePath + ".bak", true);
            }

            JsonSerializerOptions options = new JsonSerializerOptions();
            options.WriteIndented = true;
            string json = JsonSerializer.Serialize(notes, options);
            File.WriteAllText(filePath, json);
        }

        // Reads the notes at startup. If the file is missing or damaged,
        // start with an empty list instead of crashing (NFR6).
        public List<Note> Load()
        {
            if (!File.Exists(filePath))
            {
                return new List<Note>();
            }

            try
            {
                string json = File.ReadAllText(filePath);
                List<Note> loaded = JsonSerializer.Deserialize<List<Note>>(json);
                if (loaded == null)
                {
                    return new List<Note>();
                }

                // Validate on load: skip broken entries and fill in missing values.
                List<Note> notes = new List<Note>();
                foreach (Note note in loaded)
                {
                    if (note == null || note.Title == null)
                    {
                        continue;
                    }
                    if (note.Content == null)
                    {
                        note.Content = "";
                    }
                    if (note.Category == null)
                    {
                        note.Category = "General";
                    }
                    notes.Add(note);
                }
                return notes;
            }
            catch (Exception)
            {
                // Invalid JSON, unreadable file, etc.
                return new List<Note>();
            }
        }
    }
}
