using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ERP.Services.Legacy;

namespace ERP.Controls
{
    /// <summary>
    /// Modern 2-slot drag-and-drop voucher attachments control (images & documents, max 2 per voucher).
    /// Code-only WinForms UserControl designed to dock cleanly at the bottom of voucher forms.
    /// </summary>
    public class VoucherAttachmentsControl : UserControl
    {
        private const int MaxFiles = 2;
        private const long MaxFileBytes = 10L * 1024L * 1024L;

        private static readonly HashSet<string> AllowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".csv", ".txt"
        };

        private static readonly HashSet<string> ImageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp"
        };

        private sealed class AttachmentSlotItem
        {
            public string Key { get; set; }
            public int? AttachmentId { get; set; }
            public string LocalPath { get; set; }
            public string FileName { get; set; }
            public long FileSize { get; set; }
            public string RemoteUrl { get; set; }
            public bool IsLocal { get; set; }
        }

        private readonly VoucherAttachmentApiService _apiService = new VoucherAttachmentApiService();
        private readonly List<AttachmentSlotItem> _items = new List<AttachmentSlotItem>();
        private readonly List<int> _removedSavedIds = new List<int>();
        private readonly Panel _headerPanel = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblCounter = new Label();
        private readonly Button _btnBrowse = new Button();
        private readonly Panel _dropArea = new Panel();
        private readonly ToolTip _toolTip = new ToolTip();

        private string _endpointSegment = "receipts";
        private bool _isDragOver;
        private bool _isBusy;

        public VoucherAttachmentsControl()
        {
            DoubleBuffered = true;
            AllowDrop = true;
            Height = 76;
            Dock = DockStyle.None;
            Padding = new Padding(8, 4, 8, 6);
            BackColor = Color.FromArgb(248, 250, 252);

            BuildLayout();

            DragEnter += OnControlDragEnter;
            DragLeave += OnControlDragLeave;
            DragDrop += OnControlDragDrop;
            Resize += (s, e) => RenderSlots();
        }

        public void Configure(string endpointSegment)
        {
            if (!string.IsNullOrWhiteSpace(endpointSegment))
                _endpointSegment = endpointSegment.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Safely attaches this control at the very bottom of a WinForms TabPage/Panel that uses
        /// Anchor-based layout, shrinking stretching grids and shifting bottom-anchored controls upward
        /// so nothing is ever overlapped or hidden.
        /// </summary>
        public void AttachToContainer(Control container, string endpointSegment)
        {
            Configure(endpointSegment);
            if (container == null) return;

            const int marginBottom = 4;
            const int gapAbove = 6;
            int delta = Height + gapAbove;

            container.SuspendLayout();
            try
            {
                Control stretchingGrid = null;
                foreach (Control c in container.Controls)
                {
                    if (c == this) continue;
                    bool hasTop = (c.Anchor & AnchorStyles.Top) == AnchorStyles.Top;
                    bool hasBottom = (c.Anchor & AnchorStyles.Bottom) == AnchorStyles.Bottom;
                    if (hasTop && hasBottom)
                    {
                        stretchingGrid = c;
                        break;
                    }
                }

                int gridBottom = stretchingGrid != null ? stretchingGrid.Bottom : int.MaxValue;

                foreach (Control c in container.Controls)
                {
                    if (c == this) continue;
                    bool hasTop = (c.Anchor & AnchorStyles.Top) == AnchorStyles.Top;
                    bool hasBottom = (c.Anchor & AnchorStyles.Bottom) == AnchorStyles.Bottom;

                    if (hasTop && hasBottom)
                    {
                        c.Height = Math.Max(90, c.Height - delta);
                    }
                    else if (hasBottom || c.Top >= gridBottom - 4)
                    {
                        c.Top -= delta;
                    }
                }

                Dock = DockStyle.None;
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                Location = new Point(8, Math.Max(0, container.ClientSize.Height - Height - marginBottom));
                Size = new Size(Math.Max(200, container.ClientSize.Width - 16), Height);

                if (!container.Controls.Contains(this))
                    container.Controls.Add(this);

                BringToFront();
            }
            finally
            {
                container.ResumeLayout(true);
            }
        }

        public void ClearAttachments()
        {
            _items.Clear();
            _removedSavedIds.Clear();
            RenderSlots();
        }

        public async Task LoadForVoucherAsync(string voucherNo)
        {
            _items.Clear();
            _removedSavedIds.Clear();

            if (string.IsNullOrWhiteSpace(voucherNo))
            {
                RenderSlots();
                return;
            }

            SetBusy(true);
            try
            {
                var remote = await _apiService.GetAttachmentsAsync(_endpointSegment, voucherNo);
                foreach (var dto in remote.Take(MaxFiles))
                {
                    _items.Add(new AttachmentSlotItem
                    {
                        Key = "saved-" + dto.Id,
                        AttachmentId = dto.Id,
                        FileName = string.IsNullOrWhiteSpace(dto.FileName) ? "Attachment" : dto.FileName,
                        RemoteUrl = !string.IsNullOrWhiteSpace(dto.FileUrl) ? dto.FileUrl : dto.DownloadUrl,
                        IsLocal = false
                    });
                }
            }
            catch
            {
                // Fail-safe: do not block voucher loading if media service is unreachable
            }
            finally
            {
                SetBusy(false);
                RenderSlots();
            }
        }

        public async Task SyncForVoucherAsync(string voucherNo, bool reloadAfter = false)
        {
            if (string.IsNullOrWhiteSpace(voucherNo))
                return;

            var idsToDelete = _removedSavedIds.ToList();
            var localFiles = _items.Where(x => x.IsLocal && !string.IsNullOrWhiteSpace(x.LocalPath)).ToList();

            if (idsToDelete.Count == 0 && localFiles.Count == 0)
                return;

            SetBusy(true);
            var failures = new List<string>();
            try
            {
                foreach (var id in idsToDelete)
                {
                    try
                    {
                        await _apiService.DeleteAttachmentAsync(_endpointSegment, voucherNo, id);
                    }
                    catch
                    {
                        failures.Add("delete #" + id);
                    }
                }
                _removedSavedIds.Clear();

                foreach (var item in localFiles)
                {
                    try
                    {
                        var mediaId = await _apiService.UploadDirectAsync(_endpointSegment, item.LocalPath);
                        await _apiService.AddAttachmentAsync(_endpointSegment, voucherNo, mediaId, item.FileName, item.FileName);
                    }
                    catch
                    {
                        failures.Add(item.FileName);
                    }
                }

                if (failures.Count > 0)
                {
                    MessageBox.Show(
                        "Voucher was saved, but some attachment changes failed:\n" + string.Join(", ", failures),
                        "Attachments",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }

                if (reloadAfter)
                {
                    await LoadForVoucherAsync(voucherNo);
                }
                else
                {
                    ClearAttachments();
                }
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void BuildLayout()
        {
            _headerPanel.Dock = DockStyle.Top;
            _headerPanel.Height = 22;
            _headerPanel.BackColor = Color.Transparent;

            _lblTitle.Text = "Attachments (Optional • Max 2 images/docs)";
            _lblTitle.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            _lblTitle.ForeColor = Color.FromArgb(30, 41, 59);
            _lblTitle.AutoSize = true;
            _lblTitle.Location = new Point(0, 2);

            _btnBrowse.Text = "+ Browse";
            _btnBrowse.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            _btnBrowse.FlatStyle = FlatStyle.Flat;
            _btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(37, 99, 235);
            _btnBrowse.FlatAppearance.BorderSize = 1;
            _btnBrowse.BackColor = Color.White;
            _btnBrowse.ForeColor = Color.FromArgb(37, 99, 235);
            _btnBrowse.Size = new Size(76, 20);
            _btnBrowse.Dock = DockStyle.Right;
            _btnBrowse.Cursor = Cursors.Hand;
            _btnBrowse.Click += (s, e) => OpenFilePicker();

            _lblCounter.Text = "0 / 2";
            _lblCounter.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            _lblCounter.ForeColor = Color.FromArgb(100, 116, 139);
            _lblCounter.TextAlign = ContentAlignment.MiddleCenter;
            _lblCounter.Width = 48;
            _lblCounter.Dock = DockStyle.Right;

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_lblCounter);
            _headerPanel.Controls.Add(_btnBrowse);

            _dropArea.Dock = DockStyle.Fill;
            _dropArea.BackColor = Color.White;
            _dropArea.AllowDrop = true;
            _dropArea.Padding = new Padding(6);
            _dropArea.Paint += DropArea_Paint;
            _dropArea.DragEnter += OnControlDragEnter;
            _dropArea.DragLeave += OnControlDragLeave;
            _dropArea.DragDrop += OnControlDragDrop;

            Controls.Add(_dropArea);
            Controls.Add(_headerPanel);

            RenderSlots();
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            _btnBrowse.Enabled = !busy && _items.Count < MaxFiles;
            _lblTitle.Text = busy
                ? "Attachments (Syncing...)"
                : "Attachments (Optional • Max 2 images/docs)";
        }

        private void DropArea_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(1, 1, _dropArea.Width - 3, _dropArea.Height - 3);
            var borderColor = _isDragOver
                ? Color.FromArgb(37, 99, 235)
                : Color.FromArgb(203, 213, 225);

            if (_isDragOver)
            {
                using (var fill = new SolidBrush(Color.FromArgb(239, 246, 255)))
                    e.Graphics.FillRectangle(fill, rect);
            }

            using (var pen = new Pen(borderColor, _isDragOver ? 1.8f : 1.2f))
            {
                pen.DashStyle = _items.Count >= MaxFiles && !_isDragOver ? DashStyle.Solid : DashStyle.Dash;
                e.Graphics.DrawRectangle(pen, rect);
            }
        }

        private void RenderSlots()
        {
            _dropArea.SuspendLayout();
            try
            {
                foreach (Control c in _dropArea.Controls)
                    c.Dispose();
                _dropArea.Controls.Clear();

                _lblCounter.Text = _items.Count + " / " + MaxFiles;
                _lblCounter.ForeColor = _items.Count == 0
                    ? Color.FromArgb(100, 116, 139)
                    : _items.Count >= MaxFiles
                        ? Color.FromArgb(5, 150, 105)
                        : Color.FromArgb(37, 99, 235);

                _btnBrowse.Enabled = !_isBusy && _items.Count < MaxFiles;

                if (_items.Count == 0)
                {
                    var lblEmpty = new Label
                    {
                        Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                        ForeColor = _isDragOver ? Color.FromArgb(37, 99, 235) : Color.FromArgb(100, 116, 139),
                        Text = _isDragOver
                            ? "Release to attach file..."
                            : "Drop receipt, invoice, or document here — or click '+ Browse' (JPG, PNG, PDF, DOC, XLS • Max 2 files)",
                        Cursor = Cursors.Hand,
                        BackColor = Color.Transparent
                    };
                    lblEmpty.Click += (s, e) => OpenFilePicker();
                    _dropArea.Controls.Add(lblEmpty);
                }
                else
                {
                    var innerWidth = Math.Max(200, _dropArea.ClientSize.Width - 12);
                    var gap = 8;
                    var slotWidth = (innerWidth - gap) / 2;
                    var slotHeight = Math.Max(32, _dropArea.ClientSize.Height - 8);

                    for (int i = 0; i < _items.Count; i++)
                    {
                        var card = BuildFileCard(_items[i], slotWidth, slotHeight);
                        card.Location = new Point(6 + i * (slotWidth + gap), 4);
                        _dropArea.Controls.Add(card);
                    }

                    if (_items.Count < MaxFiles)
                    {
                        var addSlot = BuildAddSlot(slotWidth, slotHeight);
                        addSlot.Location = new Point(6 + _items.Count * (slotWidth + gap), 4);
                        _dropArea.Controls.Add(addSlot);
                    }
                }
            }
            finally
            {
                _dropArea.ResumeLayout();
                _dropArea.Invalidate();
            }
        }

        private Panel BuildFileCard(AttachmentSlotItem item, int width, int height)
        {
            var card = new Panel
            {
                Size = new Size(width, height),
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(6, 4, 6, 4)
            };

            var ext = (Path.GetExtension(item.FileName) ?? string.Empty).TrimStart('.').ToUpperInvariant();
            if (string.IsNullOrEmpty(ext)) ext = "FILE";

            var badgeColor = ext == "PDF"
                ? Color.FromArgb(220, 38, 38)
                : (ext == "DOC" || ext == "DOCX")
                    ? Color.FromArgb(37, 99, 235)
                    : (ext == "XLS" || ext == "XLSX" || ext == "CSV")
                        ? Color.FromArgb(22, 163, 74)
                        : Color.FromArgb(79, 70, 229);

            var lblBadge = new Label
            {
                Text = ext.Length > 4 ? ext.Substring(0, 4) : ext,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = badgeColor,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(38, height - 12),
                Location = new Point(6, 5),
                Cursor = Cursors.Hand
            };
            lblBadge.Click += (s, e) => OpenAttachment(item);

            var btnRemove = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(220, 38, 38),
                BackColor = Color.Transparent,
                Size = new Size(26, height - 10),
                Location = new Point(width - 32, 4),
                Cursor = Cursors.Hand
            };
            btnRemove.FlatAppearance.BorderSize = 0;
            btnRemove.Click += (s, e) => RemoveItem(item);
            _toolTip.SetToolTip(btnRemove, "Remove attachment");

            var btnOpen = new Button
            {
                Text = "View",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(37, 99, 235),
                BackColor = Color.White,
                Size = new Size(44, height - 12),
                Location = new Point(width - 80, 5),
                Cursor = Cursors.Hand
            };
            btnOpen.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnOpen.Click += (s, e) => OpenAttachment(item);
            _toolTip.SetToolTip(btnOpen, "Open / preview attachment");

            var textWidth = Math.Max(40, width - 134);
            var lblName = new Label
            {
                Text = item.FileName,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(50, 4),
                Size = new Size(textWidth, 17),
                Cursor = Cursors.Hand
            };
            lblName.Click += (s, e) => OpenAttachment(item);
            _toolTip.SetToolTip(lblName, item.FileName);

            var statusText = item.IsLocal
                ? (FormatSize(item.FileSize) + " • Pending save")
                : "Saved attachment";
            var lblMeta = new Label
            {
                Text = statusText,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Regular),
                ForeColor = item.IsLocal ? Color.FromArgb(37, 99, 235) : Color.FromArgb(5, 150, 105),
                Location = new Point(50, 21),
                Size = new Size(textWidth, 15)
            };

            card.Controls.Add(lblBadge);
            card.Controls.Add(lblName);
            card.Controls.Add(lblMeta);
            card.Controls.Add(btnOpen);
            card.Controls.Add(btnRemove);
            return card;
        }

        private Panel BuildAddSlot(int width, int height)
        {
            var slot = new Panel
            {
                Size = new Size(width, height),
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            slot.Paint += (s, e) =>
            {
                var r = new Rectangle(0, 0, slot.Width - 1, slot.Height - 1);
                using (var pen = new Pen(Color.FromArgb(203, 213, 225), 1.2f) { DashStyle = DashStyle.Dash })
                    e.Graphics.DrawRectangle(pen, r);
            };
            var lbl = new Label
            {
                Dock = DockStyle.Fill,
                Text = "+ Drop or click to add file " + (_items.Count + 1) + " of " + MaxFiles,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8F, FontStyle.Regular),
                ForeColor = Color.FromArgb(100, 116, 139),
                Cursor = Cursors.Hand
            };
            lbl.Click += (s, e) => OpenFilePicker();
            slot.Click += (s, e) => OpenFilePicker();
            slot.Controls.Add(lbl);
            return slot;
        }

        private void OpenFilePicker()
        {
            if (_isBusy || _items.Count >= MaxFiles)
                return;

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select Voucher Attachment (Max 2 files)";
                dlg.Multiselect = (MaxFiles - _items.Count) > 1;
                dlg.Filter = "Images & Documents|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.bmp;*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.csv;*.txt|Images|*.jpg;*.jpeg;*.png;*.webp;*.gif;*.bmp|PDF & Office|*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.csv;*.txt|All Files|*.*";

                if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.FileNames.Length > 0)
                {
                    AddLocalFiles(dlg.FileNames);
                }
            }
        }

        private void AddLocalFiles(IEnumerable<string> paths)
        {
            if (_isBusy) return;

            var remaining = MaxFiles - _items.Count;
            if (remaining <= 0)
            {
                MessageBox.Show("Maximum 2 attachments are allowed per voucher. Remove one to add another.", "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool hitLimit = false;
            foreach (var path in paths)
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    continue;

                if (remaining <= 0)
                {
                    hitLimit = true;
                    continue;
                }

                var ext = Path.GetExtension(path);
                if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                {
                    MessageBox.Show("\"" + Path.GetFileName(path) + "\" is not a supported image or document type.", "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    continue;
                }

                var info = new FileInfo(path);
                if (info.Length > MaxFileBytes)
                {
                    MessageBox.Show("\"" + info.Name + "\" exceeds the 10 MB file size limit.", "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    continue;
                }

                _items.Add(new AttachmentSlotItem
                {
                    Key = "local-" + Guid.NewGuid().ToString("N"),
                    LocalPath = path,
                    FileName = info.Name,
                    FileSize = info.Length,
                    IsLocal = true
                });
                remaining--;
            }

            if (hitLimit)
            {
                MessageBox.Show("Maximum 2 attachments are allowed per voucher.", "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            RenderSlots();
        }

        private void RemoveItem(AttachmentSlotItem item)
        {
            if (_isBusy) return;
            if (!item.IsLocal && item.AttachmentId.HasValue && !_removedSavedIds.Contains(item.AttachmentId.Value))
            {
                _removedSavedIds.Add(item.AttachmentId.Value);
            }
            _items.Remove(item);
            RenderSlots();
        }

        private void OpenAttachment(AttachmentSlotItem item)
        {
            try
            {
                var target = item.IsLocal ? item.LocalPath : item.RemoteUrl;
                if (string.IsNullOrWhiteSpace(target))
                {
                    MessageBox.Show("Attachment URL is not available.", "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (item.IsLocal && ImageExtensions.Contains(Path.GetExtension(item.FileName) ?? string.Empty) && File.Exists(target))
                {
                    ShowLocalImagePreview(target, item.FileName);
                    return;
                }

                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open attachment: " + ex.Message, "Attachments", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowLocalImagePreview(string filePath, string title)
        {
            using (var previewForm = new Form())
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var img = Image.FromStream(fs))
            {
                previewForm.Text = title;
                previewForm.Size = new Size(760, 560);
                previewForm.StartPosition = FormStartPosition.CenterParent;
                previewForm.BackColor = Color.FromArgb(15, 23, 42);

                var pic = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = new Bitmap(img)
                };
                previewForm.Controls.Add(pic);
                previewForm.ShowDialog(FindForm());
                pic.Image?.Dispose();
            }
        }

        private void OnControlDragEnter(object sender, DragEventArgs e)
        {
            if (!_isBusy && _items.Count < MaxFiles && e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                _isDragOver = true;
                RenderSlots();
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void OnControlDragLeave(object sender, EventArgs e)
        {
            if (_isDragOver)
            {
                _isDragOver = false;
                RenderSlots();
            }
        }

        private void OnControlDragDrop(object sender, DragEventArgs e)
        {
            _isDragOver = false;
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (dropped != null && dropped.Length > 0)
                    AddLocalFiles(dropped);
            }
            RenderSlots();
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " MB";
        }
    }
}
