using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DashLab
{
    public sealed class GameForm : Form
    {
        private readonly GameEngine game = new GameEngine();
        private readonly HashSet<Keys> keys = new HashSet<Keys>();
        private readonly Timer timer = new Timer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly GameCanvas canvas;
        private readonly Label status, stats, readyLabel;
        private readonly ProgressBar progress;
        private double lastTime;
        private static readonly Color Background = Color.FromArgb(17, 24, 39);
        private static readonly Color Surface = Color.FromArgb(30, 41, 59);
        private static readonly Color Light = Color.FromArgb(226, 232, 240);
        private static readonly Color Accent = Color.FromArgb(45, 212, 191);

        // Створюємо головне вікно та елементи інтерфейсу.
        public GameForm()
        {
            Text = "Dash Lab — мікропрототип ривка";
            ClientSize = new Size(940, 660);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Background; ForeColor = Light; Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi; KeyPreview = true;
            Controls.Add(new Label { Text = "DASH LAB  /  МЕХАНІКА РИВКА", Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Accent, Location = new Point(20, 10), AutoSize = true });
            Controls.Add(new Label { Text = "WASD / стрілки — рух     Space / Shift — ривок     R — перезапуск", Location = new Point(22, 48), AutoSize = true });
            canvas = new GameCanvas(game) { Location = new Point(20, 80), Size = new Size(900, 350), TabIndex = 0 };
            Controls.Add(canvas);
            status = new Label { Location = new Point(20, 440), Size = new Size(900, 26), ForeColor = Accent, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            Controls.Add(status);
            stats = new Label { Location = new Point(20, 472), Size = new Size(290, 25) }; Controls.Add(stats);
            readyLabel = new Label { Location = new Point(320, 472), Size = new Size(245, 25) }; Controls.Add(readyLabel);
            progress = new ProgressBar { Location = new Point(570, 472), Size = new Size(350, 20), Minimum = 0, Maximum = 100, Value = 100 }; Controls.Add(progress);
            // Повзунки для зміни трьох параметрів ривка.
            AddParameter("Дистанція ривка", 20, 100, 380, 260, 20, v => { game.Distance = v; return v + " px"; });
            AddParameter("Тривалість ривка", 330, 10, 50, 18, 5, v => { game.Duration = v / 100f; return game.Duration.ToString("0.00") + " с"; });
            AddParameter("Перезарядка", 640, 5, 50, 20, 5, v => { game.Recharge = v / 10f; return game.Recharge.ToString("0.0") + " с"; });
            Button reset = new Button { Text = "Перезапустити (R)", Location = new Point(20, 610), Size = new Size(200, 33), FlatStyle = FlatStyle.Flat, BackColor = Surface, ForeColor = Light, TabStop = false };
            reset.Click += delegate { ResetGame(); canvas.Focus(); }; Controls.Add(reset);
            Controls.Add(new Label { Text = "Змінюйте параметри та перевіряйте, чи вдасться подолати розлом.", Location = new Point(235, 618), AutoSize = true, ForeColor = Color.Silver });
            // Підключаємо обробники клавіатури та таймер гри.
            KeyDown += OnGameKeyDown; KeyUp += OnGameKeyUp;
            Deactivate += delegate { keys.Clear(); };
            Shown += delegate { canvas.Focus(); };
            canvas.MouseDown += delegate { canvas.Focus(); };
            timer.Interval = 15;
            timer.Tick += delegate { UpdateGame(); };
            lastTime = clock.Elapsed.TotalSeconds;
            timer.Start(); UpdateLabels();
        }
        // Створюємо повзунок і підпис із поточним значенням.
        private void AddParameter(string name, int x, int min, int max, int value, int tick, Func<int, string> setter)
        {
            Label label = new Label { Location = new Point(x, 516), Size = new Size(280, 23), Text = name + ": " + setter(value) };
            Controls.Add(label);
            TrackBar bar = new TrackBar { Location = new Point(x, 542), Size = new Size(280, 50), Minimum = min, Maximum = max, Value = value, TickFrequency = tick, SmallChange = 1, LargeChange = tick, TabStop = false, BackColor = Background };
            bar.ValueChanged += delegate { label.Text = name + ": " + setter(bar.Value); };
            bar.MouseUp += delegate { keys.Clear(); canvas.Focus(); };
            Controls.Add(bar);
        }
        private void ResetGame() { keys.Clear(); game.Reset(); UpdateLabels(); canvas.Invalidate(); }
        // Визначаємо напрямок руху за натиснутими клавішами.
        private void ReadMovement(out float dx, out float dy)
        {
            dx = (keys.Contains(Keys.D) || keys.Contains(Keys.Right) ? 1 : 0) - (keys.Contains(Keys.A) || keys.Contains(Keys.Left) ? 1 : 0);
            dy = (keys.Contains(Keys.S) || keys.Contains(Keys.Down) ? 1 : 0) - (keys.Contains(Keys.W) || keys.Contains(Keys.Up) ? 1 : 0);
        }
        private void OnGameKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.R) { ResetGame(); e.SuppressKeyPress = true; return; }
            bool dash = e.KeyCode == Keys.Space || e.KeyCode == Keys.ShiftKey;
            bool movement = e.KeyCode == Keys.W || e.KeyCode == Keys.A || e.KeyCode == Keys.S || e.KeyCode == Keys.D || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right;
            if (!dash && !movement) return;
            // Ривок виконується один раз за натискання клавіші.
            bool fresh = keys.Add(e.KeyCode);
            if (dash && fresh) { float dx, dy; ReadMovement(out dx, out dy); game.TryDash(dx, dy); }
            e.Handled = true;
        }
        private void OnGameKeyUp(object sender, KeyEventArgs e) { keys.Remove(e.KeyCode); }
        // Оновлюємо логіку гри та перемальовуємо поле.
        private void UpdateGame()
        {
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(.05, Math.Max(0, now - lastTime)); lastTime = now;
            float dx, dy; ReadMovement(out dx, out dy);
            game.Tick(dt, dx, dy); UpdateLabels(); canvas.Invalidate();
        }
        // Виводимо статистику та стан перезарядки.
        private void UpdateLabels()
        {
            status.Text = game.Message;
            stats.Text = "Ривки: " + game.Dashes + "     Падіння: " + game.Falls;
            readyLabel.Text = game.Won ? "Рівень пройдено" : game.Dashing ? "Виконується ривок" : game.Ready ? "Ривок готовий" : "Перезарядка: " + game.Cooldown.ToString("0.0") + " с";
            progress.Value = game.Dashing ? 0 : game.CooldownTotal > 0 ? Math.Max(0, Math.Min(100, (int)(100 * (1 - game.Cooldown / game.CooldownTotal)))) : 100;
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

        // Окремий елемент для малювання ігрового поля.
        private sealed class GameCanvas : Control
        {
            private readonly GameEngine game;
            public GameCanvas(GameEngine engine)
            {
                game = engine;
                // Подвійна буферизація зменшує мерехтіння під час малювання.
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
                TabStop = true;
            }
            protected override bool IsInputKey(Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down || key == Keys.Space) return true;
                return base.IsInputKey(keyData);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Surface); g.ScaleTransform(Width / GameEngine.Width, Height / GameEngine.Height);
                // Малюємо сітку, розлом, стартову зону та фініш.
                using (Pen grid = new Pen(Color.FromArgb(39, 55, 75)))
                { for (int x = 0; x < 900; x += 30) g.DrawLine(grid, x, 0, x, 350); for (int y = 0; y < 350; y += 30) g.DrawLine(grid, 0, y, 900, y); }
                using (SolidBrush gap = new SolidBrush(Color.FromArgb(76, 26, 43))) g.FillRectangle(gap, 360, 0, 150, 350);
                using (Pen edge = new Pen(Color.FromArgb(248, 113, 113), 2)) { g.DrawLine(edge, 360, 0, 360, 350); g.DrawLine(edge, 510, 0, 510, 350); }
                using (Pen marker = new Pen(Color.FromArgb(148, 163, 184), 2) { DashStyle = DashStyle.Dash }) g.DrawLine(marker, 315, 0, 315, 350);
                using (SolidBrush b = new SolidBrush(Light))
                using (Font f = new Font("Segoe UI", 10, FontStyle.Bold))
                { g.DrawString("СТАРТ", f, b, 22, 20); g.DrawString("ЗОНА РИВКА", f, b, 195, 20); g.DrawString("РОЗЛОМ", f, b, 392, 20); g.DrawString("150 px", f, b, 408, 155); g.DrawString("ФІНІШ", f, b, 805, 20); }
                using (SolidBrush finish = new SolidBrush(Color.FromArgb(55, 34, 197, 94))) g.FillEllipse(finish, 801, 141, 68, 68);
                using (Pen finish = new Pen(Color.FromArgb(74, 222, 128), 3)) { g.DrawEllipse(finish, 801, 141, 68, 68); g.DrawLines(finish, new[] { new PointF(823, 175), new PointF(832, 184), new PointF(848, 165) }); }
                // Малюємо шлейф і спалах під час ривка.
                for (int i = 0; i < game.Trail.Count; i++)
                {
                    float t = (i + 1f) / game.Trail.Count;
                    float r = 5 + t * 7;
                    using (SolidBrush trail = new SolidBrush(Color.FromArgb((int)(35 + 110 * t), Accent))) g.FillEllipse(trail, game.Trail[i].X - r, game.Trail[i].Y - r, r * 2, r * 2);
                }
                if (game.Flash > 0)
                { using (Pen ring = new Pen(Color.FromArgb((int)Math.Min(220, game.Flash * 880), Accent), 3)) g.DrawEllipse(ring, game.X - 23, game.Y - 23, 46, 46); }
                // Малюємо персонажа та напрямок його руху.
                using (SolidBrush player = new SolidBrush(game.Dashing ? Color.White : Accent)) g.FillEllipse(player, game.X - 13, game.Y - 13, 26, 26);
                using (Pen direction = new Pen(Background, 3)) g.DrawLine(direction, game.X, game.Y, game.X + 10 * game.DirectionX, game.Y + 10 * game.DirectionY);
                // Показуємо повідомлення про перемогу.
                if (game.Won)
                {
                    using (SolidBrush overlay = new SolidBrush(Color.FromArgb(225, Background))) g.FillRectangle(overlay, 210, 115, 480, 120);
                    using (Font title = new Font("Segoe UI", 24, FontStyle.Bold))
                    using (Font sub = new Font("Segoe UI", 12))
                    using (SolidBrush brush = new SolidBrush(Accent))
                    using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    { g.DrawString("РІВЕНЬ ПРОЙДЕНО!", title, brush, new RectangleF(210, 125, 480, 55), center); g.DrawString("Натисніть R, щоб зіграти ще раз", sub, brush, new RectangleF(210, 180, 480, 35), center); }
                }
            }
        }
    }
}
