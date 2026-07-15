public static class TimeUtil
{
    public static void TimerStart()
    {
        TimeManager.Instance?.TimerStart();
    }

    public static void TimerStop()
    {
        TimeManager.Instance?.TimerStop();
    }

    public static bool IsTimeOver(float time)
    {
        return TimeManager.Instance.Timer > time;
    }
}