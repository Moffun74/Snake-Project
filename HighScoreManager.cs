using System;
using System.IO;

namespace SnakeWPF
{
    public static class HighScoreManager
    {
        private static readonly string FilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "highscore.txt");

        public static int Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return 0;

                string text = File.ReadAllText(FilePath);

                if (int.TryParse(text, out int score))
                    return score;

                return 0;
            }
            catch
            {
                return 0;
            }
        }

        public static void Save(int score)
        {
            try
            {
                File.WriteAllText(FilePath, score.ToString());
            }
            catch
            {
                // Nếu lỗi ghi file thì bỏ qua để game không bị crash
            }
        }
    }
}