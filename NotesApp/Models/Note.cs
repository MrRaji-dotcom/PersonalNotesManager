using System;

namespace NotesApp.Models
{
    /// <summary>
    /// One personal note. (Class diagram: Note)
    /// Keeps a CreatedDate and a separate ModifiedDate so editing a note
    /// never overwrites the date it was first written (FR9).
    /// </summary>
    public class Note
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public string Category { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }

        // Empty constructor: needed so notes.json can be loaded back into Note objects.
        public Note() : this("", "", "General")
        {
        }

        // Creates a brand new note. CreatedDate and ModifiedDate start out equal (UT5).
        public Note(string title, string content, string category)
        {
            DateTime now = Now();
            Id = Guid.NewGuid();
            Title = title;
            Content = content;
            Category = category;
            CreatedDate = now;
            ModifiedDate = now;
        }

        // Call this after the note is edited: only ModifiedDate changes (UT6).
        public void Touch()
        {
            ModifiedDate = Now();
        }

        // Current time without fractions of a second, so notes.json shows
        // dates like "2026-12-01T10:15:00".
        private static DateTime Now()
        {
            DateTime t = DateTime.Now;
            return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second);
        }
    }
}
