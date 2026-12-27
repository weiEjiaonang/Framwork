namespace Base
{
    public enum AssetInitState
    {
        ResolveResourceVersion,
        InitializePackage,
        RequestPackageVersion,
        UpdatePackageManifest,
        CreatePackageDownloader,
        UpdaterDone,
    }
}
