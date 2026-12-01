using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ClipTyper
{
    public class MainForm : Form
    {
        private const int HOTKEY_ID = 9001;

        // UI Controls
        private Panel _headerPanel;
        private Label _titleLabel;
        private Label _subtitleLabel;
        private Label _hotkeyBadge;

        private Label _clipLabel;
        private TextBox _clipTextBox;
        private Label _clipStatsLabel;

        private FlowLayoutPanel _clipActionsPanel;
        private Button _refreshClipBtn;
        private Button _clearClipBtn;
        private Button _sampleTextBtn;

        private GroupBox _settingsGroup;
        private CheckBox _alwaysOnTopCheck;
        private CheckBox _minimizeToTrayCheck;
        private CheckBox _soundCuesCheck;
        private Label _speedLabel;
        private ComboBox _speedCombo;
        private Label _countdownLabel;
        private ComboBox _countdownCombo;

        private Button _sendBtn;
        private Button _cancelBtn;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripProgressBar _progressBar;

        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _trayMenu;

        // Backend
        private TypingEngine _typingEngine;
        private CountdownOverlay _activeOverlay;
        private bool _isClipboardListening = false;
        private string _currentClipboardText = "";

        public MainForm()
        {
            InitializeComponent();
            InitializeTray();

            _typingEngine = new TypingEngine();
            _typingEngine.ProgressChanged += OnTypingProgress;
            _typingEngine.Completed += OnTypingCompleted;
        }

        private void InitializeComponent()
        {
            this.Text = "ClipTyper - Keystroke Sender";
            this.ClientSize = new Size(490, 570);
            this.MinimumSize = new Size(460, 540);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(17, 24, 39); // Slate-900
            this.ForeColor = Color.FromArgb(243, 244, 246);
            this.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            this.DoubleBuffered = true;

            // Try to load embedded icon
            try
            {
                if (System.IO.File.Exists("app.ico"))
                {
                    this.Icon = new Icon("app.ico");
                }
            }
            catch { }

            // 1. Header Panel (Dock = Top)
            _headerPanel = new Panel();
            _headerPanel.Dock = DockStyle.Top;
            _headerPanel.Height = 65;
            _headerPanel.BackColor = Color.FromArgb(24, 32, 47);
            _headerPanel.Padding = new Padding(16, 10, 16, 10);

            _titleLabel = new Label();
            _titleLabel.Text = "ClipTyper";
            _titleLabel.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            _titleLabel.ForeColor = Color.FromArgb(255, 255, 255);
            _titleLabel.AutoSize = true;
            _titleLabel.Location = new Point(14, 10);

            _subtitleLabel = new Label();
            _subtitleLabel.Text = "Realistic Human Keystroke Simulator";
            _subtitleLabel.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            _subtitleLabel.ForeColor = Color.FromArgb(156, 163, 175);
            _subtitleLabel.AutoSize = true;
            _subtitleLabel.Location = new Point(15, 36);

            _hotkeyBadge = new Label();
            _hotkeyBadge.Text = "Hotkey: Ctrl + Alt + C";
            _hotkeyBadge.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
            _hotkeyBadge.ForeColor = Color.FromArgb(59, 130, 246);
            _hotkeyBadge.BackColor = Color.FromArgb(30, 58, 138);
            _hotkeyBadge.Padding = new Padding(8, 4, 8, 4);
            _hotkeyBadge.AutoSize = true;
            _hotkeyBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _hotkeyBadge.Location = new Point(this.ClientSize.Width - 175, 16);

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_subtitleLabel);
            _headerPanel.Controls.Add(_hotkeyBadge);

            // 2. Status Strip (Dock = Bottom)
            _statusStrip = new StatusStrip();
            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.BackColor = Color.FromArgb(24, 32, 47);
            _statusStrip.SizingGrip = false;

            _statusLabel = new ToolStripStatusLabel();
            _statusLabel.Text = "Ready | Click Send or press Ctrl + Alt + C";
            _statusLabel.ForeColor = Color.FromArgb(209, 213, 219);
            _statusLabel.Spring = true;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;

            _progressBar = new ToolStripProgressBar();
            _progressBar.Width = 100;
            _progressBar.Visible = false;

            _statusStrip.Items.Add(_statusLabel);
            _statusStrip.Items.Add(_progressBar);

            // 3. Main Content Container (Dock = Fill)
            Panel contentPanel = new Panel();
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(16, 12, 16, 8);

            // Clipboard Header Row (with title and quick send button)
            Panel clipHeaderPanel = new Panel();
            clipHeaderPanel.Dock = DockStyle.Top;
            clipHeaderPanel.Height = 28;

            _clipLabel = new Label();
            _clipLabel.Text = "Clipboard Content Preview (Auto-Synced):";
            _clipLabel.Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold);
            _clipLabel.ForeColor = Color.FromArgb(229, 231, 235);
            _clipLabel.AutoSize = true;
            _clipLabel.Location = new Point(0, 5);
            clipHeaderPanel.Controls.Add(_clipLabel);

            Button quickSendBtn = CreateSmallButton("▶ Send (5s)", Color.FromArgb(37, 99, 235));
            quickSendBtn.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
            quickSendBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            quickSendBtn.Location = new Point(460 - 95, 2);
            quickSendBtn.Click += delegate { StartCountdownAndSend(); };
            clipHeaderPanel.Controls.Add(quickSendBtn);

            contentPanel.Controls.Add(clipHeaderPanel);

            // Clipboard TextBox
            _clipTextBox = new TextBox();
            _clipTextBox.Multiline = true;
            _clipTextBox.ScrollBars = ScrollBars.Vertical;
            _clipTextBox.Font = new Font("Consolas", 9.5f, FontStyle.Regular);
            _clipTextBox.BackColor = Color.FromArgb(31, 41, 55);
            _clipTextBox.ForeColor = Color.FromArgb(243, 244, 246);
            _clipTextBox.BorderStyle = BorderStyle.FixedSingle;
            _clipTextBox.Dock = DockStyle.Top;
            _clipTextBox.Height = 100;
            _clipTextBox.Margin = new Padding(0, 4, 0, 4);
            _clipTextBox.TextChanged += delegate { UpdateStats(); };
            contentPanel.Controls.Add(_clipTextBox);

            // Stats Label below TextBox
            _clipStatsLabel = new Label();
            _clipStatsLabel.Text = "0 characters | 0 lines | ~0s typing time";
            _clipStatsLabel.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            _clipStatsLabel.ForeColor = Color.FromArgb(156, 163, 175);
            _clipStatsLabel.AutoSize = true;
            _clipStatsLabel.Dock = DockStyle.Top;
            _clipStatsLabel.Padding = new Padding(0, 4, 0, 6);
            contentPanel.Controls.Add(_clipStatsLabel);

            // Clipboard Action Buttons Row
            _clipActionsPanel = new FlowLayoutPanel();
            _clipActionsPanel.Dock = DockStyle.Top;
            _clipActionsPanel.Height = 32;
            _clipActionsPanel.FlowDirection = FlowDirection.LeftToRight;

            _refreshClipBtn = CreateSmallButton("Refresh", Color.FromArgb(55, 65, 81));
            _refreshClipBtn.Click += delegate { ReadClipboard(); };

            _clearClipBtn = CreateSmallButton("Clear", Color.FromArgb(55, 65, 81));
            _clearClipBtn.Click += delegate { _clipTextBox.Text = ""; };

            _sampleTextBtn = CreateSmallButton("Load Sample Text", Color.FromArgb(55, 65, 81));
            _sampleTextBtn.Click += delegate {
                _clipTextBox.Text = "Hello World! This is a test of ClipTyper human keystrokes.\r\nIt types naturally with realistic pauses, dwell times, and speed variations!";
                Clipboard.SetText(_clipTextBox.Text);
            };

            _clipActionsPanel.Controls.Add(_refreshClipBtn);
            _clipActionsPanel.Controls.Add(_clearClipBtn);
            _clipActionsPanel.Controls.Add(_sampleTextBtn);
            contentPanel.Controls.Add(_clipActionsPanel);

            // 4. Settings Group
            _settingsGroup = new GroupBox();
            _settingsGroup.Text = "Configuration & Persistence";
            _settingsGroup.ForeColor = Color.FromArgb(209, 213, 219);
            _settingsGroup.Dock = DockStyle.Top;
            _settingsGroup.Height = 135;
            _settingsGroup.Padding = new Padding(12);

            _alwaysOnTopCheck = new CheckBox();
            _alwaysOnTopCheck.Text = "Always on Top (Persistent)";
            _alwaysOnTopCheck.Checked = true;
            _alwaysOnTopCheck.ForeColor = Color.FromArgb(243, 244, 246);
            _alwaysOnTopCheck.AutoSize = true;
            _alwaysOnTopCheck.Location = new Point(14, 24);
            _alwaysOnTopCheck.CheckedChanged += delegate { this.TopMost = _alwaysOnTopCheck.Checked; };

            _minimizeToTrayCheck = new CheckBox();
            _minimizeToTrayCheck.Text = "Minimize to System Tray";
            _minimizeToTrayCheck.Checked = true;
            _minimizeToTrayCheck.ForeColor = Color.FromArgb(243, 244, 246);
            _minimizeToTrayCheck.AutoSize = true;
            _minimizeToTrayCheck.Location = new Point(14, 54);

            _soundCuesCheck = new CheckBox();
            _soundCuesCheck.Text = "Countdown Beeps";
            _soundCuesCheck.Checked = true;
            _soundCuesCheck.ForeColor = Color.FromArgb(243, 244, 246);
            _soundCuesCheck.AutoSize = true;
            _soundCuesCheck.Location = new Point(14, 84);

            _speedLabel = new Label();
            _speedLabel.Text = "Typing Speed:";
            _speedLabel.ForeColor = Color.FromArgb(209, 213, 219);
            _speedLabel.AutoSize = true;
            _speedLabel.Location = new Point(220, 22);

            _speedCombo = new ComboBox();
            _speedCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _speedCombo.BackColor = Color.FromArgb(31, 41, 55);
            _speedCombo.ForeColor = Color.FromArgb(243, 244, 246);
            _speedCombo.Items.AddRange(new object[] {
                "Human Normal (~60 WPM)",
                "Human Fast (~90 WPM)",
                "Human Slow (~35 WPM)"
            });
            _speedCombo.SelectedIndex = 0;
            _speedCombo.Location = new Point(220, 42);
            _speedCombo.Width = 195;
            _speedCombo.SelectedIndexChanged += delegate { UpdateStats(); };

            _countdownLabel = new Label();
            _countdownLabel.Text = "Countdown Delay:";
            _countdownLabel.ForeColor = Color.FromArgb(209, 213, 219);
            _countdownLabel.AutoSize = true;
            _countdownLabel.Location = new Point(220, 72);

            _countdownCombo = new ComboBox();
            _countdownCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _countdownCombo.BackColor = Color.FromArgb(31, 41, 55);
            _countdownCombo.ForeColor = Color.FromArgb(243, 244, 246);
            _countdownCombo.Items.AddRange(new object[] {
                "3 Seconds",
                "5 Seconds (Default)",
                "7 Seconds",
                "10 Seconds"
            });
            _countdownCombo.SelectedIndex = 1; // 5 Seconds
            _countdownCombo.Location = new Point(220, 92);
            _countdownCombo.Width = 195;

            _settingsGroup.Controls.Add(_alwaysOnTopCheck);
            _settingsGroup.Controls.Add(_minimizeToTrayCheck);
            _settingsGroup.Controls.Add(_soundCuesCheck);
            _settingsGroup.Controls.Add(_speedLabel);
            _settingsGroup.Controls.Add(_speedCombo);
            _settingsGroup.Controls.Add(_countdownLabel);
            _settingsGroup.Controls.Add(_countdownCombo);
            contentPanel.Controls.Add(_settingsGroup);

            // 5. Large Prominent Action Buttons Panel
            Panel actionPanel = new Panel();
            actionPanel.Dock = DockStyle.Top;
            actionPanel.Height = 72;
            actionPanel.Padding = new Padding(0, 10, 0, 4);

            _sendBtn = new Button();
            _sendBtn.Text = "▶  SEND KEYSTROKE (5s Overlay)";
            _sendBtn.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            _sendBtn.BackColor = Color.FromArgb(37, 99, 235); // Blue-600
            _sendBtn.ForeColor = Color.White;
            _sendBtn.FlatStyle = FlatStyle.Flat;
            _sendBtn.FlatAppearance.BorderSize = 0;
            _sendBtn.Cursor = Cursors.Hand;
            _sendBtn.Height = 48;
            _sendBtn.Width = 300;
            _sendBtn.Location = new Point(0, 10);
            _sendBtn.Click += delegate { StartCountdownAndSend(); };

            _cancelBtn = new Button();
            _cancelBtn.Text = "✕ Cancel (ESC)";
            _cancelBtn.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
            _cancelBtn.BackColor = Color.FromArgb(75, 85, 99);
            _cancelBtn.ForeColor = Color.White;
            _cancelBtn.FlatStyle = FlatStyle.Flat;
            _cancelBtn.FlatAppearance.BorderSize = 0;
            _cancelBtn.Cursor = Cursors.Hand;
            _cancelBtn.Height = 48;
            _cancelBtn.Width = 145;
            _cancelBtn.Location = new Point(310, 10);
            _cancelBtn.Enabled = false;
            _cancelBtn.Click += delegate { CancelActiveOperation(); };

            actionPanel.Controls.Add(_sendBtn);
            actionPanel.Controls.Add(_cancelBtn);
            contentPanel.Controls.Add(actionPanel);

            // Add main panels in proper docking z-order:
            // 1. StatusStrip (Bottom)
            // 2. HeaderPanel (Top)
            // 3. ContentPanel (Fill)
            this.Controls.Add(contentPanel);
            this.Controls.Add(_headerPanel);
            this.Controls.Add(_statusStrip);

            // Persistence
            this.TopMost = true;

            // Load initial clipboard
            ReadClipboard();
        }

        private Button CreateSmallButton(string text, Color bg)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.BackColor = bg;
            btn.ForeColor = Color.FromArgb(243, 244, 246);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            btn.Height = 26;
            btn.AutoSize = true;
            btn.Padding = new Padding(8, 0, 8, 0);
            btn.Margin = new Padding(0, 0, 8, 0);
            return btn;
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.BackColor = Color.FromArgb(31, 41, 55);
            _trayMenu.ForeColor = Color.FromArgb(243, 244, 246);

            ToolStripMenuItem openItem = new ToolStripMenuItem("Open ClipTyper", null, delegate { RestoreFromTray(); });
            ToolStripMenuItem sendItem = new ToolStripMenuItem("Send Keystroke (5s)", null, delegate { StartCountdownAndSend(); });
            ToolStripMenuItem topItem = new ToolStripMenuItem("Always on Top", null, delegate (object s, EventArgs e) {
                _alwaysOnTopCheck.Checked = !_alwaysOnTopCheck.Checked;
                ((ToolStripMenuItem)s).Checked = _alwaysOnTopCheck.Checked;
            });
            topItem.Checked = true;

            ToolStripSeparator sep = new ToolStripSeparator();
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit", null, delegate {
                _notifyIcon.Visible = false;
                Application.Exit();
            });

            _trayMenu.Items.Add(openItem);
            _trayMenu.Items.Add(sendItem);
            _trayMenu.Items.Add(topItem);
            _trayMenu.Items.Add(sep);
            _trayMenu.Items.Add(exitItem);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Text = "ClipTyper - Keystroke Sender (Ctrl+Alt+C)";
            _notifyIcon.ContextMenuStrip = _trayMenu;
            _notifyIcon.Visible = false;

            try
            {
                if (System.IO.File.Exists("app.ico"))
                {
                    _notifyIcon.Icon = new Icon("app.ico");
                }
                else
                {
                    _notifyIcon.Icon = SystemIcons.Application;
                }
            }
            catch
            {
                _notifyIcon.Icon = SystemIcons.Application;
            }

            _notifyIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.TopMost = _alwaysOnTopCheck.Checked;
            this.Activate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (this.WindowState == FormWindowState.Minimized && _minimizeToTrayCheck.Checked)
            {
                this.Hide();
                _notifyIcon.Visible = true;
                _notifyIcon.ShowBalloonTip(2000, "ClipTyper Active", "Running in tray. Press Ctrl + Alt + C anywhere to send keystrokes.", ToolTipIcon.Info);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // Register Global Hotkey: Ctrl + Alt + C
            bool hotkeyRegistered = NativeMethods.RegisterHotKey(
                this.Handle,
                HOTKEY_ID,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.C
            );

            if (!hotkeyRegistered)
            {
                // Fallback without MOD_NOREPEAT for older Windows versions
                hotkeyRegistered = NativeMethods.RegisterHotKey(
                    this.Handle,
                    HOTKEY_ID,
                    NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
                    (uint)Keys.C
                );
            }

            if (!hotkeyRegistered)
            {
                _statusLabel.Text = "Warning: Ctrl + Alt + C hotkey could not be registered (in use by another app).";
            }

            // Register Clipboard Format Listener for real-time clipboard sync
            _isClipboardListening = NativeMethods.AddClipboardFormatListener(this.Handle);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_isClipboardListening)
            {
                NativeMethods.RemoveClipboardFormatListener(this.Handle);
                _isClipboardListening = false;
            }
            NativeMethods.UnregisterHotKey(this.Handle, HOTKEY_ID);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                if (m.WParam.ToInt32() == HOTKEY_ID)
                {
                    // Triggered system-wide by user pressing Ctrl + Alt + C
                    StartCountdownAndSend();
                }
            }
            else if (m.Msg == NativeMethods.WM_CLIPBOARDUPDATE)
            {
                // Clipboard updated anywhere on computer
                ReadClipboard();
            }

            base.WndProc(ref m);
        }

        private void ReadClipboard()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string txt = Clipboard.GetText();
                    if (_clipTextBox.Text != txt)
                    {
                        _clipTextBox.Text = txt;
                        _currentClipboardText = txt;
                        UpdateStats();
                    }
                }
            }
            catch { }
        }

        private void UpdateStats()
        {
            string txt = _clipTextBox.Text;
            int chars = txt.Length;
            int lines = Regex.Matches(txt, "\n").Count + (chars > 0 ? 1 : 0);

            // Estimate typing duration based on selected speed
            TypingProfile profile = GetCurrentProfile();
            double avgDelayMs = profile.BaseDelayMs + 20; // accounting for dwell, spaces, etc.
            double estSeconds = (chars * avgDelayMs) / 1000.0;

            _clipStatsLabel.Text = string.Format("{0} characters | {1} lines | ~{2:F1}s typing time", chars, lines, estSeconds);
        }

        private TypingProfile GetCurrentProfile()
        {
            int idx = _speedCombo.SelectedIndex;
            if (idx == 1) return TypingProfile.Fast();
            if (idx == 2) return TypingProfile.Slow();
            return TypingProfile.Normal();
        }

        public void StartCountdownAndSend()
        {
            if (_typingEngine.IsRunning || (_activeOverlay != null && !_activeOverlay.IsDisposed))
            {
                return;
            }

            // Make sure we have latest clipboard content
            ReadClipboard();
            string textToSend = _clipTextBox.Text;

            if (string.IsNullOrEmpty(textToSend))
            {
                _statusLabel.Text = "Clipboard is empty! Copy some text first.";
                SystemSounds.Exclamation.Play();
                return;
            }

            int countdownSec = 5;
            if (_countdownCombo.SelectedIndex == 0) countdownSec = 3;
            else if (_countdownCombo.SelectedIndex == 1) countdownSec = 5;
            else if (_countdownCombo.SelectedIndex == 2) countdownSec = 7;
            else if (_countdownCombo.SelectedIndex == 3) countdownSec = 10;

            _sendBtn.Enabled = false;
            _cancelBtn.Enabled = true;
            _statusLabel.Text = string.Format("{0}-second countdown active... Focus target window now!", countdownSec);

            // Create and launch non-activating countdown overlay HUD
            _activeOverlay = new CountdownOverlay(countdownSec, _soundCuesCheck.Checked);
            _activeOverlay.CountdownFinished += delegate {
                this.BeginInvoke(new Action(delegate {
                    StartTyping(textToSend);
                }));
            };
            _activeOverlay.CountdownCancelled += delegate {
                this.BeginInvoke(new Action(delegate {
                    CancelActiveOperation();
                }));
            };

            _activeOverlay.Start();
        }

        private void StartTyping(string text)
        {
            _cancelBtn.Enabled = true;
            _progressBar.Visible = true;
            _progressBar.Value = 0;
            _statusLabel.Text = string.Format("Typing 0/{0} chars... Press [ESC] to abort", text.Length);

            TypingProfile profile = GetCurrentProfile();
            _typingEngine.SendTextAsync(text, profile);
        }

        private void CancelActiveOperation()
        {
            if (_activeOverlay != null && !_activeOverlay.IsDisposed)
            {
                _activeOverlay.CancelCountdown();
                _activeOverlay = null;
            }

            if (_typingEngine.IsRunning)
            {
                _typingEngine.Cancel();
            }

            _sendBtn.Enabled = true;
            _cancelBtn.Enabled = false;
            _progressBar.Visible = false;
            _statusLabel.Text = "Operation cancelled. Ready.";
        }

        private void OnTypingProgress(object sender, TypingProgressEventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            this.BeginInvoke(new Action(delegate {
                if (_progressBar.Visible)
                {
                    _progressBar.Value = Math.Min(100, Math.Max(0, e.Percent));
                }
                _statusLabel.Text = string.Format("Typing: {0}/{1} chars ({2}%) | ESC to stop",
                    e.CurrentIndex, e.TotalCharacters, e.Percent);
            }));
        }

        private void OnTypingCompleted(object sender, TypingCompletedEventArgs e)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            this.BeginInvoke(new Action(delegate {
                _sendBtn.Enabled = true;
                _cancelBtn.Enabled = false;
                _progressBar.Visible = false;

                if (e.Cancelled)
                {
                    _statusLabel.Text = string.Format("Aborted! Sent {0} chars in {1:F1}s.",
                        e.CharactersSent, e.Elapsed.TotalSeconds);
                }
                else
                {
                    _statusLabel.Text = string.Format("Success! Sent {0} keystrokes in {1:F1}s.",
                        e.CharactersSent, e.Elapsed.TotalSeconds);
                }
            }));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                }
                if (_typingEngine != null)
                {
                    _typingEngine.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
