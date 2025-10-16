using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Media;
using NAudio.Wave;

namespace Pacman
{
    public partial class MainWindow : Window
    {
        public class Block
        {
            public int X;
            public int Y;
            public int Width;
            public int Height;

            public FrameworkElement Element;

            // 保存用 ImageSource
            public ImageSource OriginalImageSource;

            public int StartX;
            public int StartY;
            public char Direction = 'U';
            public int VelocityX = 0;
            public int VelocityY = 0;

            public bool IsScared = false;

            public Block(FrameworkElement element, int x, int y, int width, int height)
            {
                Element = element;
                X = x;
                Y = y;
                Width = width;
                Height = height;
                StartX = x;
                StartY = y;
            }

            public void UpdateDirection(char newDirection, int tileSize, List<Block> walls)
            {
                char prevDirection = Direction;
                Direction = newDirection;
                UpdateVelocity(tileSize);

                // 仮移動
                X += VelocityX;
                Y += VelocityY;

                // 衝突チェック
                foreach (Block w in walls)
                {
                    if (Collision(this, w))
                    {
                        X -= VelocityX;
                        Y -= VelocityY;
                        Direction = prevDirection;
                        UpdateVelocity(tileSize);
                        break;
                    }
                }
            }

            public void UpdateVelocity(int tileSize)
            {
                if (Direction == 'U')
                {
                    VelocityX = 0;
                    VelocityY = -tileSize / 4;
                }
                else if (Direction == 'D')
                {
                    VelocityX = 0;
                    VelocityY = tileSize / 4;
                }
                else if (Direction == 'L')
                {
                    VelocityX = -tileSize / 4;
                    VelocityY = 0;
                }
                else if (Direction == 'R')
                {
                    VelocityX = tileSize / 4;
                    VelocityY = 0;
                }
            }

            public void Reset()
            {
                X = StartX;
                Y = StartY;
                IsScared = false;
                // 元の画像に戻す（画像ブロックの場合）
                if (Element is Image img && OriginalImageSource != null)
                {
                    img.Source = OriginalImageSource;
                }
                UpdateUIPosition();
            }

            public void UpdateUIPosition()
            {
                if (Element != null)
                {
                    Canvas.SetLeft(Element, X);
                    Canvas.SetTop(Element, Y);
                }
            }

            public static bool Collision(Block a, Block b)
            {
                return a.X < b.X + b.Width &&
                       a.X + a.Width > b.X &&
                       a.Y < b.Y + b.Height &&
                       a.Y + a.Height > b.Y;
            }
        }

        // マップなど元と同様
        private int rowCount = 21;
        private int columnCount = 19;
        private int tileSize = 32;
        private int boardWidth;
        private int boardHeight;

        // 画像（ImageSource）
        private ImageSource wallImg;
        private ImageSource powerFoodsImg;
        private ImageSource blueGhostImg;
        private ImageSource orangeGhostImg;
        private ImageSource pinkGhostImg;
        private ImageSource redGhostImg;
        private ImageSource scaredGhostImg;
        private ImageSource cherryImg;

        private ImageSource pacmanUpImg;
        private ImageSource pacmanDownImg;
        private ImageSource pacmanLeftImg;
        private ImageSource pacmanRightImg;

        // サウンド
        private SoundEffect GameStart;
        private Sound GhostMoving;
        private Sound GhostScaring;
        private SoundEffect Eat;
        private SoundEffect Lose;
        private SoundEffect EatGhost;
        private SoundEffect ExtraLife;
        private SoundEffect EatFruit;

        // タイマー
        private DispatcherTimer gameLoopTimer;
        private DispatcherTimer startDelayTimer;
        private DispatcherTimer cherryTimer;
        private DispatcherTimer ghostScaredTimer;
        private DispatcherTimer cherryScoreTimer;

        // マップ定義
        private string[] tileMap = new string[]
        {
            "XXXXXXXXXXXXXXXXXXX",
            "X        X        X",
            "X@XX XXX X XXX XX@X",
            "X                 X",
            "X XX X XXXXX X XX X",
            "X    X       X    X",
            "XXXX XXXX XXXX XXXX",
            "OOOX X       X XOOO",
            "XXXX X XXrXX X XXXX",
            "O      XbpoX      O",
            "XXXX X XXXXX X XXXX",
            "OOOX X       X XOOO",
            "XXXX X XXXXX X XXXX",
            "X        X        X",
            "X XX XXX X XXX XX X",
            "X@ X     P     X @X",
            "XX X X XXXXX X X XX",
            "X    X   X   X    X",
            "X XXXXXX X XXXXXX X",
            "X                 X",
            "XXXXXXXXXXXXXXXXXXX"
        };

