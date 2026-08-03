using System.Media;

namespace PomodoroTimer;

public class MainForm : Form
{
    private readonly PomodoroEngine _engine = new();
    private readonly System.Windows.Forms.Timer _uiTimer = new() { Interval = 200 };
    private readonly NotifyIcon _trayIcon;
    private readonly SoundPlayer _workEndChime;
    private readonly SoundPlayer _breakEndChime;

    private readonly Label _timeLabel;
    private readonly Label _sessionLabel;
    private readonly SegmentedProgressBar _progressBar;
    private readonly Button _startButton;

    public MainForm()
    {
        Text = "Pomodoro Timer";
        ClientSize = new Size(420, 300);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.Black;
        StartPosition = FormStartPosition.CenterScreen;

        _timeLabel = new Label
        {
            Text = "25:00",
            Font = new Font("Consolas", 36, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 230, 225),
            BackColor = Color.Black,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(0, 15, 420, 95)
        };

        _sessionLabel = new Label
        {
            Text = "",
            Font = new Font("Consolas", 12),
            ForeColor = Color.Gainsboro,
            BackColor = Color.Black,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(0, 115, 420, 25)
        };

        _progressBar = new SegmentedProgressBar
        {
            Bounds = new Rectangle(30, 160, 360, 36)
        };

        _startButton = new Button
        {
            Text = "Start",
            Font = new Font("Consolas", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 230, 225),
            BackColor = Color.Black,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(0, 0, 0, 4),
            Bounds = new Rectangle(135, 218, 150, 50)
        };
        _startButton.FlatAppearance.BorderColor = Color.FromArgb(0, 220, 220);
        _startButton.FlatAppearance.BorderSize = 2;
        _startButton.Click += (_, _) => StartTimer();

        Controls.Add(_timeLabel);
        Controls.Add(_sessionLabel);
        Controls.Add(_progressBar);
        Controls.Add(_startButton);

        _workEndChime = ToneGenerator.CreateWorkEndChime();
        _breakEndChime = ToneGenerator.CreateBreakEndChime();

        _engine.Tick += OnEngineTick;
        _engine.PeriodEnded += OnPeriodEnded;
        _uiTimer.Tick += (_, _) => _engine.Poll();

        var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Icon = appIcon;

        _trayIcon = new NotifyIcon
        {
            Icon = appIcon,
            Text = "Pomodoro Timer",
            Visible = true
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("開く", null, (_, _) => RestoreFromTray());
        menu.Items.Add("終了", null, (_, _) => ExitApplication());
        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => RestoreFromTray();
    }

    private void StartTimer()
    {
        _engine.Start();
        _startButton.Visible = false;
        _uiTimer.Start();
        RefreshUi();
    }

    private void OnEngineTick()
    {
        if (InvokeRequired)
        {
            BeginInvoke(RefreshUi);
        }
        else
        {
            RefreshUi();
        }
    }

    private void RefreshUi()
    {
        var remaining = _engine.Remaining;
        _timeLabel.Text = $"{(int)remaining.TotalMinutes:D2}:{remaining.Seconds:D2}";
        _sessionLabel.Text = $"session #{_engine.SessionNumber}";
        _progressBar.Progress = _engine.ElapsedFraction;
    }

    private void OnPeriodEnded(PomodoroState finished)
    {
        void Play()
        {
            if (finished == PomodoroState.Work)
                _workEndChime.Play();
            else
                _breakEndChime.Play();
        }

        if (InvokeRequired) BeginInvoke(Play);
        else Play();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _trayIcon.Visible = false;
        Application.Exit();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _trayIcon.Visible = false;
        base.OnFormClosing(e);
    }
}
