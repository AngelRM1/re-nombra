using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ReNombra
{
    /// <summary>Ventana del historial: muestra las ultimas operaciones y
    /// permite deshacer la seleccionada aunque el programa se haya cerrado.</summary>
    public partial class HistorialForm : Form
    {
        public HistoryRecord? LastUndone { get; private set; }

        private ListView lvHistory = new();
        private Button btnUndo = new(), btnClear = new(), btnClose = new();

        public HistorialForm()
        {
            Text = "ReNombra — Historial de operaciones";
            ClientSize = new Size(640, 380);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            lvHistory.Location = new Point(12, 12);
            lvHistory.Size = new Size(616, 300);
            lvHistory.View = View.Details;
            lvHistory.FullRowSelect = true;
            lvHistory.MultiSelect = false;
            lvHistory.Columns.Add("Fecha", 150);
            lvHistory.Columns.Add("Qué se hizo", 110);
            lvHistory.Columns.Add("Archivos", 80);
            lvHistory.Columns.Add("Estado", 120);
            Controls.Add(lvHistory);

            btnUndo.Text = "Deshacer seleccionado";
            btnUndo.Location = new Point(12, 326);
            btnUndo.Size = new Size(180, 34);
            btnUndo.Click += (_, _) => UndoSelected();
            btnClear.Text = "Limpiar historial";
            btnClear.Location = new Point(202, 326);
            btnClear.Size = new Size(150, 34);
            btnClear.Click += (_, _) =>
            {
                if (MessageBox.Show("Se borra todo el historial. Las operaciones ya hechas no se pueden deshacer después.\n\n¿Continuar?",
                    "ReNombra", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                HistoryStore.Clear();
                RefreshList();
            };
            btnClose.Text = "Cerrar";
            btnClose.Location = new Point(528, 326);
            btnClose.Size = new Size(100, 34);
            btnClose.Click += (_, _) => Close();
            Controls.Add(btnUndo);
            Controls.Add(btnClear);
            Controls.Add(btnClose);

            RefreshList();
        }

        private void RefreshList()
        {
            lvHistory.Items.Clear();
            foreach (var rec in HistoryStore.LoadAll())
            {
                var row = new ListViewItem(rec.When.ToString("yyyy-MM-dd HH:mm"));
                row.SubItems.Add(rec.Mode);
                row.SubItems.Add(rec.Items.Count.ToString());
                row.SubItems.Add(rec.Undone ? "Deshecho" : "Aplicado");
                row.Tag = rec;
                lvHistory.Items.Add(row);
            }
            btnUndo.Enabled = lvHistory.Items.Count > 0;
        }

        private void UndoSelected()
        {
            if (lvHistory.SelectedItems.Count == 0) return;
            if (lvHistory.SelectedItems[0].Tag is not HistoryRecord rec) return;
            if (rec.Undone)
            {
                MessageBox.Show("Esta operación ya fue deshecha.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var (ok, fail) = HistoryStore.UndoRecord(rec);
            LastUndone = rec;
            MessageBox.Show(fail == 0
                ? $"Deshecho: {ok} archivo(s) volvieron a su estado anterior."
                : $"Deshechos: {ok}. No se pudieron revertir: {fail} (quizá el archivo ya no existe o se movió).",
                "ReNombra", MessageBoxButtons.OK,
                fail == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            RefreshList();
        }
    }
}
