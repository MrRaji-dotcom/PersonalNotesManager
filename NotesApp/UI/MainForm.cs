using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NotesApp.Business;
using NotesApp.Data;
using NotesApp.Models;

namespace NotesApp.UI
{
    /// <summary>
    /// Presentation layer: the main window (section 4.4 of the report).
    /// Search box and filters at the top, list of notes on the left, the selected
    /// note on the right, and New / Edit / Delete buttons at the bottom.
    /// It contains no business rules - it only calls NoteManager and shows the results.
    /// </summary>
    public class MainForm : Form
    {
        private NoteManager manager;

        // Controls we need to read or change later
        private TextBox txtSearch;
        private ComboBox cmbFilter;
        private CheckBox chkDate;
        private DateTimePicker dtpFilter;
        private Button btnClear;
        private ListView listNotes;
        private TextBox txtDetail;
        private Button btnNew;
        private Button btnEdit;
        private Button btnDelete;
        private ToolStripStatusLabel lblStatus;
        private ToolStripStatusLabel lblCount;

        public MainForm()
        {
            // Loads notes.json at startup (FR8)
            manager = new NoteManager(new FileStorage());

            BuildScreen();
            RefreshList(Guid.Empty);
            SetStatus("Ready.");
        }

        // ---------- Build the window ----------
        private void BuildScreen()
        {
            Text = "Personal Notes Manager";
            Size = new Size(920, 560);
            MinimumSize = new Size(720, 420);
            StartPosition = FormStartPosition.CenterScreen;

            // --- Top row: search box and filters ---
            txtSearch = new TextBox();
            txtSearch.Width = 200;

            cmbFilter = new ComboBox();
            cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFilter.Width = 110;
            cmbFilter.Items.Add(NoteManager.AllCategories);
            foreach (string category in manager.GetCategories())
            {
                cmbFilter.Items.Add(category);
            }
            cmbFilter.SelectedIndex = 0;

            chkDate = new CheckBox();
            chkDate.Text = "Created on:";
            chkDate.AutoSize = true;

            dtpFilter = new DateTimePicker();
            dtpFilter.Format = DateTimePickerFormat.Short;
            dtpFilter.Width = 110;
            dtpFilter.Enabled = false;

            btnClear = new Button();
            btnClear.Text = "Clear filters";
            btnClear.AutoSize = true;

            FlowLayoutPanel topPanel = new FlowLayoutPanel();
            topPanel.Dock = DockStyle.Fill;
            topPanel.AutoSize = true;
            topPanel.Padding = new Padding(8);
            topPanel.Controls.Add(MakeLabel("Search:"));
            topPanel.Controls.Add(txtSearch);
            topPanel.Controls.Add(MakeLabel("Category:"));
            topPanel.Controls.Add(cmbFilter);
            topPanel.Controls.Add(chkDate);
            topPanel.Controls.Add(dtpFilter);
            topPanel.Controls.Add(btnClear);
            foreach (Control control in topPanel.Controls)
            {
                control.Anchor = AnchorStyles.Left;     // centres each control vertically in the row
            }

            // --- Middle: list of notes (left) and selected note (right) ---
            listNotes = new ListView();
            listNotes.Dock = DockStyle.Fill;
            listNotes.View = View.Details;
            listNotes.FullRowSelect = true;
            listNotes.MultiSelect = false;
            listNotes.HideSelection = false;
            listNotes.Columns.Add("Title", 180);
            listNotes.Columns.Add("Category", 80);
            listNotes.Columns.Add("Modified", 120);

            txtDetail = new TextBox();
            txtDetail.Dock = DockStyle.Fill;
            txtDetail.Multiline = true;
            txtDetail.ReadOnly = true;
            txtDetail.ScrollBars = ScrollBars.Vertical;
            txtDetail.BackColor = Color.White;

            TableLayoutPanel middle = new TableLayoutPanel();
            middle.Dock = DockStyle.Fill;
            middle.Padding = new Padding(8, 0, 8, 0);
            middle.ColumnCount = 2;
            middle.RowCount = 1;
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            middle.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            middle.Controls.Add(listNotes, 0, 0);
            middle.Controls.Add(txtDetail, 1, 0);

            // --- Bottom row: buttons ---
            btnNew = new Button();
            btnNew.Text = "New Note";
            btnNew.AutoSize = true;

            btnEdit = new Button();
            btnEdit.Text = "Edit";
            btnEdit.AutoSize = true;

            btnDelete = new Button();
            btnDelete.Text = "Delete";
            btnDelete.AutoSize = true;

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel();
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.AutoSize = true;
            buttonPanel.Padding = new Padding(8);
            buttonPanel.Controls.Add(btnNew);
            buttonPanel.Controls.Add(btnEdit);
            buttonPanel.Controls.Add(btnDelete);

            // --- Put the three rows together ---
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Controls.Add(topPanel, 0, 0);
            root.Controls.Add(middle, 0, 1);
            root.Controls.Add(buttonPanel, 0, 2);

            // --- Status bar: feedback for every action (NFR2) ---
            lblStatus = new ToolStripStatusLabel();
            lblStatus.Spring = true;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblCount = new ToolStripStatusLabel();

            StatusStrip statusStrip = new StatusStrip();
            statusStrip.Items.Add(lblStatus);
            statusStrip.Items.Add(lblCount);

            // The control that fills the window is added first, the status bar after it.
            Controls.Add(root);
            Controls.Add(statusStrip);

            // Connect the events (after the starting values are set, so nothing fires too early)
            txtSearch.TextChanged += OnSearchChanged;
            cmbFilter.SelectedIndexChanged += OnFilterChanged;
            chkDate.CheckedChanged += OnFilterChanged;
            dtpFilter.ValueChanged += OnFilterChanged;
            btnClear.Click += OnClearClick;
            listNotes.SelectedIndexChanged += OnNoteSelected;
            listNotes.DoubleClick += OnEditClick;
            btnNew.Click += OnAddClick;
            btnEdit.Click += OnEditClick;
            btnDelete.Click += OnDeleteClick;

            // Scale properly on high-resolution screens
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
        }