        // オブジェクトリスト
        private List<Block> walls;
        private List<Block> foods;
        private List<Block> ghosts;
        private List<Block> powerFoods;
        private Block pacman;
        private Block cherry;

        private char[] directions = new char[] { 'U', 'D', 'L', 'R' };
        private Random random = new Random();

        private int score = 0;
        private int lives = 3;
        private int rounds = 1;
        private bool gameOver = false;
        private bool gameStarted = false;

        private int eatenFoodCount = 0;
        private int nextExtraLifeScore = 10000;
        private int scaredGhostCount = 0;

        // UI 用 text positions
        private int cherryScoreX = -1;
        private int cherryScoreY = -1;

        public MainWindow()
        {
            InitializeComponent();

            boardWidth = columnCount * tileSize;
            boardHeight = rowCount * tileSize;

            GameCanvas.Width = boardWidth;
            GameCanvas.Height = boardHeight;
            this.Width = boardWidth + 16;
            this.Height = boardHeight + 80;

            // 画像読み込み
            wallImg = LoadImage("Resources/wall.png");
            powerFoodsImg = LoadImage("Resources/powerFood.png");
            blueGhostImg = LoadImage("Resources/blueGhost.png");
            orangeGhostImg = LoadImage("Resources/orangeGhost.png");
            pinkGhostImg = LoadImage("Resources/pinkGhost.png");
            redGhostImg = LoadImage("Resources/redGhost.png");
            scaredGhostImg = LoadImage("Resources/scaredGhost.png");
            cherryImg = LoadImage("Resources/cherry.png");

            pacmanUpImg = LoadImage("Resources/pacmanUp.png");
            pacmanDownImg = LoadImage("Resources/pacmanDown.png");
            pacmanLeftImg = LoadImage("Resources/pacmanLeft.png");
            pacmanRightImg = LoadImage("Resources/pacmanRight.png");

            // サウンド
            GameStart = new SoundEffect("Resources/gameStart.wav");
            GhostMoving = new Sound("Resources/ghostMoving.wav");
            GhostScaring = new Sound("Resources/ghostScaring.wav");
            Eat = new SoundEffect("Resources/Pacman_Eat.wav");
            Lose = new SoundEffect("Resources/Pacman_Lose.wav");
            EatGhost = new SoundEffect("Resources/eatGhost.wav");
            ExtraLife = new SoundEffect("Resources/Extend.wav");
            EatFruit = new SoundEffect("Resources/Eat-Fruit.wav");

            // タイマー準備
            gameLoopTimer = new DispatcherTimer();
            gameLoopTimer.Interval = TimeSpan.FromMilliseconds(50);
            gameLoopTimer.Tick += GameLoopTimer_Tick;

            startDelayTimer = new DispatcherTimer();
            startDelayTimer.Interval = TimeSpan.FromMilliseconds(5500);
            startDelayTimer.Tick += StartDelayTimer_Tick;

            cherryTimer = new DispatcherTimer();
            cherryTimer.Interval = TimeSpan.FromSeconds(10);
            cherryTimer.Tick += (s, e) =>
            {
                RemoveCherry();
                cherryTimer.Stop();
            };

            // 初期マップ読み込み
            LoadMap();

            // ゴースト初期方向
            foreach (var g in ghosts)
            {
                char newDirection = directions[random.Next(4)];
                g.UpdateDirection(newDirection, tileSize, walls);
                g.UpdateUIPosition();
            }

            // 開始遅延とサウンド
            startDelayTimer.Start();
            GameStart?.Play();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // キー入力が Window に来るようにフォーカス
            this.Focus();
            this.Focusable = true;
            StatusText.Text = $"LIFE x {lives} SCORE: {score}";
            RoundText.Text = $"ROUND {rounds}";
            CenterMessage.Text = "READY!";
            CenterMessage.Visibility = Visibility.Visible;
        }

