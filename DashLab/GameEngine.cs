using System;
using System.Collections.Generic;
using System.Drawing;

namespace DashLab
{
    // Ігрова логіка відокремлена від інтерфейсу та малювання.
    public sealed class GameEngine
    {
        // Розміри рівня, межі розлому та швидкість персонажа.
        public const float Width = 900, Height = 350, GapLeft = 360, GapRight = 510;
        public const float Radius = 13, MoveSpeed = 195;
        public const float FinishX = 835, FinishY = 175;
        public float X { get; private set; }
        public float Y { get; private set; }
        public float DirectionX { get; private set; }
        public float DirectionY { get; private set; }
        public float Cooldown { get; private set; }
        public float CooldownTotal { get; private set; }
        public float DashRemaining { get; private set; }
        public float Flash { get; private set; }
        public int Dashes { get; private set; }
        public int Falls { get; private set; }
        public bool Won { get; private set; }
        public string Message { get; private set; }
        // Параметри ривка, які можна змінювати в інтерфейсі.
        public float Distance = 260, Duration = .18f, Recharge = 2f;
        public readonly List<PointF> Trail = new List<PointF>();
        private float dashX, dashY, dashSpeed, nextCooldown, trailLife;
        public bool Dashing { get { return DashRemaining > 0; } }
        public bool Ready { get { return !Dashing && Cooldown <= 0 && !Won; } }
        public GameEngine() { Reset(); }
        // Повертаємо персонажа на старт і скидаємо лічильники.
        public void Reset()
        {
            X = 65; Y = 175; DirectionX = 1; DirectionY = 0;
            Cooldown = CooldownTotal = DashRemaining = Flash = trailLife = 0;
            Dashes = Falls = 0; Won = false; Trail.Clear();
            Message = "Підійдіть до пунктирної лінії та виконайте ривок.";
        }
        // Нормалізуємо напрямок, щоб рух по діагоналі не був швидшим.
        public void SetDirection(float dx, float dy)
        {
            float n = (float)Math.Sqrt(dx * dx + dy * dy);
            if (n > 0) { DirectionX = dx / n; DirectionY = dy / n; }
        }
        // Запускаємо ривок лише після завершення перезарядки.
        public void TryDash(float dx, float dy)
        {
            if (Won) return;
            if (Dashing || Cooldown > 0)
            {
                Message = "Ривок недоступний — дочекайтеся перезарядки.";
                return;
            }
            SetDirection(dx, dy);
            dashX = DirectionX; dashY = DirectionY;
            // Швидкість ривка залежить від його дистанції та тривалості.
            dashSpeed = Distance / Duration;
            DashRemaining = Duration; nextCooldown = Recharge;
            Dashes++; Flash = .25f; trailLife = .35f;
            Trail.Clear(); Trail.Add(new PointF(X, Y));
            Message = "Ривок!";
        }
        // Оновлюємо стан гри з урахуванням часу між кадрами.
        public void Tick(float dt, float dx, float dy)
        {
            Flash = Math.Max(0, Flash - dt);
            trailLife = Math.Max(0, trailLife - dt);
            if (trailLife <= 0 && !Dashing) Trail.Clear();
            if (Won) return;
            if (Dashing)
            {
                float step = Math.Min(dt, DashRemaining);
                Move(dashX * dashSpeed * step, dashY * dashSpeed * step);
                Trail.Add(new PointF(X, Y));
                if (Trail.Count > 50) Trail.RemoveAt(0);
                trailLife = .35f;
                DashRemaining = Math.Max(0, DashRemaining - step);
                if (!Dashing)
                {
                    // Після ривка запускаємо перезарядку та перевіряємо падіння.
                    Cooldown = CooldownTotal = nextCooldown;
                    Message = "Перезарядка ривка…";
                    if (InGap()) { Fall(); return; }
                }
            }
            else
            {
                // Зменшуємо залишок часу перезарядки.
                if (Cooldown > 0)
                {
                    Cooldown = Math.Max(0, Cooldown - dt);
                    if (Cooldown == 0) Message = "Ривок готовий!";
                }
                if (dx != 0 || dy != 0)
                {
                    SetDirection(dx, dy);
                    Move(DirectionX * MoveSpeed * dt, DirectionY * MoveSpeed * dt);
                }
                if (InGap()) { Fall(); return; }
            }
            // Перевіряємо, чи досяг персонаж фінішу.
            float fx = X - FinishX, fy = Y - FinishY;
            if (!Dashing && fx * fx + fy * fy <= 34 * 34)
            {
                Won = true; Message = "Рівень пройдено! Натисніть R для повтору.";
            }
        }
        // Перевіряємо перетин персонажа з розломом.
        private bool InGap() { return X + Radius > GapLeft && X - Radius < GapRight; }
        // Обмежуємо рух межами ігрового поля.
        private void Move(float dx, float dy)
        {
            X = Math.Max(Radius, Math.Min(Width - Radius, X + dx));
            Y = Math.Max(Radius, Math.Min(Height - Radius, Y + dy));
        }
        // При падінні повертаємо персонажа на старт.
        private void Fall()
        {
            Falls++; X = 65; Y = 175; DirectionX = 1; DirectionY = 0;
            DashRemaining = Cooldown = CooldownTotal = Flash = trailLife = 0;
            Trail.Clear(); Message = "Падіння! Спробуйте ривок перед розломом.";
        }
    }
}
