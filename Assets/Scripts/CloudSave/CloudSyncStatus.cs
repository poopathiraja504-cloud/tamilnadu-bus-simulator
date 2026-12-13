namespace TamilNaduBusSimulator.CloudSave
{
    public enum CloudSyncStatus
    {
        WaitingForAuthentication,
        InitializingProfile,
        Loading,
        Ready,
        SavingSettings,
        Offline,
        Conflict,
        GuestLocalOnly,
        SignedOut,
        Error
    }
}
