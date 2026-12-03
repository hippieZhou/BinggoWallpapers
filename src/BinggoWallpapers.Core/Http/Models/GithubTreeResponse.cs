// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Core.Http.Models;

/// <summary>
/// GitHub Git Trees API 响应
/// https://docs.github.com/rest/git/trees#get-a-tree
/// </summary>
public sealed class GithubTreeResponse
{
    public string Sha { get; set; }
    public string Url { get; set; }
    public List<GithubTreeItem> Tree { get; set; } = [];
    public bool Truncated { get; set; }
}

public sealed class GithubTreeItem
{
    public string Path { get; set; }
    public string Mode { get; set; }
    public string Type { get; set; }
    public string Sha { get; set; }
    public long? Size { get; set; }
    public string Url { get; set; }
}
