using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MiniSnake
{
    public partial class Form1 : Form
    {
        private Game game;

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.KeyDown += Form1_KeyDown;
            this.Load += Form1_Load;

            game = new Game(this);
            game.Start();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.W:
                case Keys.Up:
                    game.Snake.ChangeDirection(Direction.Up); break;
                case Keys.S:
                case Keys.Down:
                    game.Snake.ChangeDirection(Direction.Down); break;
                case Keys.A:
                case Keys.Left:
                    game.Snake.ChangeDirection(Direction.Left); break;
                case Keys.D:
                case Keys.Right:
                    game.Snake.ChangeDirection(Direction.Right); break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            game.Draw(e.Graphics);
        }
    }

    public enum Direction { Up, Down, Left, Right }

    public interface IMovable
    {
        void Move();
    }

    public class Snake : IMovable
    {
        public List<Point> Body { get; private set; }
        private Direction currentDirection;
        private Point nextDirection;
        private int cellSize;
        private int maxWidth, maxHeight;
        private bool shouldGrow;

        public Snake(int startX, int startY, int cellSize, int maxWidth, int maxHeight)
        {
            Body = new List<Point> { new Point(startX, startY) };
            currentDirection = Direction.Right;
            nextDirection = new Point(1, 0);
            this.cellSize = cellSize;
            this.maxWidth = maxWidth;
            this.maxHeight = maxHeight;
            shouldGrow = false;
        }

        public void ChangeDirection(Direction dir)
        {
            if ((dir == Direction.Up && currentDirection != Direction.Down) ||
                (dir == Direction.Down && currentDirection != Direction.Up) ||
                (dir == Direction.Left && currentDirection != Direction.Right) ||
                (dir == Direction.Right && currentDirection != Direction.Left))
            {
                currentDirection = dir;
                switch (dir)
                {
                    case Direction.Up: nextDirection = new Point(0, -1); break;
                    case Direction.Down: nextDirection = new Point(0, 1); break;
                    case Direction.Left: nextDirection = new Point(-1, 0); break;
                    case Direction.Right: nextDirection = new Point(1, 0); break;
                }
            }
        }

        public void Move()
        {
            Point newHead = new Point(Body[0].X + nextDirection.X, Body[0].Y + nextDirection.Y);
            Body.Insert(0, newHead);

            if (!shouldGrow)
            {
                Body.RemoveAt(Body.Count - 1);
            }
            else
            {
                shouldGrow = false;
            }
        }

        public void Grow()
        {
            shouldGrow = true;
        }

        public bool CheckCollision()
        {
            Point head = Body[0];

            if (head.X < 0 || head.X >= maxWidth || head.Y < 0 || head.Y >= maxHeight)
                return true;

            for (int i = 1; i < Body.Count; i++)
                if (Body[i].X == head.X && Body[i].Y == head.Y)
                    return true;

            return false;
        }

        public void Draw(Graphics g)
        {
            if (Body.Count > 0)
            {
                g.FillRectangle(Brushes.DarkGreen, Body[0].X * cellSize, Body[0].Y * cellSize, cellSize, cellSize);
            }

            Brush snakeBrush = Brushes.Green;
            for (int i = 1; i < Body.Count; i++)
            {
                g.FillRectangle(snakeBrush, Body[i].X * cellSize, Body[i].Y * cellSize, cellSize, cellSize);
            }
        }
    }

    public class Food
    {
        public Point Position { get; private set; }
        private int maxWidth, maxHeight;
        private Random rnd;

        public Food(int maxWidth, int maxHeight)
        {
            this.maxWidth = maxWidth;
            this.maxHeight = maxHeight;
            rnd = new Random();
            Position = new Point(0, 0);
        }

        public void Generate(List<Point> snakeBody)
        {
            Point newPos;
            do
            {
                newPos = new Point(rnd.Next(maxWidth), rnd.Next(maxHeight));
            }
            while (snakeBody.Contains(newPos));
            Position = newPos;
        }

        public void Draw(Graphics g, int cellSize)
        {
            g.FillRectangle(Brushes.Red, Position.X * cellSize, Position.Y * cellSize, cellSize, cellSize);
        }
    }

    public class Game
    {
        private Form form;
        public Snake Snake { get; private set; }
        private Food food;
        private Timer timer;
        private int score;
        private int cellSize = 20;
        private int maxWidth, maxHeight;
        private int bestScore;

        public Game(Form form)
        {
            this.form = form;
            maxWidth = form.ClientSize.Width / cellSize;
            maxHeight = form.ClientSize.Height / cellSize;
            LoadBestScore();
        }

        public void Start()
        {
            Snake = new Snake(maxWidth / 2, maxHeight / 2, cellSize, maxWidth, maxHeight);
            food = new Food(maxWidth, maxHeight);
            food.Generate(Snake.Body);
            score = 0;

            timer = new Timer();
            timer.Interval = 100;
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            Snake.Move();

            if (Snake.Body[0].X == food.Position.X && Snake.Body[0].Y == food.Position.Y)
            {
                Snake.Grow();
                score++;
                food.Generate(Snake.Body);
            }

            if (Snake.CheckCollision())
            {
                timer.Stop();
                MessageBox.Show($"Game Over! Score: {score}, Best: {bestScore}");
                if (score > bestScore)
                {
                    bestScore = score;
                    SaveBestScore();
                }
                Start();
            }

            form.Invalidate();
        }

        public void Draw(Graphics g)
        {
            Snake.Draw(g);
            food.Draw(g, cellSize);

            using (Font font = new Font("Arial", 14, FontStyle.Bold))
            {
                g.DrawString($"Score: {score}", font, Brushes.Black, 10, 10);
                g.DrawString($"Best: {bestScore}", font, Brushes.DarkBlue, 10, 30);
            }
        }

        private void LoadBestScore()
        {
            try
            {
                if (File.Exists("score.txt"))
                {
                    string text = File.ReadAllText("score.txt");
                    bestScore = int.Parse(text);
                }
                else bestScore = 0;
            }
            catch
            {
                bestScore = 0;
            }
        }

        private void SaveBestScore()
        {
            try
            {
                File.WriteAllText("score.txt", bestScore.ToString());
            }
            catch { }
        }
    }
}