using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SnakeWPF
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<GridValue, ImageSource> gridValToImage = new()
        {
            { GridValue.Empty, Images.Empty },
            { GridValue.Snake, Images.Body },
            { GridValue.Food, Images.Food }
        };

        private readonly Dictionary<Direction, int> dirToRotation = new()
        {
            { Direction.Up, 0 },
            { Direction.Right, 90 },
            { Direction.Down, 180 },
            { Direction.Left, 270 }
        };

        private readonly int _rows = 15;
        private readonly int _cols = 15;

        private Image[,] _gridImages;
        private GameState _gameState;

        private bool _gameRunning;
        private int _highScore;

        private readonly MediaPlayer _musicPlayer = new MediaPlayer();
        private readonly MediaPlayer _effectPlayer = new MediaPlayer();

        private string _currentMusic = "";
        private bool _soundEnabled = true;

        public MainWindow()
        {
            InitializeComponent();

            _gameState = new GameState(_rows, _cols);
            _gridImages = SetupGrid();

            _highScore = HighScoreManager.Load();

            _gameRunning = false;

            UpdateScoreText();
            UpdateMenuText();
            Draw();

            MenuOverlay.Visibility = Visibility.Visible;
            GameOverOverlay.Visibility = Visibility.Collapsed;

            Focusable = true;
            Focus();

            PlayMusic("menu.wav");
            UpdateSoundButton();
        }

        private Image[,] SetupGrid()
        {
            Image[,] images = new Image[_rows, _cols];

            GameGrid.Children.Clear();
            GameGrid.Rows = _rows;
            GameGrid.Columns = _cols;

            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    Image image = new Image
                    {
                        Source = Images.Empty,
                        RenderTransformOrigin = new Point(0.5, 0.5),
                        Stretch = Stretch.Fill
                    };

                    images[r, c] = image;
                    GameGrid.Children.Add(image);
                }
            }

            return images;
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            await StartNewGame();
        }

        private async void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            await StartNewGame();
        }

        private void BackToMenuButton_Click(object sender, RoutedEventArgs e)
        {
            _gameRunning = false;

            _gameState = new GameState(_rows, _cols);

            GameOverOverlay.Visibility = Visibility.Collapsed;
            MenuOverlay.Visibility = Visibility.Visible;

            PlayMusic("menu.wav");

            Draw();
            UpdateScoreText();
            UpdateMenuText();
            UpdateSoundButton();

            Focus();
        }

        private void SoundButton_Click(object sender, RoutedEventArgs e)
        {
            _soundEnabled = !_soundEnabled;

            if (_soundEnabled)
            {
                PlayMusicByState();
            }
            else
            {
                StopMusic();
                StopEffect();
            }

            UpdateSoundButton();
            Focus();
        }

        private void UpdateSoundButton()
        {
            SoundButton.Content = _soundEnabled ? "🔊" : "🔇";
        }

        private void PlayMusicByState()
        {
            if (!_soundEnabled)
                return;

            if (MenuOverlay.Visibility == Visibility.Visible)
            {
                PlayMusic("menu.wav");
            }
            else if (GameOverOverlay.Visibility == Visibility.Visible)
            {
                PlayMusic("gameover.wav", false);
            }
            else if (_gameRunning)
            {
                PlayMusic("play.wav");
            }
        }

        private async Task StartNewGame()
        {
            if (_gameRunning)
                return;

            _gameState = new GameState(_rows, _cols);

            MenuOverlay.Visibility = Visibility.Collapsed;
            GameOverOverlay.Visibility = Visibility.Collapsed;

            PlayMusic("play.wav");

            Draw();
            UpdateSoundButton();
            Focus();

            _gameRunning = true;

            await GameLoop();

            _gameRunning = false;

            if (_gameState.GameOver)
            {
                await ShowGameOver();
            }
        }

        private async Task GameLoop()
        {
            while (_gameRunning && !_gameState.GameOver)
            {
                await Task.Delay(100);

                if (!_gameRunning)
                    break;

                int oldScore = _gameState.Score;

                _gameState.Move();

                if (_gameState.Score > oldScore)
                {
                    PlayEffect("eat.wav");
                }

                Draw();
            }
        }

        private async Task ShowGameOver()
        {
            PlayMusic("gameover.wav", false);

            await DrawDeadSnake();

            if (_gameState.Score > _highScore)
            {
                _highScore = _gameState.Score;
                HighScoreManager.Save(_highScore);
            }

            FinalScoreText.Text = $"Score: {_gameState.Score}";
            FinalHighScoreText.Text = $"High Score: {_highScore}";

            UpdateScoreText();
            UpdateMenuText();
            UpdateSoundButton();

            GameOverOverlay.Visibility = Visibility.Visible;
            Focus();
        }

        private async Task DrawDeadSnake()
        {
            List<Position> positions = new List<Position>(_gameState.SnakePositions());

            for (int i = 0; i < positions.Count; i++)
            {
                Position pos = positions[i];

                ImageSource source = i == 0 ? Images.DeadHead : Images.DeadBody;
                _gridImages[pos.Row, pos.Col].Source = source;

                await Task.Delay(50);
            }
        }

        private async void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                if (MenuOverlay.Visibility == Visibility.Visible ||
                    GameOverOverlay.Visibility == Visibility.Visible)
                {
                    await StartNewGame();
                    return;
                }
            }

            if (!_gameRunning || _gameState.GameOver)
                return;

            switch (e.Key)
            {
                case Key.Left:
                case Key.A:
                    _gameState.ChangeDirection(Direction.Left);
                    break;

                case Key.Right:
                case Key.D:
                    _gameState.ChangeDirection(Direction.Right);
                    break;

                case Key.Up:
                case Key.W:
                    _gameState.ChangeDirection(Direction.Up);
                    break;

                case Key.Down:
                case Key.S:
                    _gameState.ChangeDirection(Direction.Down);
                    break;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Giữ hàm này để khớp với MainWindow.xaml.
            // Không chặn phím để người chơi có thể dùng Space bắt đầu/chơi lại.
        }

        private void Draw()
        {
            DrawGrid();
            DrawSnakeHead();
            UpdateScoreText();
        }

        private void DrawGrid()
        {
            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    GridValue gridValue = _gameState.Grid[r, c];

                    _gridImages[r, c].Source = gridValToImage[gridValue];
                    _gridImages[r, c].RenderTransform = Transform.Identity;
                }
            }
        }

        private void DrawSnakeHead()
        {
            if (_gameState.GameOver)
                return;

            Position headPos = _gameState.HeadPosition();

            Image image = _gridImages[headPos.Row, headPos.Col];
            image.Source = Images.Head;

            int rotation = dirToRotation[_gameState.Dir];
            image.RenderTransform = new RotateTransform(rotation);
        }

        private void UpdateScoreText()
        {
            ScoreText.Text = $"SCORE: {_gameState.Score}";
            HighScoreText.Text = $"HIGH SCORE: {_highScore}";
        }

        private void UpdateMenuText()
        {
            MenuHighScoreText.Text = $"High Score: {_highScore}";
        }

        private void PlayMusic(string fileName, bool loop = true)
        {
            if (!_soundEnabled)
                return;

            string musicPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Assets",
                "Music",
                fileName
            );

            if (!File.Exists(musicPath))
            {
                MessageBox.Show("Không tìm thấy file nhạc: " + musicPath);
                return;
            }

            _currentMusic = musicPath;

            _musicPlayer.MediaEnded -= MusicPlayer_MediaEnded;
            _musicPlayer.Stop();
            _musicPlayer.Close();

            _musicPlayer.Open(new Uri(musicPath, UriKind.Absolute));
            _musicPlayer.Volume = 0.35;

            if (loop)
            {
                _musicPlayer.MediaEnded += MusicPlayer_MediaEnded;
            }

            _musicPlayer.Play();
        }

        private void MusicPlayer_MediaEnded(object sender, EventArgs e)
        {
            _musicPlayer.Position = TimeSpan.Zero;
            _musicPlayer.Play();
        }

        private void PlayEffect(string fileName)
        {
            if (!_soundEnabled)
                return;

            string effectPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Assets",
                "Music",
                fileName
            );

            if (!File.Exists(effectPath))
                return;

            _effectPlayer.Stop();
            _effectPlayer.Close();

            _effectPlayer.Open(new Uri(effectPath, UriKind.Absolute));
            _effectPlayer.Volume = 0.7;
            _effectPlayer.Play();
        }

        private void StopMusic()
        {
            _musicPlayer.MediaEnded -= MusicPlayer_MediaEnded;
            _musicPlayer.Stop();
            _musicPlayer.Close();
            _currentMusic = "";
        }

        private void StopEffect()
        {
            _effectPlayer.Stop();
            _effectPlayer.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            StopMusic();
            StopEffect();
            base.OnClosed(e);
        }
    }
}