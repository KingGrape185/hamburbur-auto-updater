using System;

namespace HamburburAutoUpdater;

[Serializable]
public sealed class GitHubAsset
{
    public string name;
    public string browser_download_url;
    public string digest;
    public long   size;
}

[Serializable]
public sealed class GitHubRelease
{
    public string        tag_name;
    public string        name;
    public string        html_url;
    public bool          draft;
    public bool          prerelease;
    public GitHubAsset[] assets;
}
