using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace SnakeAdventure
{
    public partial class MainWindow : Window
    {
        // 游戏常量
        private const int CellSize = 20;
        private const int GameWidth = 600;
        private const int GameHeight = 400;
        
        // 游戏状态
        private List<Point> _snake = new();
        private Point _food;
        private Direction _currentDirection = Direction.Right;
        private Direction _nextDirection = Direction.Right;
        private DispatcherTimer _gameTimer;
        private Random _random = new();
        private int _score;
        private int _level = 1;
        private GameState _gameState = GameState.Menu;
        private GameMode _currentMode = GameMode.Classic;
        
        // 特殊元素
        private List<Point> _obstacles = new();
        private List<Point> _bonusFoods = new();
        private Point? _specialItem;
        private bool _speedBoostActive;
        private DateTime _speedBoostEndTime;
        
        // UI 元素
        private Canvas _gameCanvas;
        private TextBlock _scoreText;
        private TextBlock _levelText;
        private TextBlock _modeText;
        private Border _gameBorder;
        
        // 颜色
        private readonly SolidColorBrush _snakeBrush = new(Color.FromRgb(0, 255, 0));
        private readonly SolidColorBrush _headBrush = new(Color.FromRgb(0, 200, 0));
        private readonly SolidColorBrush _foodBrush = new(Color.FromRgb(255, 0, 0));
        private readonly SolidColorBrush _bonusFoodBrush = new(Color.FromRgb(255, 215, 0));
        private readonly SolidColorBrush _obstacleBrush = new(Color.FromRgb(128, 128, 128));
        private readonly SolidColorBrush _specialItemBrush = new(Color.FromRgb(255, 0, 255));
        
        public MainWindow()
        {
            InitializeComponent();
            InitializeGame();
        }
        
        private void InitializeGame()
        {
            Title = "贪吃蛇大冒险 - Snake Adventure";
            Width = 800;
            Height = 600;
            Background = new SolidColorBrush(Color.FromRgb(30, 30, 30));
            
            var mainPanel = new Grid();
            mainPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            // 顶部信息面板
            var infoPanel = new Grid();
            infoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoPanel.Background = new SolidColorBrush(Color.FromRgb(50, 50, 50));
            infoPanel.Padding = new Thickness(10);
            
            _scoreText = CreateInfoText("分数：0");
            _levelText = CreateInfoText("等级：1");
            _modeText = CreateInfoText("模式：经典");
            var livesText = CreateInfoText("生命：∞");
            
            Grid.SetColumn(_scoreText, 0);
            Grid.SetColumn(_levelText, 1);
            Grid.SetColumn(_modeText, 2);
            Grid.SetColumn(livesText, 3);
            
            infoPanel.Children.Add(_scoreText);
            infoPanel.Children.Add(_levelText);
            infoPanel.Children.Add(_modeText);
            infoPanel.Children.Add(livesText);
            
            // 游戏画布
            _gameCanvas = new Canvas
            {
                Width = GameWidth,
                Height = GameHeight,
                Background = new SolidColorBrush(Color.FromRgb(20, 20, 20)),
                Margin = new Thickness(20)
            };
            
            _gameBorder = new Border
            {
                Child = _gameCanvas,
                BorderBrush = new SolidColorBrush(Color.FromRgb(100, 100, 100)),
                BorderThickness = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            
            Grid.SetRow(_gameBorder, 1);
            
            // 底部控制说明
            var controlPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(10)
            };
            
            controlPanel.Children.Add(CreateControlLabel("方向键/WASD - 移动"));
            controlPanel.Children.Add(CreateControlLabel("  |  "));
            controlPanel.Children.Add(CreateControlLabel("空格 - 暂停/开始"));
            controlPanel.Children.Add(CreateControlLabel("  |  "));
            controlPanel.Children.Add(CreateControlLabel("M - 切换模式"));
            controlPanel.Children.Add(CreateControlLabel("  |  "));
            controlPanel.Children.Add(CreateControlLabel("R - 重新开始"));
            
            Grid.SetRow(controlPanel, 2);
            
            mainPanel.Children.Add(infoPanel);
            mainPanel.Children.Add(_gameBorder);
            mainPanel.Children.Add(controlPanel);
            
            Content = mainPanel;
            
            // 键盘事件
            KeyDown += OnKeyDown;
            
            // 游戏计时器
            _gameTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(150)
            };
            _gameTimer.Tick += GameLoop;
            
            // 显示菜单
            ShowMenu();
        }
        
        private TextBlock CreateInfoText(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }
        
        private TextBlock CreateControlLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        
        private void ShowMenu()
        {
            _gameState = GameState.Menu;
            _gameCanvas.Children.Clear();
            
            var menuPanel = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            
            var title = new TextBlock
            {
                Text = "🐍 贪吃蛇大冒险 🐍",
                FontSize = 48,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 0)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 30)
            };
            
            var modes = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            modes.Children.Add(CreateModeButton("经典模式", GameMode.Classic));
            modes.Children.Add(CreateModeButton("冒险模式", GameMode.Adventure));
            modes.Children.Add(CreateModeButton("迷宫模式", GameMode.Maze));
            modes.Children.Add(CreateModeButton("极速模式", GameMode.Speed));
            
            menuPanel.Children.Add(title);
            menuPanel.Children.Add(modes);
            
            _gameCanvas.Children.Add(menuPanel);
        }
        
        private Button CreateModeButton(string text, GameMode mode)
        {
            var button = new Button
            {
                Content = text,
                Width = 200,
                Height = 40,
                Margin = new Thickness(0, 10),
                FontSize = 16,
                Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(0, 255, 0)),
                Cursor = Cursors.Hand
            };
            
            button.Click += (s, e) =>
            {
                _currentMode = mode;
                StartGame();
            };
            
            return button;
        }
        
        private void StartGame()
        {
            _gameState = GameState.Playing;
            _score = 0;
            _level = 1;
            _currentDirection = Direction.Right;
            _nextDirection = Direction.Right;
            _snake = new List<Point>
            {
                new Point(5, 10),
                new Point(4, 10),
                new Point(3, 10)
            };
            _obstacles.Clear();
            _bonusFoods.Clear();
            _specialItem = null;
            _speedBoostActive = false;
            
            UpdateUI();
            GenerateFood();
            
            if (_currentMode == GameMode.Adventure || _currentMode == GameMode.Maze)
            {
                GenerateObstacles();
            }
            
            _gameTimer.Start();
        }
        
        private void GenerateObstacles()
        {
            _obstacles.Clear();
            var obstacleCount = _level * 3 + 5;
            
            for (int i = 0; i < obstacleCount; i++)
            {
                Point obstacle;
                do
                {
                    obstacle = new Point(
                        _random.Next(GameWidth / CellSize),
                        _random.Next(GameHeight / CellSize)
                    );
                } while (IsPointOccupied(obstacle) || IsNearSnakeHead(obstacle, 5));
                
                _obstacles.Add(obstacle);
            }
        }
        
        private void GenerateFood()
        {
            Point food;
            do
            {
                food = new Point(
                    _random.Next(GameWidth / CellSize),
                    _random.Next(GameHeight / CellSize)
                );
            } while (IsPointOccupied(food));
            
            _food = food;
            
            // 生成奖励食物（概率）
            if (_random.NextDouble() < 0.3 && _bonusFoods.Count < 2)
            {
                Point bonusFood;
                do
                {
                    bonusFood = new Point(
                        _random.Next(GameWidth / CellSize),
                        _random.Next(GameHeight / CellSize)
                    );
                } while (IsPointOccupied(bonusFood));
                
                _bonusFoods.Add(bonusFood);
            }
            
            // 生成特殊物品（概率）
            if (_random.NextDouble() < 0.1 && _specialItem == null)
            {
                Point specialItem;
                do
                {
                    specialItem = new Point(
                        _random.Next(GameWidth / CellSize),
                        _random.Next(GameHeight / CellSize)
                    );
                } while (IsPointOccupied(specialItem));
                
                _specialItem = specialItem;
            }
        }
        
        private bool IsPointOccupied(Point point)
        {
            if (_snake.Contains(point)) return true;
            if (point == _food) return true;
            if (_obstacles.Contains(point)) return true;
            if (_bonusFoods.Contains(point)) return true;
            if (_specialItem == point) return true;
            return false;
        }
        
        private bool IsNearSnakeHead(Point point, int distance)
        {
            var head = _snake[0];
            return Math.Abs(head.X - point.X) < distance && Math.Abs(head.Y - point.Y) < distance;
        }
        
        private void GameLoop(object? sender, EventArgs e)
        {
            if (_gameState != GameState.Playing) return;
            
            // 检查加速效果
            if (_speedBoostActive && DateTime.Now > _speedBoostEndTime)
            {
                _speedBoostActive = false;
            }
            
            _currentDirection = _nextDirection;
            
            var head = _snake[0];
            var newHead = _currentDirection switch
            {
                Direction.Up => new Point(head.X, head.Y - 1),
                Direction.Down => new Point(head.X, head.Y + 1),
                Direction.Left => new Point(head.X - 1, head.Y),
                Direction.Right => new Point(head.X + 1, head.Y),
                _ => head
            };
            
            // 检查碰撞
            if (CheckCollision(newHead))
            {
                GameOver();
                return;
            }
            
            _snake.Insert(0, newHead);
            
            // 检查是否吃到食物
            bool ateFood = false;
            if (newHead == _food)
            {
                _score += 10 * _level;
                ateFood = true;
                GenerateFood();
                
                // 升级检查
                if (_score >= _level * 100)
                {
                    _level++;
                    if (_currentMode == GameMode.Adventure || _currentMode == GameMode.Maze)
                    {
                        GenerateObstacles();
                    }
                }
            }
            else if (_bonusFoods.Contains(newHead))
            {
                _score += 50 * _level;
                _bonusFoods.Remove(newHead);
                ateFood = true;
            }
            else if (_specialItem == newHead)
            {
                _specialItem = null;
                ActivateSpecialEffect();
                ateFood = true;
            }
            
            if (!ateFood)
            {
                _snake.RemoveAt(_snake.Count - 1);
            }
            
            UpdateUI();
            Render();
        }
        
        private void ActivateSpecialEffect()
        {
            var effects = new[] { "speed", "slow", "double" };
            var effect = effects[_random.Next(effects.Length)];
            
            switch (effect)
            {
                case "speed":
                    _speedBoostActive = true;
                    _speedBoostEndTime = DateTime.Now.AddSeconds(5);
                    break;
                case "slow":
                    _gameTimer.Interval = TimeSpan.FromMilliseconds(250);
                    break;
                case "double":
                    _score += 100 * _level;
                    break;
            }
        }
        
        private bool CheckCollision(Point head)
        {
            // 边界检查
            if (_currentMode == GameMode.Classic || _currentMode == GameMode.Speed)
            {
                // 穿墙模式
                if (head.X < 0) head = new Point(GameWidth / CellSize - 1, head.Y);
                if (head.X >= GameWidth / CellSize) head = new Point(0, head.Y);
                if (head.Y < 0) head = new Point(head.X, GameHeight / CellSize - 1);
                if (head.Y >= GameHeight / CellSize) head = new Point(head.X, 0);
            }
            else
            {
                // 撞墙死亡模式
                if (head.X < 0 || head.X >= GameWidth / CellSize ||
                    head.Y < 0 || head.Y >= GameHeight / CellSize)
                {
                    return true;
                }
            }
            
            // 自身碰撞
            if (_snake.Contains(head)) return true;
            
            // 障碍物碰撞
            if (_obstacles.Contains(head)) return true;
            
            return false;
        }
        
        private void Render()
        {
            _gameCanvas.Children.Clear();
            
            // 绘制蛇
            for (int i = 0; i < _snake.Count; i++)
            {
                var rect = new Rectangle
                {
                    Width = CellSize - 1,
                    Height = CellSize - 1,
                    Fill = i == 0 ? _headBrush : _snakeBrush,
                    RadiusX = 3,
                    RadiusY = 3
                };
                
                Canvas.SetLeft(rect, _snake[i].X * CellSize);
                Canvas.SetTop(rect, _snake[i].Y * CellSize);
                
                _gameCanvas.Children.Add(rect);
            }
            
            // 绘制食物
            var foodEllipse = new Ellipse
            {
                Width = CellSize - 2,
                Height = CellSize - 2,
                Fill = _foodBrush
            };
            Canvas.SetLeft(foodEllipse, _food.X * CellSize + 1);
            Canvas.SetTop(foodEllipse, _food.Y * CellSize + 1);
            _gameCanvas.Children.Add(foodEllipse);
            
            // 绘制奖励食物
            foreach (var bonus in _bonusFoods)
            {
                var bonusStar = new Polygon
                {
                    Fill = _bonusFoodBrush,
                    Points = CreateStarPoints(bonus.X * CellSize + CellSize / 2, 
                                             bonus.Y * CellSize + CellSize / 2, 8, 4)
                };
                _gameCanvas.Children.Add(bonusStar);
            }
            
            // 绘制障碍物
            foreach (var obstacle in _obstacles)
            {
                var obsRect = new Rectangle
                {
                    Width = CellSize - 1,
                    Height = CellSize - 1,
                    Fill = _obstacleBrush,
                    RadiusX = 2,
                    RadiusY = 2
                };
                Canvas.SetLeft(obsRect, obstacle.X * CellSize);
                Canvas.SetTop(obsRect, obstacle.Y * CellSize);
                _gameCanvas.Children.Add(obsRect);
            }
            
            // 绘制特殊物品
            if (_specialItem.HasValue)
            {
                var specialDiamond = new Polygon
                {
                    Fill = _specialItemBrush,
                    Points = CreateDiamondPoints(_specialItem.Value.X * CellSize + CellSize / 2,
                                                _specialItem.Value.Y * CellSize + CellSize / 2, 8)
                };
                _gameCanvas.Children.Add(specialDiamond);
            }
            
            // 绘制加速效果
            if (_speedBoostActive)
            {
                var speedText = new TextBlock
                {
                    Text = "⚡ 加速中!",
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(255, 255, 0)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(0, 10, 0, 0)
                };
                _gameCanvas.Children.Add(speedText);
            }
        }
        
        private PointCollection CreateStarPoints(double centerX, double centerY, double outerRadius, double innerRadius)
        {
            var points = new PointCollection();
            for (int i = 0; i < 10; i++)
            {
                double radius = i % 2 == 0 ? outerRadius : innerRadius;
                double angle = i * Math.PI / 5 - Math.PI / 2;
                points.Add(new Point(
                    centerX + radius * Math.Cos(angle),
                    centerY + radius * Math.Sin(angle)
                ));
            }
            return points;
        }
        
        private PointCollection CreateDiamondPoints(double centerX, double centerY, double radius)
        {
            return new PointCollection
            {
                new Point(centerX, centerY - radius),
                new Point(centerX + radius, centerY),
                new Point(centerX, centerY + radius),
                new Point(centerX - radius, centerY)
            };
        }
        
        private void UpdateUI()
        {
            _scoreText.Text = $"分数：{_score}";
            _levelText.Text = $"等级：{_level}";
            _modeText.Text = $"模式：{_currentMode}";
        }
        
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Up:
                case Key.W:
                    if (_currentDirection != Direction.Down)
                        _nextDirection = Direction.Up;
                    break;
                case Key.Down:
                case Key.S:
                    if (_currentDirection != Direction.Up)
                        _nextDirection = Direction.Down;
                    break;
                case Key.Left:
                case Key.A:
                    if (_currentDirection != Direction.Right)
                        _nextDirection = Direction.Left;
                    break;
                case Key.Right:
                case Key.D:
                    if (_currentDirection != Direction.Left)
                        _nextDirection = Direction.Right;
                    break;
                case Key.Space:
                    TogglePause();
                    break;
                case Key.R:
                    ShowMenu();
                    break;
                case Key.M:
                    CycleMode();
                    break;
            }
        }
        
        private void TogglePause()
        {
            if (_gameState == GameState.Playing)
            {
                _gameState = GameState.Paused;
                _gameTimer.Stop();
                ShowPausedOverlay();
            }
            else if (_gameState == GameState.Paused)
            {
                _gameState = GameState.Playing;
                _gameTimer.Start();
            }
        }
        
        private void ShowPausedOverlay()
        {
            var overlay = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(128, 0, 0, 0)),
                Width = GameWidth,
                Height = GameHeight,
                Child = new TextBlock
                {
                    Text = "游戏暂停\n按空格继续",
                    FontSize = 32,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                }
            };
            
            _gameCanvas.Children.Add(overlay);
        }
        
        private void GameOver()
        {
            _gameTimer.Stop();
            _gameState = GameState.GameOver;
            
            var overlay = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)),
                Width = GameWidth,
                Height = GameHeight,
                Child = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = "游戏结束!",
                            FontSize = 48,
                            FontWeight = FontWeights.Bold,
                            Foreground = new SolidColorBrush(Color.FromRgb(255, 0, 0)),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, 20)
                        },
                        new TextBlock
                        {
                            Text = $"最终分数：{_score}",
                            FontSize = 24,
                            Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, 10)
                        },
                        new TextBlock
                        {
                            Text = $"达到等级：{_level}",
                            FontSize = 20,
                            Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, 30)
                        },
                        new Button
                        {
                            Content = "返回菜单",
                            Width = 150,
                            Height = 40,
                            FontSize = 16,
                            Background = new SolidColorBrush(Color.FromRgb(60, 60, 60)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0, 255, 0)),
                            Cursor = Cursors.Hand,
                            HorizontalAlignment = HorizontalAlignment.Center
                        }
                    }
                }
            };
            
            ((StackPanel)((Border)overlay.Child).Child).Children[3].Click += (s, e) => ShowMenu();
            
            _gameCanvas.Children.Add(overlay);
        }
        
        private void CycleMode()
        {
            _currentMode = _currentMode switch
            {
                GameMode.Classic => GameMode.Adventure,
                GameMode.Adventure => GameMode.Maze,
                GameMode.Maze => GameMode.Speed,
                GameMode.Speed => GameMode.Classic,
                _ => GameMode.Classic
            };
            
            _modeText.Text = $"模式：{_currentMode}";
        }
    }
    
    public enum Direction { Up, Down, Left, Right }
    public enum GameState { Menu, Playing, Paused, GameOver }
    public enum GameMode { Classic, Adventure, Maze, Speed }
}
