public static class ScoreUtil
{
    public static void AddScore(int amount)
    {
        ScoreManager.Instance.AddScore(amount);
    }

    public static void RemoveScore(int amount)
    {
        ScoreManager.Instance.RemoveScore(amount);
    }

    public static int GetScore()
    {
        return ScoreManager.Instance.CurrentScore;
    }
}