using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ReNombra
{
    public partial class MainForm : Form
    {
        private readonly List<string> _files = new();
        private readonly HashSet<string> _fileSet = new(StringComparer.OrdinalIgnoreCase);
        private List<PreviewItem> _preview = new();
        private string _lastRecordId = string.Empty;
        private string _lastDestFolder = string.Empty;
        private string _autoStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        private List<string> _importedNames = new();
        private string _importPath = string.Empty;
        private readonly Dictionary<string, MetaInfo> _metaCache = new(StringComparer.OrdinalIgnoreCase);
        private bool _loadingProfile;
        // Proceso en curso (v1.2.0): barra de progreso + avisos al cerrar o
        // cambiar una configuracion mientras se procesan los archivos.
        private bool _processing;
        private bool _cancelRequested;
        private bool _configAlertDeclined;
        private bool _closeAfterProcess;

        private sealed class MetaInfo
        {
            public DateTime CreationTime;
            public DateTime LastWriteTime;
            public DateTime? ExifDate;
            public string? Id3Artist;
            public string? Id3Title;
        }

        // Controles
        private ListView lvFiles = new();
        private PictureBox picLogo = new();
        private Label lblCount = new();
        private Button btnAddFiles = new(), btnAddFolder = new(), btnRemove = new(),
            btnClear = new(), btnUp = new(), btnDown = new();
        private ComboBox cmbBaseSource = new();
        private TextBox txtBase = new();
        private Label lblOriginalNote = new();
        private Panel pnlImport = new();
        private Button btnLoadNames = new();
        private Label lblNamesInfo = new();
        private Panel pnlMeta = new();
        private RadioButton rbMetaAuto = new(), rbMetaPhoto = new(), rbMetaMusic = new();
        private CheckBox chkAddDate = new();
        private ComboBox cmbDateKind = new(), cmbDateFormat = new(), cmbDatePos = new();
        private ComboBox cmbSep = new();
        private RadioButton rbNumeric = new(), rbRoman = new(), rbAlpha = new();
        private NumericUpDown numStart = new(), numStep = new(), numDigits = new();
        private TextBox txtStartNumber = new();
        private TextBox txtStartAlpha = new();
        private TextBox txtAfterInc = new();
        private CheckBox chkLower = new();
        private TextBox txtFind = new(), txtReplace = new(), txtPrefix = new(), txtSuffix = new(), txtExt = new();
        private CheckBox chkMatchCase = new(), chkCleanSpaces = new(), chkCleanAccents = new(),
            chkSpacesToDash = new(), chkRemoveStrange = new();
        private ComboBox cmbCase = new(), cmbExt = new();
        private RadioButton rbRename = new(), rbCopy = new();
        private RadioButton rbDestAuto = new(), rbDestChoose = new();
        private TextBox txtDest = new();
        private Button btnBrowseDest = new();
        private ComboBox cmbProfiles = new();
        private TextBox txtProfileName = new();
        private Button btnSaveProfile = new(), btnDeleteProfile = new(), btnHistory = new();
        private Button btnPreview = new(), btnApply = new(), btnUndo = new(), btnOpenDest = new();
        private Label lblProgress = new();
        private ProgressBar pbProgress = new();
        private Button btnCancel = new();
        private Label lblResult = new();
        private TextBox txtLog = new();

        private sealed class PreviewItem
        {
            public string SourcePath = string.Empty;
            public string NewName = string.Empty;
            public string TargetPath = string.Empty;
            public string SkipReason = string.Empty;
            public bool HasError => !string.IsNullOrEmpty(SkipReason);
        }

        public MainForm()
        {
            Text = "ReNombra v1.2.1 — Renombrar archivos por lote";
            ClientSize = new Size(984, 898);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            FormClosing += OnFormClosing;

            BuildUi();
            WireEvents();
            RefreshProfiles();
            UpdateModeUi();
            UpdateStartUi();
            UpdateBaseSourceUi();
            RebuildPreview();
            Log("ReNombra listo. Agrega archivos o arrástralos a la lista.");
        }

        // ---------------- UI ----------------

        private void BuildUi()
        {
            // Logo + titulo
            picLogo.Location = new Point(12, 6);
            picLogo.Size = new Size(32, 32);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            try
            {
                using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("ReNombra.logo.png");
                if (stream != null)
                {
                    using var img = Image.FromStream(stream);
                    picLogo.Image = new Bitmap(img);
                }
            }
            catch { picLogo.Visible = false; }
            Controls.Add(picLogo);
            Controls.Add(new Label
            {
                Text = "ReNombra — renombra muchos archivos a la vez, con vista previa",
                Font = new Font(Font, FontStyle.Bold),
                Location = new Point(52, 10),
                Size = new Size(920, 24),
            });

            // 1. Archivos
            var gbFiles = new GroupBox { Text = "1. Archivos", Location = new Point(12, 40), Size = new Size(960, 210) };
            lvFiles.Location = new Point(10, 18);
            lvFiles.Size = new Size(700, 158);
            lvFiles.View = View.Details;
            lvFiles.FullRowSelect = true;
            lvFiles.MultiSelect = true;
            lvFiles.AllowDrop = true;
            lvFiles.Columns.Add("#", 40);
            lvFiles.Columns.Add("Archivo original", 300);
            lvFiles.Columns.Add("Nuevo nombre", 300);
            lvFiles.Columns.Add("Estado", 150);
            gbFiles.Controls.Add(lvFiles);

            Button MakeSideButton(string text, int y)
            {
                var b = new Button { Text = text, Location = new Point(720, y), Size = new Size(228, 28) };
                gbFiles.Controls.Add(b);
                return b;
            }
            btnAddFiles = MakeSideButton("Agregar archivos…", 18);
            btnAddFolder = MakeSideButton("Agregar carpeta…", 48);
            btnRemove = MakeSideButton("Quitar seleccionados", 78);
            btnClear = MakeSideButton("Limpiar lista", 108);
            btnUp = MakeSideButton("Subir ↑", 138);
            btnDown = MakeSideButton("Bajar ↓", 168);

            lblCount.Location = new Point(10, 184);
            lblCount.Size = new Size(700, 18);
            lblCount.Text = "0 archivos — también puedes arrastrar archivos o carpetas a la lista.";
            gbFiles.Controls.Add(lblCount);
            Controls.Add(gbFiles);

            // 2. Nombre base
            var gbBase = new GroupBox { Text = "2. Nombre base", Location = new Point(12, 258), Size = new Size(470, 196) };
            gbBase.Controls.Add(new Label { Text = "El nombre viene de:", Location = new Point(10, 22), Size = new Size(125, 20) });
            cmbBaseSource.Location = new Point(140, 18);
            cmbBaseSource.Size = new Size(320, 24);
            cmbBaseSource.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBaseSource.Items.AddRange(new object[]
            {
                "Texto que escribo", "Nombre original del archivo",
                "Archivo de texto importado", "Metadatos del archivo (EXIF / MP3)",
            });
            cmbBaseSource.SelectedIndex = 0;
            gbBase.Controls.Add(cmbBaseSource);

            txtBase.Location = new Point(10, 50);
            txtBase.Size = new Size(440, 24);
            txtBase.Text = "Archivo";
            gbBase.Controls.Add(txtBase);

            lblOriginalNote.Text = "Se conserva el nombre de cada archivo; solo se le agrega el incremento y lo demás.";
            lblOriginalNote.Location = new Point(10, 54);
            lblOriginalNote.Size = new Size(440, 20);
            lblOriginalNote.ForeColor = SystemColors.GrayText;
            lblOriginalNote.Visible = false;
            gbBase.Controls.Add(lblOriginalNote);

            pnlImport.Location = new Point(10, 48);
            pnlImport.Size = new Size(440, 28);
            pnlImport.Visible = false;
            btnLoadNames.Text = "Cargar lista…";
            btnLoadNames.Location = new Point(0, 0);
            btnLoadNames.Size = new Size(150, 26);
            lblNamesInfo.Text = "Sin lista cargada.";
            lblNamesInfo.Location = new Point(160, 4);
            lblNamesInfo.Size = new Size(280, 20);
            pnlImport.Controls.Add(btnLoadNames);
            pnlImport.Controls.Add(lblNamesInfo);
            gbBase.Controls.Add(pnlImport);

            pnlMeta.Location = new Point(10, 48);
            pnlMeta.Size = new Size(440, 68);
            pnlMeta.Visible = false;
            rbMetaAuto.Text = "Automático (foto por fecha EXIF, música por artista - título)";
            rbMetaAuto.Location = new Point(0, 0);
            rbMetaAuto.Size = new Size(440, 20);
            rbMetaAuto.Checked = true;
            rbMetaPhoto.Text = "Solo fotos (fecha EXIF)";
            rbMetaPhoto.Location = new Point(0, 22);
            rbMetaPhoto.Size = new Size(440, 20);
            rbMetaMusic.Text = "Solo música (artista - título de la etiqueta MP3)";
            rbMetaMusic.Location = new Point(0, 44);
            rbMetaMusic.Size = new Size(440, 20);
            pnlMeta.Controls.Add(rbMetaAuto);
            pnlMeta.Controls.Add(rbMetaPhoto);
            pnlMeta.Controls.Add(rbMetaMusic);
            gbBase.Controls.Add(pnlMeta);

            chkAddDate.Text = "Agregar la fecha del archivo al nombre";
            chkAddDate.Location = new Point(10, 124);
            chkAddDate.Size = new Size(440, 24);
            gbBase.Controls.Add(chkAddDate);
            cmbDateKind.Location = new Point(10, 150);
            cmbDateKind.Size = new Size(150, 24);
            cmbDateKind.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDateKind.Items.AddRange(new object[] { "Fecha de creación", "Fecha de modificación" });
            cmbDateKind.SelectedIndex = 0;
            cmbDateFormat.Location = new Point(170, 150);
            cmbDateFormat.Size = new Size(140, 24);
            cmbDateFormat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDateFormat.Items.AddRange(new object[] { "AAAA-MM-DD", "AAAAMMDD", "DD-MM-AAAA", "AAAA-MM-DD_HHmmss" });
            cmbDateFormat.SelectedIndex = 0;
            cmbDatePos.Location = new Point(320, 150);
            cmbDatePos.Size = new Size(130, 24);
            cmbDatePos.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDatePos.Items.AddRange(new object[] { "Antes del nombre", "Después del nombre" });
            cmbDatePos.SelectedIndex = 1;
            gbBase.Controls.Add(cmbDateKind);
            gbBase.Controls.Add(cmbDateFormat);
            gbBase.Controls.Add(cmbDatePos);
            Controls.Add(gbBase);

            // 3. Incremento y separador
            var gbIncr = new GroupBox { Text = "3. Incremento y separador", Location = new Point(494, 258), Size = new Size(478, 196) };
            gbIncr.Controls.Add(new Label { Text = "Separador:", Location = new Point(10, 22), Size = new Size(95, 20) });
            cmbSep.Location = new Point(110, 18);
            cmbSep.Size = new Size(340, 24);
            cmbSep.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSep.Items.AddRange(new object[] { "Guion  ( - )", "Guion bajo  ( _ )", "Punto  ( . )", "Sin nada" });
            cmbSep.SelectedIndex = 0;
            gbIncr.Controls.Add(cmbSep);

            rbNumeric.Text = "Numérico (1, 2, 3…)";
            rbNumeric.Location = new Point(10, 50);
            rbNumeric.Size = new Size(150, 24);
            rbNumeric.Checked = true;
            rbRoman.Text = "Romano (I, II, III…)";
            rbRoman.Location = new Point(165, 50);
            rbRoman.Size = new Size(140, 24);
            rbAlpha.Text = "Abecedario (A, B, C…)";
            rbAlpha.Location = new Point(310, 50);
            rbAlpha.Size = new Size(150, 24);
            gbIncr.Controls.Add(rbNumeric);
            gbIncr.Controls.Add(rbRoman);
            gbIncr.Controls.Add(rbAlpha);

            gbIncr.Controls.Add(new Label { Text = "Empieza en:", Location = new Point(10, 84), Size = new Size(95, 20) });
            // Inicio numerico como texto: conserva los ceros escritos
            // (000 -> 000, 001, 002...; 007 -> 007, 008, 009, 010...).
            txtStartNumber.Location = new Point(110, 80);
            txtStartNumber.Size = new Size(100, 24);
            txtStartNumber.Text = "1";
            gbIncr.Controls.Add(txtStartNumber);
            numStart.Location = new Point(110, 80);
            numStart.Size = new Size(100, 24);
            numStart.Minimum = 0;
            numStart.Maximum = 1_000_000;
            numStart.Value = 1;
            numStart.Visible = false;
            gbIncr.Controls.Add(numStart);
            txtStartAlpha.Location = new Point(110, 80);
            txtStartAlpha.Size = new Size(100, 24);
            txtStartAlpha.Text = "A";
            txtStartAlpha.Visible = false;
            gbIncr.Controls.Add(txtStartAlpha);

            gbIncr.Controls.Add(new Label { Text = "Paso:", Location = new Point(225, 84), Size = new Size(45, 20) });
            numStep.Location = new Point(272, 80);
            numStep.Size = new Size(60, 24);
            numStep.Minimum = 1;
            numStep.Maximum = 1000;
            numStep.Value = 1;
            gbIncr.Controls.Add(numStep);

            gbIncr.Controls.Add(new Label { Text = "Ceros a la izquierda:", Location = new Point(10, 114), Size = new Size(130, 20) });
            numDigits.Location = new Point(145, 110);
            numDigits.Size = new Size(60, 24);
            numDigits.Minimum = 0;
            numDigits.Maximum = 6;
            numDigits.Value = 0;
            gbIncr.Controls.Add(numDigits);
            chkLower.Text = "Minúsculas (romano / abecedario)";
            chkLower.Location = new Point(220, 112);
            chkLower.Size = new Size(240, 24);
            gbIncr.Controls.Add(chkLower);

            gbIncr.Controls.Add(new Label { Text = "Texto después:", Location = new Point(10, 144), Size = new Size(105, 20) });
            txtAfterInc.Location = new Point(120, 140);
            txtAfterInc.Size = new Size(330, 24);
            txtAfterInc.PlaceholderText = "Texto después del consecutivo (ej. Final)";
            gbIncr.Controls.Add(txtAfterInc);
            gbIncr.Controls.Add(new Label
            {
                Text = "Empieza con ceros si quieres: 000, 001, 002…",
                Location = new Point(10, 170),
                Size = new Size(450, 20),
                ForeColor = SystemColors.GrayText,
            });
            Controls.Add(gbIncr);

            // 4. Editar el nombre
            var gbEdit = new GroupBox { Text = "4. Editar el nombre", Location = new Point(12, 462), Size = new Size(470, 200) };
            gbEdit.Controls.Add(new Label { Text = "Buscar:", Location = new Point(10, 22), Size = new Size(55, 20) });
            txtFind.Location = new Point(70, 18);
            txtFind.Size = new Size(150, 24);
            gbEdit.Controls.Add(txtFind);
            gbEdit.Controls.Add(new Label { Text = "Reemplazar:", Location = new Point(230, 22), Size = new Size(80, 20) });
            txtReplace.Location = new Point(315, 18);
            txtReplace.Size = new Size(135, 24);
            gbEdit.Controls.Add(txtReplace);
            chkMatchCase.Text = "Distinguir mayúsculas y minúsculas";
            chkMatchCase.Location = new Point(10, 48);
            chkMatchCase.Size = new Size(300, 24);
            gbEdit.Controls.Add(chkMatchCase);

            gbEdit.Controls.Add(new Label { Text = "Prefijo:", Location = new Point(10, 82), Size = new Size(55, 20) });
            txtPrefix.Location = new Point(70, 78);
            txtPrefix.Size = new Size(150, 24);
            gbEdit.Controls.Add(txtPrefix);
            gbEdit.Controls.Add(new Label { Text = "Sufijo:", Location = new Point(230, 82), Size = new Size(55, 20) });
            txtSuffix.Location = new Point(290, 78);
            txtSuffix.Size = new Size(160, 24);
            gbEdit.Controls.Add(txtSuffix);

            gbEdit.Controls.Add(new Label { Text = "Mayúsculas:", Location = new Point(10, 112), Size = new Size(85, 20) });
            cmbCase.Location = new Point(100, 110);
            cmbCase.Size = new Size(200, 24);
            cmbCase.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCase.Items.AddRange(new object[] { "Sin cambio", "TODO EN MAYÚSCULAS", "todo en minúsculas", "Primera Letra De Cada Palabra" });
            cmbCase.SelectedIndex = 0;
            gbEdit.Controls.Add(cmbCase);
            chkRemoveStrange.Text = "Quitar caracteres raros";
            chkRemoveStrange.Location = new Point(310, 112);
            chkRemoveStrange.Size = new Size(150, 24);
            gbEdit.Controls.Add(chkRemoveStrange);

            chkCleanSpaces.Text = "Quitar espacios dobles";
            chkCleanSpaces.Location = new Point(10, 142);
            chkCleanSpaces.Size = new Size(150, 24);
            chkCleanAccents.Text = "Quitar acentos";
            chkCleanAccents.Location = new Point(165, 142);
            chkCleanAccents.Size = new Size(130, 24);
            chkSpacesToDash.Text = "Espacios → guiones";
            chkSpacesToDash.Location = new Point(300, 142);
            chkSpacesToDash.Size = new Size(150, 24);
            gbEdit.Controls.Add(chkCleanSpaces);
            gbEdit.Controls.Add(chkCleanAccents);
            gbEdit.Controls.Add(chkSpacesToDash);

            gbEdit.Controls.Add(new Label { Text = "Extensión:", Location = new Point(10, 172), Size = new Size(70, 20) });
            cmbExt.Location = new Point(85, 170);
            cmbExt.Size = new Size(150, 24);
            cmbExt.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbExt.Items.AddRange(new object[] { "Conservar original", "Todo en minúsculas", "TODO EN MAYÚSCULAS", "Cambiar a…", "Quitar extensión" });
            cmbExt.SelectedIndex = 0;
            gbEdit.Controls.Add(cmbExt);
            txtExt.Location = new Point(245, 170);
            txtExt.Size = new Size(80, 24);
            txtExt.Enabled = false;
            gbEdit.Controls.Add(txtExt);
            Controls.Add(gbEdit);

            // 5. Que hacer
            var gbAction = new GroupBox { Text = "5. ¿Qué hacer?", Location = new Point(494, 462), Size = new Size(478, 200) };
            rbRename.Text = "Renombrar los archivos originales";
            rbRename.Location = new Point(10, 20);
            rbRename.Size = new Size(450, 24);
            rbRename.Checked = true;
            rbCopy.Text = "Hacer una copia y renombrar las copias";
            rbCopy.Location = new Point(10, 48);
            rbCopy.Size = new Size(450, 24);
            gbAction.Controls.Add(rbRename);
            gbAction.Controls.Add(rbCopy);

            // Las radios de destino van dentro de su propio Panel: en WinForms
            // las RadioButton se agrupan por contenedor. El campo de carpeta y
            // el boton Examinar van DENTRO del mismo panel, en la fila de
            // "Elegir carpeta:", para que nada los tape (v1.0.1).
            var pnlDest = new Panel { Location = new Point(30, 76), Size = new Size(430, 56) };
            rbDestAuto.Text = "Carpeta automática junto a los archivos";
            rbDestAuto.Location = new Point(0, 0);
            rbDestAuto.Size = new Size(430, 24);
            rbDestAuto.Checked = true;
            rbDestChoose.Text = "Elegir carpeta:";
            rbDestChoose.Location = new Point(0, 28);
            rbDestChoose.Size = new Size(120, 24);
            txtDest.Location = new Point(130, 26);
            txtDest.Size = new Size(200, 24);
            btnBrowseDest.Text = "Examinar…";
            btnBrowseDest.Location = new Point(338, 26);
            btnBrowseDest.Size = new Size(88, 26);
            pnlDest.Controls.Add(rbDestAuto);
            pnlDest.Controls.Add(rbDestChoose);
            pnlDest.Controls.Add(txtDest);
            pnlDest.Controls.Add(btnBrowseDest);
            gbAction.Controls.Add(pnlDest);
            gbAction.Controls.Add(new Label
            {
                Text = "La carpeta automática se llama Renombrados_AAAA-MM-DD_HHmmss.",
                Location = new Point(30, 140),
                Size = new Size(430, 20),
                ForeColor = SystemColors.GrayText,
            });
            gbAction.Controls.Add(new Label
            {
                Text = "Si cambias la extensión, solo cambia el nombre: el archivo no se convierte.",
                Location = new Point(10, 168),
                Size = new Size(458, 20),
                ForeColor = SystemColors.GrayText,
            });
            Controls.Add(gbAction);

            // 6. Perfiles e historial
            var gbProfiles = new GroupBox { Text = "6. Perfiles e historial", Location = new Point(12, 670), Size = new Size(960, 46) };
            gbProfiles.Controls.Add(new Label { Text = "Perfil:", Location = new Point(10, 18), Size = new Size(45, 20) });
            cmbProfiles.Location = new Point(60, 16);
            cmbProfiles.Size = new Size(250, 24);
            cmbProfiles.DropDownStyle = ComboBoxStyle.DropDownList;
            gbProfiles.Controls.Add(cmbProfiles);
            txtProfileName.Location = new Point(320, 16);
            txtProfileName.Size = new Size(170, 24);
            txtProfileName.PlaceholderText = "Nombre del perfil nuevo…";
            gbProfiles.Controls.Add(txtProfileName);
            btnSaveProfile.Text = "Guardar perfil";
            btnSaveProfile.Location = new Point(500, 14);
            btnSaveProfile.Size = new Size(120, 26);
            gbProfiles.Controls.Add(btnSaveProfile);
            btnDeleteProfile.Text = "Eliminar";
            btnDeleteProfile.Location = new Point(630, 14);
            btnDeleteProfile.Size = new Size(100, 26);
            gbProfiles.Controls.Add(btnDeleteProfile);
            btnHistory.Text = "Historial…";
            btnHistory.Location = new Point(740, 14);
            btnHistory.Size = new Size(140, 26);
            gbProfiles.Controls.Add(btnHistory);
            Controls.Add(gbProfiles);

            // Barra de progreso, debajo de las configuraciones (v1.2.0)
            lblProgress.Location = new Point(12, 722);
            lblProgress.Size = new Size(960, 18);
            lblProgress.Text = "Sin proceso en curso.";
            Controls.Add(lblProgress);
            pbProgress.Location = new Point(12, 742);
            pbProgress.Size = new Size(780, 22);
            pbProgress.Minimum = 0;
            pbProgress.Maximum = 100;
            pbProgress.Value = 0;
            Controls.Add(pbProgress);
            btnCancel.Text = "Detener proceso";
            btnCancel.Location = new Point(802, 738);
            btnCancel.Size = new Size(170, 34);
            btnCancel.Enabled = false;
            Controls.Add(btnCancel);

            // Botones de accion
            btnPreview.Text = "Actualizar vista previa";
            btnPreview.Location = new Point(12, 782);
            btnPreview.Size = new Size(170, 34);
            btnApply.Text = "Renombrar archivos";
            btnApply.Location = new Point(192, 782);
            btnApply.Size = new Size(260, 34);
            btnUndo.Text = "Deshacer último cambio";
            btnUndo.Location = new Point(462, 782);
            btnUndo.Size = new Size(220, 34);
            btnUndo.Enabled = false;
            btnOpenDest.Text = "Abrir carpeta destino";
            btnOpenDest.Location = new Point(692, 782);
            btnOpenDest.Size = new Size(200, 34);
            btnOpenDest.Enabled = false;
            Controls.Add(btnPreview);
            Controls.Add(btnApply);
            Controls.Add(btnUndo);
            Controls.Add(btnOpenDest);

            lblResult.Location = new Point(12, 822);
            lblResult.Size = new Size(960, 18);
            Controls.Add(lblResult);

            txtLog.Location = new Point(12, 844);
            txtLog.Size = new Size(960, 44);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Font = new Font("Consolas", 9);
            Controls.Add(txtLog);
        }

        private void WireEvents()
        {
            btnAddFiles.Click += (_, _) => AddFilesDialog();
            btnAddFolder.Click += (_, _) => AddFolderDialog();
            btnRemove.Click += (_, _) => RemoveSelected();
            btnClear.Click += (_, _) => { _files.Clear(); _fileSet.Clear(); _metaCache.Clear(); RebuildPreview(); };
            btnUp.Click += (_, _) => MoveSelected(-1);
            btnDown.Click += (_, _) => MoveSelected(1);
            lvFiles.DragEnter += (_, e) =>
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            lvFiles.DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths) AddPaths(paths);
            };

            cmbBaseSource.SelectedIndexChanged += (_, _) => { UpdateBaseSourceUi(); RebuildPreview(); };
            txtBase.TextChanged += (_, _) => RebuildPreview();
            btnLoadNames.Click += (_, _) => LoadNamesFile();
            rbMetaAuto.CheckedChanged += (_, _) => RebuildPreview();
            rbMetaPhoto.CheckedChanged += (_, _) => RebuildPreview();
            rbMetaMusic.CheckedChanged += (_, _) => RebuildPreview();
            chkAddDate.CheckedChanged += (_, _) => { UpdateDateUi(); RebuildPreview(); };
            cmbDateKind.SelectedIndexChanged += (_, _) => RebuildPreview();
            cmbDateFormat.SelectedIndexChanged += (_, _) => RebuildPreview();
            cmbDatePos.SelectedIndexChanged += (_, _) => RebuildPreview();

            cmbSep.SelectedIndexChanged += (_, _) => RebuildPreview();
            rbNumeric.CheckedChanged += (_, _) => { UpdateStartUi(); RebuildPreview(); };
            rbRoman.CheckedChanged += (_, _) => { UpdateStartUi(); RebuildPreview(); };
            rbAlpha.CheckedChanged += (_, _) => { UpdateStartUi(); RebuildPreview(); };
            numStart.ValueChanged += (_, _) => RebuildPreview();
            txtStartNumber.TextChanged += (_, _) => RebuildPreview();
            txtStartAlpha.TextChanged += (_, _) => RebuildPreview();
            numStep.ValueChanged += (_, _) => RebuildPreview();
            numDigits.ValueChanged += (_, _) => RebuildPreview();
            chkLower.CheckedChanged += (_, _) => RebuildPreview();
            txtAfterInc.TextChanged += (_, _) => RebuildPreview();

            txtFind.TextChanged += (_, _) => RebuildPreview();
            txtReplace.TextChanged += (_, _) => RebuildPreview();
            chkMatchCase.CheckedChanged += (_, _) => RebuildPreview();
            txtPrefix.TextChanged += (_, _) => RebuildPreview();
            txtSuffix.TextChanged += (_, _) => RebuildPreview();
            cmbCase.SelectedIndexChanged += (_, _) => RebuildPreview();
            chkCleanSpaces.CheckedChanged += (_, _) => RebuildPreview();
            chkCleanAccents.CheckedChanged += (_, _) => RebuildPreview();
            chkSpacesToDash.CheckedChanged += (_, _) => RebuildPreview();
            chkRemoveStrange.CheckedChanged += (_, _) => RebuildPreview();
            cmbExt.SelectedIndexChanged += (_, _) => { txtExt.Enabled = cmbExt.SelectedIndex == 3; RebuildPreview(); };
            txtExt.TextChanged += (_, _) => RebuildPreview();

            rbRename.CheckedChanged += (_, _) => { UpdateModeUi(); RebuildPreview(); };
            rbCopy.CheckedChanged += (_, _) => { UpdateModeUi(); RebuildPreview(); };
            rbDestAuto.CheckedChanged += (_, _) => { UpdateModeUi(); RebuildPreview(); };
            rbDestChoose.CheckedChanged += (_, _) => { UpdateModeUi(); RebuildPreview(); };
            btnBrowseDest.Click += (_, _) => BrowseDest();

            cmbProfiles.SelectedIndexChanged += (_, _) => LoadSelectedProfile();
            btnSaveProfile.Click += (_, _) => SaveProfile();
            btnDeleteProfile.Click += (_, _) => DeleteProfile();
            btnHistory.Click += (_, _) => ShowHistory();

            btnPreview.Click += (_, _) => { RebuildPreview(); Log("Vista previa actualizada."); };
            btnApply.Click += (_, _) => Apply();
            btnCancel.Click += (_, _) => CancelProcess();
            btnUndo.Click += (_, _) => UndoLastOp();
            btnOpenDest.Click += (_, _) =>
            {
                if (!string.IsNullOrEmpty(_lastDestFolder) && Directory.Exists(_lastDestFolder))
                    Process.Start(new ProcessStartInfo(_lastDestFolder) { UseShellExecute = true });
            };
        }

        // ---------------- Estado de la UI ----------------

        private Renamer.IncrementKind Kind
            => rbRoman.Checked ? Renamer.IncrementKind.Roman
            : rbAlpha.Checked ? Renamer.IncrementKind.Alphabet
            : Renamer.IncrementKind.Numeric;

        private string Separator => cmbSep.SelectedIndex switch
        {
            1 => "_",
            2 => ".",
            3 => "",
            _ => "-",
        };

        private void UpdateStartUi()
        {
            // Numerico: texto (conserva los ceros escritos). Romano: numero.
            // Abecedario: letras.
            txtStartNumber.Visible = rbNumeric.Checked;
            numStart.Visible = rbRoman.Checked;
            txtStartAlpha.Visible = rbAlpha.Checked;
            chkLower.Enabled = !rbNumeric.Checked;
            numDigits.Enabled = rbNumeric.Checked;
        }

        private void UpdateModeUi()
        {
            bool copy = rbCopy.Checked;
            rbDestAuto.Enabled = copy;
            rbDestChoose.Enabled = copy;
            txtDest.Enabled = copy && rbDestChoose.Checked;
            btnBrowseDest.Enabled = copy && rbDestChoose.Checked;
            btnApply.Text = copy ? "Copiar y renombrar" : "Renombrar archivos";
        }

        private void UpdateBaseSourceUi()
        {
            int src = cmbBaseSource.SelectedIndex;
            txtBase.Visible = src == 0;
            lblOriginalNote.Visible = src == 1;
            pnlImport.Visible = src == 2;
            pnlMeta.Visible = src == 3;
        }

        private void UpdateDateUi()
        {
            bool on = chkAddDate.Checked;
            cmbDateKind.Enabled = on;
            cmbDateFormat.Enabled = on;
            cmbDatePos.Enabled = on;
        }

        private Renamer.NameOptions CurrentOptions() => new()
        {
            BaseSource = cmbBaseSource.SelectedIndex,
            BaseText = txtBase.Text,
            Separator = Separator,
            Kind = Kind,
            StartNumber = (long)numStart.Value,
            StartText = txtStartNumber.Text,
            StartAlpha = txtStartAlpha.Text,
            Step = (long)numStep.Value,
            Digits = (int)numDigits.Value,
            Lower = chkLower.Checked,
            AfterText = txtAfterInc.Text,
            Find = txtFind.Text,
            Replace = txtReplace.Text,
            MatchCase = chkMatchCase.Checked,
            Prefix = txtPrefix.Text,
            Suffix = txtSuffix.Text,
            Case = (Renamer.CaseMode)cmbCase.SelectedIndex,
            CleanSpaces = chkCleanSpaces.Checked,
            CleanAccents = chkCleanAccents.Checked,
            SpacesToDash = chkSpacesToDash.Checked,
            RemoveStrange = chkRemoveStrange.Checked,
            ExtMode = cmbExt.SelectedIndex,
            ExtText = txtExt.Text,
            AddDate = chkAddDate.Checked,
            DateKind = cmbDateKind.SelectedIndex,
            DateFormat = cmbDateFormat.SelectedIndex,
            DatePos = cmbDatePos.SelectedIndex,
            MetaMode = rbMetaPhoto.Checked ? 1 : rbMetaMusic.Checked ? 2 : 0,
        };

        private ProfileData CurrentProfileData(string name) => new()
        {
            Name = name,
            BaseSource = cmbBaseSource.SelectedIndex,
            BaseText = txtBase.Text,
            SeparatorIndex = cmbSep.SelectedIndex,
            Kind = (int)Kind,
            StartNumber = (long)numStart.Value,
            StartText = txtStartNumber.Text,
            StartAlpha = txtStartAlpha.Text,
            Step = (long)numStep.Value,
            Digits = (int)numDigits.Value,
            Lower = chkLower.Checked,
            AfterText = txtAfterInc.Text,
            Find = txtFind.Text,
            Replace = txtReplace.Text,
            MatchCase = chkMatchCase.Checked,
            Prefix = txtPrefix.Text,
            Suffix = txtSuffix.Text,
            CaseMode = cmbCase.SelectedIndex,
            CleanSpaces = chkCleanSpaces.Checked,
            CleanAccents = chkCleanAccents.Checked,
            SpacesToDash = chkSpacesToDash.Checked,
            RemoveStrange = chkRemoveStrange.Checked,
            ExtMode = cmbExt.SelectedIndex,
            ExtText = txtExt.Text,
            AddDate = chkAddDate.Checked,
            DateKind = cmbDateKind.SelectedIndex,
            DateFormat = cmbDateFormat.SelectedIndex,
            DatePos = cmbDatePos.SelectedIndex,
            MetaMode = rbMetaPhoto.Checked ? 1 : rbMetaMusic.Checked ? 2 : 0,
            ModeCopy = rbCopy.Checked,
            DestAuto = rbDestAuto.Checked,
            DestPath = txtDest.Text,
            ImportPath = _importPath,
        };

        private void ApplyProfileData(ProfileData p)
        {
            _loadingProfile = true;
            try
            {
                cmbBaseSource.SelectedIndex = Math.Clamp(p.BaseSource, 0, 3);
                txtBase.Text = p.BaseText;
                cmbSep.SelectedIndex = Math.Clamp(p.SeparatorIndex, 0, 3);
                rbNumeric.Checked = p.Kind == 0;
                rbRoman.Checked = p.Kind == 1;
                rbAlpha.Checked = p.Kind == 2;
                numStart.Value = Math.Clamp(p.StartNumber, 0, 1_000_000);
                txtStartNumber.Text = string.IsNullOrEmpty(p.StartText) ? p.StartNumber.ToString() : p.StartText;
                txtStartAlpha.Text = string.IsNullOrEmpty(p.StartAlpha) ? "A" : p.StartAlpha;
                numStep.Value = Math.Clamp(p.Step, 1, 1000);
                numDigits.Value = Math.Clamp(p.Digits, 0, 6);
                chkLower.Checked = p.Lower;
                txtAfterInc.Text = p.AfterText ?? "";
                txtFind.Text = p.Find;
                txtReplace.Text = p.Replace;
                chkMatchCase.Checked = p.MatchCase;
                txtPrefix.Text = p.Prefix;
                txtSuffix.Text = p.Suffix;
                cmbCase.SelectedIndex = Math.Clamp(p.CaseMode, 0, 3);
                chkCleanSpaces.Checked = p.CleanSpaces;
                chkCleanAccents.Checked = p.CleanAccents;
                chkSpacesToDash.Checked = p.SpacesToDash;
                chkRemoveStrange.Checked = p.RemoveStrange;
                cmbExt.SelectedIndex = Math.Clamp(p.ExtMode, 0, 4);
                txtExt.Text = p.ExtText;
                chkAddDate.Checked = p.AddDate;
                cmbDateKind.SelectedIndex = Math.Clamp(p.DateKind, 0, 1);
                cmbDateFormat.SelectedIndex = Math.Clamp(p.DateFormat, 0, 3);
                cmbDatePos.SelectedIndex = Math.Clamp(p.DatePos, 0, 1);
                rbMetaAuto.Checked = p.MetaMode == 0;
                rbMetaPhoto.Checked = p.MetaMode == 1;
                rbMetaMusic.Checked = p.MetaMode == 2;
                rbRename.Checked = !p.ModeCopy;
                rbCopy.Checked = p.ModeCopy;
                rbDestAuto.Checked = p.DestAuto;
                rbDestChoose.Checked = !p.DestAuto;
                txtDest.Text = p.DestPath;
                if (!string.IsNullOrEmpty(p.ImportPath) && File.Exists(p.ImportPath))
                    LoadNamesFromFile(p.ImportPath);
            }
            finally { _loadingProfile = false; }
            UpdateModeUi();
            UpdateStartUi();
            UpdateBaseSourceUi();
            UpdateDateUi();
            txtExt.Enabled = cmbExt.SelectedIndex == 3;
            RebuildPreview();
        }

        // ---------------- Archivos ----------------

        private void AddFilesDialog()
        {
            using var dlg = new OpenFileDialog { Multiselect = true, Filter = "Todos los archivos (*.*)|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK) AddPaths(dlg.FileNames);
        }

        private void AddFolderDialog()
        {
            using var dlg = new FolderBrowserDialog { Description = "Elige la carpeta cuyos archivos quieres renombrar (solo los de esa carpeta, sin subcarpetas)." };
            if (dlg.ShowDialog() == DialogResult.OK) AddPaths(new[] { dlg.SelectedPath });
        }

        private void AddPaths(IEnumerable<string> paths)
        {
            if (_processing) { RebuildPreview(); return; }
            int added = 0;
            foreach (string p in paths)
            {
                if (Directory.Exists(p))
                {
                    foreach (string f in Directory.GetFiles(p).OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
                        if (_fileSet.Add(f)) { _files.Add(f); added++; }
                }
                else if (File.Exists(p))
                {
                    if (_fileSet.Add(p)) { _files.Add(p); added++; }
                }
            }
            if (added > 0)
            {
                _metaCache.Clear();
                Log($"Se agregaron {added} archivo(s). Total en la lista: {_files.Count}.");
            }
            RebuildPreview();
        }

        private void RemoveSelected()
        {
            if (lvFiles.SelectedIndices.Count == 0) return;
            var doomed = lvFiles.SelectedIndices.Cast<int>().OrderByDescending(i => i).ToList();
            foreach (int i in doomed)
            {
                if (i >= 0 && i < _files.Count)
                {
                    _metaCache.Remove(_files[i]);
                    _fileSet.Remove(_files[i]);
                    _files.RemoveAt(i);
                }
            }
            RebuildPreview();
        }

        private void MoveSelected(int delta)
        {
            if (lvFiles.SelectedIndices.Count != 1) return;
            int i = lvFiles.SelectedIndices[0];
            int j = i + delta;
            if (j < 0 || j >= _files.Count) return;
            (_files[i], _files[j]) = (_files[j], _files[i]);
            RebuildPreview();
            lvFiles.Items[j].Selected = true;
            lvFiles.Items[j].Focused = true;
        }

        private void BrowseDest()
        {
            using var dlg = new FolderBrowserDialog { Description = "Elige dónde guardar las copias renombradas." };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtDest.Text = dlg.SelectedPath;
                rbDestChoose.Checked = true;
                RebuildPreview();
            }
        }

        private void LoadNamesFile()
        {
            using var dlg = new OpenFileDialog { Filter = "Archivo de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK) LoadNamesFromFile(dlg.FileName);
        }

        private void LoadNamesFromFile(string path)
        {
            try
            {
                _importedNames = File.ReadAllLines(path).ToList();
                _importPath = path;
                lblNamesInfo.Text = $"Lista cargada: {_importedNames.Count} nombre(s) — {Path.GetFileName(path)}";
                Log($"Lista de nombres cargada ({_importedNames.Count} líneas): {path}");
            }
            catch (Exception ex)
            {
                _importedNames = new List<string>();
                _importPath = string.Empty;
                lblNamesInfo.Text = "No se pudo leer la lista.";
                MessageBox.Show("No se pudo leer el archivo de texto:\n" + ex.Message, "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RebuildPreview();
        }

        // ---------------- Metadatos (con cache por archivo) ----------------

        private MetaInfo GetMetaInfo(string path)
        {
            if (_metaCache.TryGetValue(path, out var cached)) return cached;
            var info = new MetaInfo();
            try
            {
                var fi = new FileInfo(path);
                info.CreationTime = fi.CreationTime;
                info.LastWriteTime = fi.LastWriteTime;
                string ext = fi.Extension;
                bool isImage = ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".tif", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".tiff", StringComparison.OrdinalIgnoreCase);
                bool isAudio = ext.Equals(".mp3", StringComparison.OrdinalIgnoreCase);
                if (isImage && MetadataReader.TryGetExifDate(path, out DateTime exif))
                    info.ExifDate = exif;
                if (isAudio && MetadataReader.TryGetId3(path, out string artist, out string title))
                {
                    info.Id3Artist = artist;
                    info.Id3Title = title;
                }
            }
            catch { }
            _metaCache[path] = info;
            return info;
        }

        // ---------------- Vista previa ----------------

        private string DestFolderPreview()
        {
            if (rbDestChoose.Checked && !string.IsNullOrWhiteSpace(txtDest.Text))
                return txtDest.Text.Trim();
            if (_files.Count == 0) return string.Empty;
            string dir = Path.GetDirectoryName(_files[0]) ?? string.Empty;
            return Path.Combine(dir, Renamer.AutoFolderName(DateTime.Now));
        }

        private void RebuildPreview()
        {
            if (_processing)
            {
                // Cambiar una configuracion durante el proceso: avisar de que
                // se detendra todo antes de hacerlo (v1.2.0). La vista previa
                // no se reconstruye hasta que el proceso termine.
                if (!_cancelRequested && !_configAlertDeclined)
                {
                    var r = MessageBox.Show(
                        "Estás cambiando la configuración durante el proceso.\n\n" +
                        "Si detienes, se detendrá todo: los archivos ya procesados quedan como están y el resto no se procesará.\n\n" +
                        "¿Detener todo el proceso?",
                        "ReNombra", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r == DialogResult.Yes)
                    {
                        _cancelRequested = true;
                        btnCancel.Enabled = false;
                        lblProgress.Text = "Deteniendo…";
                    }
                    else _configAlertDeclined = true;
                }
                return;
            }
            _preview = new List<PreviewItem>();
            lvFiles.Items.Clear();

            var options = CurrentOptions();
            bool copyMode = rbCopy.Checked;
            string destPreview = copyMode ? DestFolderPreview() : string.Empty;

            var seenTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _files.Count; i++)
            {
                string src = _files[i];
                var meta = GetMetaInfo(src);
                var req = new Renamer.NameRequest
                {
                    Index = i,
                    SourcePath = src,
                    OriginalName = Path.GetFileNameWithoutExtension(src),
                    OriginalExt = Path.GetExtension(src),
                    CreationTime = meta.CreationTime,
                    LastWriteTime = meta.LastWriteTime,
                    ImportedName = i < _importedNames.Count ? _importedNames[i] : null,
                    HasImportedName = i < _importedNames.Count,
                    ExifDate = meta.ExifDate,
                    Id3Artist = meta.Id3Artist,
                    Id3Title = meta.Id3Title,
                    Options = options,
                };
                var (newName, skip) = Renamer.BuildName(req);
                var item = new PreviewItem { SourcePath = src, NewName = newName, SkipReason = skip ?? "" };
                if (skip == null)
                {
                    item.TargetPath = copyMode
                        ? Path.Combine(destPreview, item.NewName)
                        : Path.Combine(Path.GetDirectoryName(src) ?? string.Empty, item.NewName);
                    if (string.Equals(item.NewName, Path.GetFileName(src), StringComparison.OrdinalIgnoreCase))
                        item.SkipReason = "Ya tiene ese nombre.";
                    else if (!seenTargets.Add(item.TargetPath))
                        item.SkipReason = "Nombre duplicado en este lote.";
                    else if (!copyMode && File.Exists(item.TargetPath))
                        item.SkipReason = "Ya existe un archivo con ese nombre (se omitirá).";
                    else if (copyMode && !string.IsNullOrEmpty(destPreview) && File.Exists(item.TargetPath))
                        item.SkipReason = "Ya existe un archivo con ese nombre en el destino (se omitirá).";
                }
                _preview.Add(item);

                var row = new ListViewItem((i + 1).ToString());
                row.SubItems.Add(Path.GetFileName(src));
                row.SubItems.Add(item.NewName.Length > 0 ? item.NewName : "—");
                row.SubItems.Add(item.HasError ? item.SkipReason : "Listo");
                lvFiles.Items.Add(row);
            }

            lblCount.Text = _files.Count == 0
                ? "0 archivos — también puedes arrastrar archivos o carpetas a la lista."
                : $"{_files.Count} archivo(s) en la lista. La vista previa se actualiza sola; nada se renombra hasta pulsar \"{btnApply.Text}\".";
        }

        // ---------------- Aplicar / Deshacer ----------------

        private void Apply()
        {
            if (_processing) return;
            if (_files.Count == 0)
            {
                MessageBox.Show("Primero agrega archivos a la lista.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            RebuildPreview();
            bool copyMode = rbCopy.Checked;
            var options = CurrentOptions();

            string destFolder = string.Empty;
            if (copyMode)
            {
                if (rbDestChoose.Checked)
                {
                    destFolder = txtDest.Text.Trim();
                    if (string.IsNullOrEmpty(destFolder))
                    {
                        MessageBox.Show("Elige la carpeta donde guardar las copias.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                }
                else
                {
                    _autoStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string dir = Path.GetDirectoryName(_files[0]) ?? string.Empty;
                    destFolder = Path.Combine(dir, Renamer.AutoFolderName(DateTime.Now));
                }
                try { Directory.CreateDirectory(destFolder); }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo crear la carpeta destino:\n" + ex.Message, "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            var todo = _preview.Where(p => !p.HasError).ToList();
            if (todo.Count == 0)
            {
                MessageBox.Show("No hay archivos listos para procesar. Revisa los avisos en la columna Estado.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string verb = copyMode ? "copiar y renombrar" : "renombrar";
            string msg = $"Se van a {verb} {todo.Count} archivo(s)" +
                (copyMode ? $"\n\nDestino: {destFolder}" : " en su misma carpeta");
            if (options.ExtMode == 3 && !string.IsNullOrWhiteSpace(options.ExtText))
            {
                string newExt = "." + Renamer.SanitizeExtension(options.ExtText);
                int changed = todo.Count(p => !string.Equals(Path.GetExtension(p.SourcePath), newExt, StringComparison.OrdinalIgnoreCase));
                if (changed > 0)
                    msg += $"\n\nAVISO: a {changed} archivo(s) se les cambia la extensión a {newExt}. Esto solo cambia el nombre, no convierte el contenido del archivo.";
            }
            if (options.ExtMode == 4)
            {
                int changed = todo.Count(p => Path.GetExtension(p.SourcePath).Length > 0);
                if (changed > 0)
                    msg += $"\n\nAVISO: a {changed} archivo(s) se les quitará la extensión. Algunos programas podrían no reconocerlos después.";
            }
            msg += "\n\n¿Continuar?";
            if (MessageBox.Show(msg, "ReNombra", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var items = new List<HistoryItem>();
            int ok = 0, fail = 0, processed = 0;
            var newPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            _processing = true;
            _cancelRequested = false;
            _configAlertDeclined = false;
            _closeAfterProcess = false;
            SetProcessingUi(true);
            pbProgress.Maximum = Math.Max(1, todo.Count);
            pbProgress.Value = 0;
            lblProgress.Text = $"Procesando 0 de {todo.Count}…";
            Log($"Proceso iniciado: {todo.Count} archivo(s).");

            foreach (var item in todo)
            {
                if (_cancelRequested) break;
                string target = copyMode
                    ? Path.Combine(destFolder, item.NewName)
                    : item.TargetPath;
                try
                {
                    if (copyMode) File.Copy(item.SourcePath, target, overwrite: false);
                    else File.Move(item.SourcePath, target);
                    items.Add(new HistoryItem { From = item.SourcePath, To = target, WasCopy = copyMode });
                    if (!copyMode) newPaths[item.SourcePath] = target;
                    ok++;
                    Log($"{(copyMode ? "Copiado" : "Renombrado")}: {Path.GetFileName(item.SourcePath)} → {item.NewName}");
                }
                catch (Exception ex)
                {
                    fail++;
                    Log($"ERROR con {Path.GetFileName(item.SourcePath)}: {ex.Message}");
                }
                processed++;
                pbProgress.Value = Math.Min(processed, pbProgress.Maximum);
                lblProgress.Text = $"Procesando {processed} de {todo.Count}: {item.NewName}";
                Application.DoEvents();
            }

            bool cancelled = _cancelRequested && processed < todo.Count;
            _processing = false;
            lblProgress.Text = cancelled
                ? $"Proceso detenido: {processed} de {todo.Count} archivo(s)."
                : $"Proceso terminado: {processed} de {todo.Count} archivo(s).";
            if (cancelled)
                Log($"Proceso detenido en {processed} de {todo.Count}. Lo ya procesado quedó aplicado y se puede deshacer desde el Historial.");

            if (items.Count > 0)
            {
                var record = HistoryStore.Append(copyMode ? "Copiar" : "Renombrar", items);
                _lastRecordId = record.Id;
            }
            if (copyMode && items.Count > 0)
                _lastDestFolder = destFolder;
            if (!copyMode && newPaths.Count > 0)
            {
                for (int i = 0; i < _files.Count; i++)
                {
                    if (newPaths.TryGetValue(_files[i], out string? np) && np != null)
                    {
                        _metaCache.Remove(_files[i]);
                        _fileSet.Remove(_files[i]);
                        _files[i] = np;
                        _fileSet.Add(np);
                    }
                }
            }
            SetProcessingUi(false);
            UpdateModeUi();

            int skipped = _preview.Count(p => p.HasError);
            lblResult.Text = (cancelled ? "Detenido. " : "") + (copyMode
                ? $"Copias creadas: {ok}. Errores: {fail}. Omitidos: {skipped}. Destino: {destFolder}"
                : $"Renombrados: {ok}. Errores: {fail}. Omitidos: {skipped}.");
            Log(lblResult.Text);
            if (items.Count > 0)
                Log("Operación guardada en el Historial: se puede deshacer desde ahí aunque cierres el programa.");
            if (fail > 0) Log("Revisa los errores arriba; los demás archivos sí se procesaron.");
            RebuildPreview();
            if (_closeAfterProcess) { Close(); return; }
            MessageBox.Show(lblResult.Text, "ReNombra", MessageBoxButtons.OK,
                fail > 0 || cancelled ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        private void SetProcessingUi(bool processing)
        {
            btnAddFiles.Enabled = !processing;
            btnAddFolder.Enabled = !processing;
            btnRemove.Enabled = !processing;
            btnClear.Enabled = !processing;
            btnUp.Enabled = !processing;
            btnDown.Enabled = !processing;
            btnLoadNames.Enabled = !processing;
            cmbProfiles.Enabled = !processing;
            txtProfileName.Enabled = !processing;
            btnSaveProfile.Enabled = !processing;
            btnDeleteProfile.Enabled = !processing;
            btnHistory.Enabled = !processing;
            btnPreview.Enabled = !processing;
            btnApply.Enabled = !processing;
            btnUndo.Enabled = !processing && !string.IsNullOrEmpty(_lastRecordId);
            btnOpenDest.Enabled = !processing && !string.IsNullOrEmpty(_lastDestFolder);
            btnCancel.Enabled = processing;
            // Las configuraciones quedan habilitadas a proposito: si el usuario
            // cambia alguna durante el proceso, RebuildPreview avisa de que
            // se detendra todo (v1.2.0).
        }

        private void CancelProcess()
        {
            if (!_processing || _cancelRequested) return;
            if (MessageBox.Show(
                "Se detendrá todo el proceso: los archivos ya procesados quedan como están y el resto no se procesará.\n\n¿Detener?",
                "ReNombra", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            _cancelRequested = true;
            btnCancel.Enabled = false;
            lblProgress.Text = "Deteniendo…";
        }

        private void OnFormClosing(object? sender, FormClosingEventArgs e)
        {
            if (!_processing) return;
            var r = MessageBox.Show(
                "Hay un proceso en curso.\n\n" +
                "Si cierras el programa, se detendrá todo: los archivos ya procesados quedan como están y el resto no se procesará.\n\n" +
                "¿Cerrar de todos modos?",
                "ReNombra", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            // Esperar a que el bucle se detenga; Apply cierra al terminar.
            _cancelRequested = true;
            _closeAfterProcess = true;
            btnCancel.Enabled = false;
            lblProgress.Text = "Deteniendo…";
            e.Cancel = true;
        }

        private void RemapFilesAfterUndo(HistoryRecord rec)
        {
            var back = rec.Items.Where(x => !x.WasCopy)
                .ToDictionary(x => x.To, x => x.From, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _files.Count; i++)
            {
                if (back.TryGetValue(_files[i], out string? orig) && orig != null)
                {
                    _metaCache.Remove(_files[i]);
                    _fileSet.Remove(_files[i]);
                    _files[i] = orig;
                    _fileSet.Add(orig);
                }
            }
        }

        private void UndoLastOp()
        {
            if (string.IsNullOrEmpty(_lastRecordId)) return;
            var rec = HistoryStore.Find(_lastRecordId);
            if (rec == null || rec.Undone)
            {
                btnUndo.Enabled = false;
                _lastRecordId = string.Empty;
                return;
            }
            var (ok, fail) = HistoryStore.UndoRecord(rec);
            RemapFilesAfterUndo(rec);
            _lastRecordId = string.Empty;
            btnUndo.Enabled = false;
            lblResult.Text = fail == 0
                ? $"Deshacer: {ok} archivo(s) volvieron a su estado anterior."
                : $"Deshacer: {ok} revertido(s), {fail} error(es).";
            Log(lblResult.Text);
            RebuildPreview();
        }

        // ---------------- Perfiles e historial ----------------

        private void RefreshProfiles()
        {
            _loadingProfile = true;
            try
            {
                string? selected = cmbProfiles.SelectedItem as string;
                cmbProfiles.Items.Clear();
                foreach (string name in ProfileStore.ListNames()) cmbProfiles.Items.Add(name);
                if (selected != null && cmbProfiles.Items.Contains(selected))
                    cmbProfiles.SelectedItem = selected;
            }
            finally { _loadingProfile = false; }
        }

        private void LoadSelectedProfile()
        {
            if (_loadingProfile) return;
            if (cmbProfiles.SelectedItem is not string name) return;
            var p = ProfileStore.Load(name);
            if (p == null)
            {
                MessageBox.Show("No se pudo cargar ese perfil.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            ApplyProfileData(p);
            Log($"Perfil cargado: {name}");
        }

        private void SaveProfile()
        {
            string name = txtProfileName.Text.Trim();
            if (string.IsNullOrEmpty(name) && cmbProfiles.SelectedItem is string selected)
                name = selected;
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Escribe un nombre para el perfil en el cuadro de texto.", "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var profile = CurrentProfileData(name);
            try
            {
                ProfileStore.Save(profile);
                RefreshProfiles();
                cmbProfiles.SelectedItem = name;
                txtProfileName.Text = "";
                Log($"Perfil guardado: {name}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar el perfil:\n" + ex.Message, "ReNombra", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteProfile()
        {
            if (cmbProfiles.SelectedItem is not string name) return;
            if (MessageBox.Show($"Se elimina el perfil \"{name}\".\n\n¿Continuar?", "ReNombra",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            ProfileStore.Delete(name);
            RefreshProfiles();
            Log($"Perfil eliminado: {name}");
        }

        private void ShowHistory()
        {
            using var form = new HistorialForm();
            form.ShowDialog(this);
            if (form.LastUndone != null)
            {
                RemapFilesAfterUndo(form.LastUndone);
                Log("Se deshizo una operación del historial; la lista se actualizó.");
                RebuildPreview();
            }
        }

        private void Log(string msg)
        {
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}\r\n");
        }
    }
}