        private Label MakeLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            return label;
        }

        // ---------- Button and control events (names from the class diagram) ----------

        // "New Note" button: open the editor, then show the new note (FR1).
        private void OnAddClick(object sender, EventArgs e)
        {
            using (NoteEditorForm editor = new NoteEditorForm(manager, null))
            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    ClearFilters();                      // so the new note is not hidden by a filter
                    RefreshList(editor.SavedNoteId);
                    SetStatus("Note added.");
                }
            }
        }

        // "Edit" button or double-click on a note (FR3).
        private void OnEditClick(object sender, EventArgs e)
        {
            Note note = GetSelectedNote();
            if (note == null)
            {
                return;
            }

            using (NoteEditorForm editor = new NoteEditorForm(manager, note))
            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshList(editor.SavedNoteId);
                    SetStatus("Note updated.");
                }
            }
        }

        // "Delete" button: ask first, then delete (FR4).
        private void OnDeleteClick(object sender, EventArgs e)
        {
            Note note = GetSelectedNote();
            if (note == null)
            {
                return;
            }

            DialogResult answer = MessageBox.Show(
                "Delete the note \"" + note.Title + "\"?\nThis cannot be undone.",
                "Confirm delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (answer != DialogResult.Yes)
            {
                SetStatus("Delete cancelled. The note was kept.");
                return;
            }

            if (manager.DeleteNote(note.Id))
            {
                RefreshList(Guid.Empty);
                SetStatus("Note deleted.");
            }
            else
            {
                SetStatus("The note could not be deleted.");
            }
        }

        // Search box text changed (FR6).
        private void OnSearchChanged(object sender, EventArgs e)
        {
            RefreshList(GetSelectedId());
        }

        // Category drop-down or date filter changed (FR5, FR7).
        private void OnFilterChanged(object sender, EventArgs e)
        {
            dtpFilter.Enabled = chkDate.Checked;
            RefreshList(GetSelectedId());
        }

        private void OnClearClick(object sender, EventArgs e)
        {
            ClearFilters();     // each change refreshes the list automatically
            SetStatus("Filters cleared.");
        }

        // A note was clicked in the list (FR2).
        private void OnNoteSelected(object sender, EventArgs e)
        {
            ShowSelectedNote();
        }

        // ---------- Helpers ----------

        // Asks NoteManager for the notes that match the search and filters,
        // then fills the list. If selectId is given, that note is selected again.
        private void RefreshList(Guid selectId)
        {
            string category = cmbFilter.SelectedItem.ToString();
            DateTime? date = null;
            if (chkDate.Checked)
            {
                date = dtpFilter.Value;
            }

            List<Note> notes = manager.GetFilteredNotes(txtSearch.Text, category, date);

            listNotes.BeginUpdate();
            listNotes.Items.Clear();
            foreach (Note note in notes)
            {
                ListViewItem item = new ListViewItem(note.Title);
                item.SubItems.Add(note.Category);
                item.SubItems.Add(note.ModifiedDate.ToString("dd MMM yyyy HH:mm"));
                item.Tag = note.Id;
                listNotes.Items.Add(item);

                if (note.Id == selectId)
                {
                    item.Selected = true;
                    item.EnsureVisible();
                }
            }
            listNotes.EndUpdate();

            lblCount.Text = "Showing " + notes.Count + " of " + manager.GetAllNotes().Count + " notes";
            ShowSelectedNote();
        }

        // Shows the selected note in the text area on the right (FR2, FR9).
        private void ShowSelectedNote()
        {
            Note note = GetSelectedNote();

            btnEdit.Enabled = (note != null);
            btnDelete.Enabled = (note != null);

            if (note == null)
            {
                txtDetail.Text = "Select a note to read it here, or click New Note to write one.";
                return;
            }

            txtDetail.Text = note.Title + Environment.NewLine
                + "Category: " + note.Category + Environment.NewLine
                + "Created:  " + note.CreatedDate.ToString("dd MMM yyyy HH:mm") + Environment.NewLine
                + "Modified: " + note.ModifiedDate.ToString("dd MMM yyyy HH:mm") + Environment.NewLine
                + Environment.NewLine
                + note.Content;
        }

        private Guid GetSelectedId()
        {
            if (listNotes.SelectedItems.Count == 0)
            {
                return Guid.Empty;
            }
            return (Guid)listNotes.SelectedItems[0].Tag;
        }

        private Note GetSelectedNote()
        {
            Guid id = GetSelectedId();
            if (id == Guid.Empty)
            {
                return null;
            }
            return manager.GetNoteById(id);
        }

        private void ClearFilters()
        {
            txtSearch.Text = "";
            cmbFilter.SelectedIndex = 0;
            chkDate.Checked = false;
        }

        private void SetStatus(string message)
        {
            lblStatus.Text = message;
        }
    }
}
