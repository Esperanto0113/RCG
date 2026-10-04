namespace CleaningLoading
{
    /// Optional: implement on an ACTIVE behaviour in the destination scene if Start launches
    /// asynchronous save/account/download initialization. Return true only when playable.
    /// Progress must be 0..1. Return an error string on failure, otherwise null/empty.
    public interface ICleaningSceneReady
    {
        bool IsReady { get; }
        float Progress { get; }
        string Error { get; }
    }
}
