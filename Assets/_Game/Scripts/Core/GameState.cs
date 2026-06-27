namespace Game.Core
{
    public enum GameState
    {
        Boot,        // app launch, services initializing
        MainMenu,
        AvatarCreator,
        Countdown,   // 3-2-1 before the run begins
        Running,
        Paused,
        Reviving,    // slow-mo window after using a key
        GameOver
    }
}