        private ImageSource LoadImage(string relativePath)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri(relativePath, UriKind.Relative);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                return bi;
            }
            catch
            {
                return null;
            }
        }

        private void LoadMap()
        {
            // 既存のUI要素をクリア
            GameCanvas.Children.Clear();

            walls = new List<Block>();
            foods = new List<Block>();
            powerFoods = new List<Block>();
            ghosts = new List<Block>();
            cherry = null;

            for (int r = 0; r < rowCount; r++)
            {
                string row = tileMap[r];
                for (int c = 0; c < columnCount; c++)
                {
                    char tileChar = row[c];
                    int x = c * tileSize;
                    int y = r * tileSize;

                    if (tileChar == 'X')
                    {
                        // 壁
                        var img = new Image { Source = wallImg, Width = tileSize, Height = tileSize };
                        GameCanvas.Children.Add(img);
                        var wall = new Block(img, x, y, tileSize, tileSize) { OriginalImageSource = wallImg };
                        wall.UpdateUIPosition();
                        walls.Add(wall);
                    }
                    else if (tileChar == 'b' || tileChar == 'o' || tileChar == 'p' || tileChar == 'r')
                    {
                        ImageSource src = tileChar == 'b' ? blueGhostImg :
                                          tileChar == 'o' ? orangeGhostImg :
                                          tileChar == 'p' ? pinkGhostImg : redGhostImg;
                        var img = new Image { Source = src, Width = tileSize, Height = tileSize };
                        GameCanvas.Children.Add(img);
                        var ghost = new Block(img, x, y, tileSize, tileSize) { OriginalImageSource = src };
                        ghost.UpdateUIPosition();
                        ghosts.Add(ghost);
                    }
                    else if (tileChar == 'P')
                    {
                        var img = new Image { Source = pacmanLeftImg, Width = tileSize, Height = tileSize };
                        GameCanvas.Children.Add(img);
                        pacman = new Block(img, x, y, tileSize, tileSize) { OriginalImageSource = pacmanLeftImg };
                        pacman.UpdateUIPosition();
                    }
                    else if (tileChar == ' ')
                    {
                        // エサ
                        var rect = new Rectangle { Width = 4, Height = 4, Fill = Brushes.White };
                        int fx = x + 14;
                        int fy = y + 14;
                        GameCanvas.Children.Add(rect);
                        var food = new Block(rect, fx, fy, 4, 4);
                        food.UpdateUIPosition();
                        foods.Add(food);
                    }
                    else if (tileChar == '@')
                    {
                        var img = new Image { Source = powerFoodsImg, Width = 12, Height = 12 };
                        int fx = x + 10;
                        int fy = y + 10;
                        GameCanvas.Children.Add(img);
                        var pf = new Block(img, fx, fy, 12, 12) { OriginalImageSource = powerFoodsImg };
                        pf.UpdateUIPosition();
                        powerFoods.Add(pf);
                    }
                }
            }

            // Status / Round テキストを Canvas 上に載せておく
            StatusText.Text = $"LIFE x {lives} SCORE: {score}";
            RoundText.Text = $"ROUND {rounds}";
        }

        private void StartDelayTimer_Tick(object sender, EventArgs e)
        {
            startDelayTimer.Stop();
            gameStarted = true;
            CenterMessage.Visibility = Visibility.Collapsed;
            gameLoopTimer.Start();
            GhostMoving?.Loop();
        }

        private void GameLoopTimer_Tick(object sender, EventArgs e)
        {
            if (!gameStarted) return;

            Move();
            UpdateAllUI();

            if (gameOver)
            {
                gameLoopTimer.Stop();
                GhostMoving?.Stop();
                GhostScaring?.Stop();
                cherryTimer?.Stop();
                CenterMessage.Text = $"GAME OVER";
                CenterMessage.Foreground = Brushes.Red;
                CenterMessage.Visibility = Visibility.Visible;
            }
        }

        private void Move()
        {
            // パックマン移動
            pacman.X += pacman.VelocityX;
            pacman.Y += pacman.VelocityY;

            // 画面外ループ
            if (pacman.X < 0) pacman.X = boardWidth - pacman.Width;
            else if (pacman.X + pacman.Width > boardWidth) pacman.X = 0;
            if (pacman.Y < 0) pacman.Y = boardHeight - pacman.Height;
            else if (pacman.Y + pacman.Height > boardHeight) pacman.Y = 0;

            // 壁判定
            foreach (var wall in walls)
            {
                if (Block.Collision(pacman, wall))
                {
                    pacman.X -= pacman.VelocityX;
                    pacman.Y -= pacman.VelocityY;
                    break;
                }
            }

            // ゴースト処理
            foreach (var ghost in ghosts)
            {
                if (Block.Collision(ghost, pacman))
                {
                    if (ghost.IsScared)
                    {
                        score += 200;
                        EatGhost?.Play();
                        if (score >= nextExtraLifeScore)
                        {
                            lives++;
                            nextExtraLifeScore += 10000;
                            ExtraLife?.Play();
                        }
                        ghost.Reset();
                        scaredGhostCount--;
                        ghost.IsScared = false;
                        if (scaredGhostCount <= 0)
                        {
                            GhostScaring?.Stop();
                            GhostMoving?.Loop();
                        }
                    }
                    else
                    {
                        lives--;
                        RemoveCherry();
                        Lose?.Play();
                        GhostScaring?.Stop();
                        GhostMoving?.Loop();
                        if (lives == 0)
                        {
                            gameOver = true;
                            return;
                        }
                        ResetPositions();
                    }
                }

                // 特定Yで上へ行かせる
                if (ghost.Y == tileSize * 9 && ghost.Direction != 'U' && ghost.Direction != 'D')
                {
                    ghost.UpdateDirection('U', tileSize, walls);
                }

                ghost.X += ghost.VelocityX;
                ghost.Y += ghost.VelocityY;

                bool collided = false;
                if (ghost.X <= 0 || ghost.X + ghost.Width >= boardWidth) collided = true;
                foreach (var wall in walls)
                {
                    if (Block.Collision(ghost, wall))
                    {
                        collided = true;
                        break;
                    }
                }
                if (collided)
                {
                    ghost.X -= ghost.VelocityX;
                    ghost.Y -= ghost.VelocityY;
                    char newDirection = directions[random.Next(4)];
                    ghost.UpdateDirection(newDirection, tileSize, walls);
                }
            }

            // エサ判定
            Block eaten = null;
            foreach (var food in foods)
            {
                if (Block.Collision(pacman, food))
                {
                    eaten = food;
                    score += 10;
                    eatenFoodCount++;
                    Eat?.Play();

                    if (eatenFoodCount == 70 || eatenFoodCount == 170)
                    {
                        SpawnCherry();
                    }

                    if (score >= nextExtraLifeScore)
                    {
                        lives++;
                        nextExtraLifeScore += 10000;
                        ExtraLife?.Play();
                    }
                    break;
                }
            }
            if (eaten != null)
            {
                GameCanvas.Children.Remove(eaten.Element);
                foods.Remove(eaten);
            }

            // チェリー当たり判定
            if (cherry != null && Block.Collision(pacman, cherry))
            {
                score += 100;
                ShowCherryScore();
                RemoveCherry();
                EatFruit?.Play();
            }

            // パワーエサ判定
            Block powerEaten = null;
            foreach (var pf in powerFoods)
            {
                if (Block.Collision(pacman, pf))
                {
                    powerEaten = pf;
                    score += 50;
                    Eat?.Play();

                    if (score >= nextExtraLifeScore)
                    {
                        lives++;
                        nextExtraLifeScore += 10000;
                        ExtraLife?.Play();
                    }

                    // 全ゴーストをイジケ状態にする
                    scaredGhostCount = ghosts.Count;
                    foreach (var g in ghosts)
                    {
                        g.IsScared = true;
                        if (g.Element is Image gi) gi.Source = scaredGhostImg;
                    }

                    GhostMoving?.Stop();
                    GhostScaring?.Loop();

                    ghostScaredTimer?.Stop();
                    ghostScaredTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
                    ghostScaredTimer.Tick += (s, e) =>
                    {
                        foreach (var g in ghosts)
                        {
                            g.IsScared = false;
                            if (g.Element is Image gi && g.OriginalImageSource != null) gi.Source = g.OriginalImageSource;
                            scaredGhostCount--;
                        }
                        ghostScaredTimer.Stop();
                        GhostScaring?.Stop();
                        GhostMoving?.Loop();
                    };
                    ghostScaredTimer.Start();

                    break;
                }
            }
            if (powerEaten != null)
            {
                GameCanvas.Children.Remove(powerEaten.Element);
                powerFoods.Remove(powerEaten);
            }

            // 全エサ消滅 -> マップリセット
            if (foods.Count == 0 && powerFoods.Count == 0)
            {
                RemoveCherry();
                LoadMap();
                ResetPositions();
                rounds++;
                eatenFoodCount = 0;
                GhostScaring?.Stop();
                GhostMoving?.Loop();
            }

            // ステータス更新
            StatusText.Text = $"LIFE x {lives} SCORE: {score}";
            RoundText.Text = $"ROUND {rounds}";
        }

        private void UpdateAllUI()
        {
            // 各 Block の UI を移動させる
            if (pacman != null) pacman.UpdateUIPosition();
            foreach (var g in ghosts) g.UpdateUIPosition();
            foreach (var w in walls) w.UpdateUIPosition();
            foreach (var f in foods) f.UpdateUIPosition();
            foreach (var pf in powerFoods) pf.UpdateUIPosition();
            if (cherry != null) cherry.UpdateUIPosition();
        }

        private void SpawnCherry()
        {
            int cherryX = boardWidth / 2 - tileSize / 2;
            int cherryY = boardHeight / 2 - tileSize / 2 + 30;
            var img = new Image { Source = cherryImg, Width = tileSize, Height = tileSize };
            GameCanvas.Children.Add(img);
            cherry = new Block(img, cherryX, cherryY, tileSize, tileSize) { OriginalImageSource = cherryImg };
            cherry.UpdateUIPosition();
            cherryTimer?.Stop();
            cherryTimer?.Start();
        }

        private void RemoveCherry()
        {
            if (cherry != null)
            {
                GameCanvas.Children.Remove(cherry.Element);
                cherry = null;
            }
            cherryTimer?.Stop();
        }

        private void ShowCherryScore()
        {
            CherryScoreText.Text = "100";
            CherryScoreText.Visibility = Visibility.Visible;
            // 中央下に表示
            Canvas.SetLeft(CherryScoreText, boardWidth / 2 - 20);
            Canvas.SetTop(CherryScoreText, boardHeight / 2 + 40);

            cherryScoreTimer?.Stop();
            cherryScoreTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            cherryScoreTimer.Tick += (s, e) =>
            {
                CherryScoreText.Visibility = Visibility.Collapsed;
                cherryScoreTimer.Stop();
            };
            cherryScoreTimer.Start();
        }

        private void ResetPositions()
        {
            if (pacman != null)
            {
                pacman.Reset();
                pacman.VelocityX = 0;
                pacman.VelocityY = 0;
                if (pacman.Element is Image img) img.Source = pacmanLeftImg;
            }
            foreach (var g in ghosts)
            {
                g.Reset();
                char newDirection = directions[random.Next(4)];
                g.UpdateDirection(newDirection, tileSize, walls);
                g.UpdateUIPosition();
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (gameOver)
            {
                // ゲームオーバー時はスペースキーでリセット
                if(e.Key == Key.Space) 
                {
                    // リスタート
                    LoadMap();
                    ResetPositions();
                    eatenFoodCount = 0;
                    lives = 3;
                    score = 0;
                    rounds = 1;
                    gameOver = false;
                    gameStarted = false;
                    StartDelay();
                    return;
                }
            }

            if (!gameStarted) return;

            // キーリピートで同じ処理を何度も行わせない
            if (e.IsRepeat) return;

            if (e.Key == Key.Up)
            {
                pacman.UpdateDirection('U', tileSize, walls);
                // 向きが実際に変更された場合のみ画像を更新する
                if (pacman.Direction == 'U' && pacman.Element is Image img) img.Source = pacmanUpImg;
            }
            else if (e.Key == Key.Down)
            {
                pacman.UpdateDirection('D', tileSize, walls);
                if (pacman.Direction == 'D' && pacman.Element is Image img) img.Source = pacmanDownImg;
            }
            else if (e.Key == Key.Left)
            {
                pacman.UpdateDirection('L', tileSize, walls);
                if (pacman.Direction == 'L' && pacman.Element is Image img) img.Source = pacmanLeftImg;
            }
            else if (e.Key == Key.Right)
            {
                pacman.UpdateDirection('R', tileSize, walls);
                if (pacman.Direction == 'R' && pacman.Element is Image img) img.Source = pacmanRightImg;
            }
        }

        private void StartDelay()
        {
            CenterMessage.Text = "READY!";
            CenterMessage.Foreground = Brushes.Yellow;
            CenterMessage.Visibility = Visibility.Visible;
            GhostMoving?.Stop();
            startDelayTimer?.Start();
        }
    }
}
