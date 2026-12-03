using System;
using System.Drawing;
using System.Windows.Forms;
using NotesApp.Business;
using NotesApp.Models;

namespace NotesApp.UI
{
    /// <summary>
    /// Presentation layer: the window for writing a new note or editing an existing one.
    /// It contains no business rules - it passes the text to NoteManager, which validates
    /// and saves. If the input is invalid the error is shown and the window stays open
    /// (Scenario 3 and the activity diagram).
    /// </summary>
    public class NoteEditorForm : Form
    {
        private NoteManager manager;
        private Note noteToEdit;          // null means "add a new note"

        private TextBox txtTitle;
        private ComboBox cmbCategory;
        private TextBox txtContent;
        private Label lblError;
        private Button btnSave;
        private Button btnCancel;

        // The id of the note that was added or edited, so the main window can select it.
        public Guid SavedNoteId { get; private set; }

        public NoteEditorForm(NoteManager manager, Note noteToEdit)
        {
            this.manager = manager;
            this.noteToEdit = noteToEdit;
            BuildScreen();
            FillFields();
        }

        // ---------- Build the window ----------
        private void BuildScreen()
        {
            Text = (noteToEdit == null) ? "New Note" : "Edit Note";
            Size = new Size(540, 460);
            MinimumSize = new Size(420, 340);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;

            // Input controls
            txtTitle = new TextBox();
            txtTitle.Dock = DockStyle.Fill;

            cmbCategory = new ComboBox();
            cmbCategory.DropDownStyle = ComboBoxStyle.DropDownList;   // can only pick from the list
            cmbCategory.Width = 160;
            foreach (string category in manager.GetCategories())
            {
                cmbCategory.Items.Add(category);
            }

            txtContent = new TextBox();
            txtContent.Multiline = true;
            txtContent.AcceptsReturn = true;       // Enter adds a new line instead of pressing Add
            txtContent.ScrollBars = ScrollBars.Vertical;
            txtContent.Dock = DockStyle.Fill;

            lblError = new Label();
            lblError.AutoSize = true;
            lblError.ForeColor = Color.Firebrick;

            btnSave = new Button();
            btnSave.Text = (noteToEdit == null) ? "Add" : "Save";
            btnSave.AutoSize = true;
            btnSave.Click += OnSaveClick;

            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.AutoSize = true;
            btnCancel.DialogResult = DialogResult.Cancel;

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel();
            buttonPanel.AutoSize = true;
            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnCancel);

            // Layout: labels in column 0, inputs in column 1
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.Padding = new Padding(10);
            table.ColumnCount = 2;
            table.RowCount = 5;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            table.Controls.Add(MakeLabel("Title:"), 0, 0);
            table.Controls.Add(txtTitle, 1, 0);
            table.Controls.Add(MakeLabel("Category:"), 0, 1);
            table.Controls.Add(cmbCategory, 1, 1);
            table.Controls.Add(MakeLabel("Content:"), 0, 2);
            table.Controls.Add(txtContent, 1, 2);
            table.Controls.Add(lblError, 1, 3);
            table.Controls.Add(buttonPanel, 1, 4);

            Controls.Add(table);

            // Scale properly on high-resolution screens
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
        }

        private Label MakeLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            label.Margin = new Padding(3, 7, 10, 3);
            return label;
        }

        // Puts the note's current values in the boxes (or the defaults for a new note).
        private void FillFields()
        {
            string category = "General";    // default category
            if (noteToEdit != null)
            {
                txtTitle.Text = noteToEdit.Title;
                txtContent.Text = noteToEdit.Content;
                category = noteToEdit.Category;
            }

            int index = cmbCategory.Items.IndexOf(category);
            cmbCategory.SelectedIndex = (index >= 0) ? index : 0;
        }

        // ---------- Add / Save button ----------
        private void OnSaveClick(object sender, EventArgs e)
        {
            lblError.Text = "";

            string title = txtTitle.Text;
            string content = txtContent.Text;
            string category = cmbCategory.SelectedItem.ToString();
            string error;

            if (noteToEdit == null)
            {
                Note added = manager.AddNote(title, content, category, out error);
                if (added == null)
                {
                    lblError.Text = error;      // invalid: show the message, save nothing
                    return;
                }
                SavedNoteId = added.Id;
            }
            else
            {
                bool saved = manager.EditNote(noteToEdit.Id, title, content, category, out error);
                if (!saved)
                {
                    lblError.Text = error;
                    return;
                }
                SavedNoteId = noteToEdit.Id;
            }

            DialogResult = DialogResult.OK;     // closes this window
        }
    }
}
