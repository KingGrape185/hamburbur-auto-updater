namespace HamburburAutoUpdater;

internal abstract class Constants
{
    public const string Guid    = "org.hamburbur.hamburburautoupdater";
    public const string Name    = "Hamburbur Auto Updater";
    public const string Version = "1.0.0";

    public const string Author      = "hamburbur";
    public const string Description = "Checks the hamburbur GitHub releases and installs new builds automatically.";

    public const string LatestReleaseUrl = "https://api.github.com/repos/hamburbur-org/hamburbur/releases/latest";
    public const string ReleasesPage     = "https://github.com/hamburbur-org/hamburbur/releases";
    public const string ReleaseAssetName = "hamburbur.dll";
    public const string GameProcessName  = "Gorilla Tag.exe";
}
