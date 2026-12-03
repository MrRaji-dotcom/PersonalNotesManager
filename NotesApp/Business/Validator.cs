using System;

namespace NotesApp.Business
{
    /// <summary>
    /// Checks user input before anything is saved (FR10, NFR7).
    /// Every Validate method returns "" when the input is valid,
    /// or a clear error message when it is not.
    /// </summary>
    public class Validator
    {
        // The rules from section 2.3 of the report.
        public const int MaxTitleLength = 100;
        public const int MaxContentLength = 5000;
        public static readonly string[] Categories = { "General", "School", "Personal", "Work" };

        // Title is required, 1 to 100 characters.
        public string ValidateTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Title cannot be empty";
            }
            if (title.Trim().Length > MaxTitleLength)
            {
                return "Title is too long (maximum " + MaxTitleLength + " characters)";
            }
            return "";
        }

        // Content may be empty, but at most 5,000 characters.
        public string ValidateContent(string content)
        {
            if (content != null && content.Length > MaxContentLength)
            {
                return "Content is too long (maximum " + MaxContentLength + " characters)";
            }
            return "";
        }

        // Category must be one of: General, School, Personal, Work.
        public string ValidateCategory(string category)
        {
            if (category == null || Array.IndexOf(Categories, category) < 0)
            {
                return "Category must be one of: " + string.Join(", ", Categories);
            }
            return "";
        }
    }
}
