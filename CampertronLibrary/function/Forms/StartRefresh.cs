using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.sqlite;

namespace CampertronLibrary.function.Forms
{
    // The start's automatic refresh of the campground data for a host that shows it itself (v0.6.0's PR 2, PS-02; decision
    // D-A of D180: the desktop GUI, through Load.GetConfig's overload). Whether a refresh is due is Load's decision, as
    // before; this is what the host then runs instead of the console's adapter (RefreshRidbRecreationData.RefreshData):
    // the same service run on the same folders, with the host's progress and cancellation (the service's own rule: until
    // the cache step), and its result returned instead of written. Nothing goes to a console, no key is waited for, and
    // it never throws for the refresh: a failure before the service (a cache folder that can't be used) or in the host's
    // own Service is the result's Unexpected, so the start goes on with the installed campground data, which only a
    // successful installation changes (RidbStagedRefresh). As RefreshData does, the in-memory LastRidbDataRefresh of the
    // start's settings follows an installation. No state of its own, no UI toolkit; the words of a result are
    // RefreshWording's.
    internal static class StartRefresh
    {
        // Service: the host's refresh service (the desktop GUI's RefreshSeams.Run); null: the library's own
        internal static RidbRefreshResult Run(CampertronInternalConfig InternalConfig, IProgress<RidbRefreshProgress>? Progress, CancellationToken Token,
            Func<RidbRefreshRequest, IProgress<RidbRefreshProgress>?, CancellationToken, RidbRefreshResult>? Service = null)
        {
            RidbRefreshResult Result;
            try
            {
                string ConfigPath = InternalConfig.ConfigPath ?? throw new InvalidOperationException("ConfigPath is not set");
                string CacheDirectory = Clear.CheckCacheDirectory(InternalConfig.CachePath, ConfigPath);
                var Request = new RidbRefreshRequest(ConfigPath, CacheDirectory, InternalConfig.ContainerMode);
                Result = Service != null ? Service(Request, Progress, Token) : RidbRefreshService.Run(Request, Progress, Token);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Result = new RidbRefreshResult(RidbRefreshOutcome.Unexpected, RidbRefreshStage.AcquiringLock, false, null, TimeSpan.Zero, RidbRefreshResult.NoProblems, null, ex,
                    Token.IsCancellationRequested);
            }
            if (Result.Installed && Result.RefreshedAt.HasValue && InternalConfig.GeneralConfig != null)
            {
                InternalConfig.GeneralConfig.LastRidbDataRefresh = Result.RefreshedAt.Value;
            }
            return Result;
        }
    }
}
